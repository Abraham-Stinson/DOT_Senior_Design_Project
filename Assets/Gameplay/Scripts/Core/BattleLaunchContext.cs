using System;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay
{
    // Starter cards occupy two bits per slot. Shield Tower uses a separate slot bit.
    public static class BattleCards
    {
        public const ushort Starters = 1 | (2 << 2) | (3 << 4);
        public const int SlotCount = 5;
        public const int Shield = 3;
#if UNITY_EDITOR
        const string UnlockKey = "PirateGame.UnlockImplementedCards";
        public static bool EditorUnlockEnabled
        {
            get => UnityEditor.SessionState.GetBool(UnlockKey, false);
            internal set => UnityEditor.SessionState.SetBool(UnlockKey, value);
        }
#else
        public static bool EditorUnlockEnabled => false;
#endif
        public static bool ValidOnline(ushort hand, int campaignVictory) => ValidOffline(hand, campaignVictory >= 2);
        public static bool ReadyOnline(ushort hand, int campaignVictory)
        {
            if (!ValidOnline(hand,campaignVictory)) return false;
            int count = 0;
            for (int slot = 0; slot < SlotCount; slot++)
                if (Card(hand,slot) >= 0) count++;
            return count == (campaignVictory >= 2 ? 4 : 3);
        }

        const int StarterBits = 2 * SlotCount;
        public static int Card(ushort hand, int slot) =>
            (hand & (1 << (StarterBits + slot))) != 0 ? Shield : ((hand >> (2 * slot)) & 3) - 1;

        public static ushort EncodeSlot(int card, int slot, bool offline)
        {
            if (slot < 0 || slot >= SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            if (card >= 0 && card < Shield) return (ushort)((card + 1) << (2 * slot));
            return offline && card == Shield ? (ushort)(1 << (StarterBits + slot)) : (ushort)0;
        }
        public static bool Valid(ushort hand) => hand < (1 << StarterBits) && ValidOffline(hand,false);

        public static bool ValidOffline(ushort hand, bool shieldUnlocked)
        {
            if (hand >= (1 << (StarterBits + SlotCount)) || Card(hand,0) != 0) return false;
            int seen = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                int card = Card(hand, i);
                if (card < 0) continue;
                if (card == Shield && (!shieldUnlocked || ((hand >> (2 * i)) & 3) != 0)) return false;
                if ((seen & (1 << card)) != 0) return false;
                seen |= 1 << card;
            }
            return true;
        }
    }

    public sealed class BattleLaunchContext
    {
        public const string DefaultMap = "Level_01";
        public const string CampaignMap = "Campaign_01";
        public const string CampaignSecondMap = "Campaign_02";
        public const string CampaignThirdMap = "Campaign_03";
        public const string CompetitiveMap = "Competitive_01";
        public static string CampaignScene(int level) => level switch
        {
            1 => CampaignMap,
            2 => CampaignSecondMap,
            3 => CampaignThirdMap,
            _ => null
        };
        public static string CampaignScenePath(int level)
        {
            var scene = CampaignScene(level);
            return scene == null ? null : $"Assets/Gameplay/Scenes/{scene}.unity";
        }
        public static bool IsCompetitiveScene(string scene)
        {
            const string prefix = "Competitive_";
            return scene != null && scene.StartsWith(prefix, StringComparison.Ordinal) &&
                int.TryParse(scene.AsSpan(prefix.Length), System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out int number) && number > 0;
        }
        public readonly string MapId;
        public readonly BattleMode Mode;
        internal readonly LocalPvpDevices LocalDevices;
        public UnityEngine.InputSystem.InputDevice AssignedLocalDevice(int seat) => LocalDevices?.Device(seat);
        public bool LocalRosterComplete => LocalDevices?.Complete == true;
        public bool UsesSharedKeyboard => LocalDevices?.ArrowKeys(1) == true;
        public readonly TerritoryOwner LocalTeam;
        public readonly int CampaignLevelId, AiDifficulty;
        public readonly ushort BlueLoadout, RedLoadout;
        public readonly ulong LobbyId;
        public readonly string MatchId;
        // Team 1 is blue, team 2 red. Online player IDs are authenticated FishNet connection IDs.
        public readonly int BluePlayerId, RedPlayerId;
        public readonly bool DevelopmentCards;
        public readonly CampaignChallengeRules CampaignChallenges;
        public BattleLaunchContext(BattleMode mode, int level, int difficulty, ushort blue, ushort red,
            ulong lobby = 0, string match = "", int blueId = 0, int redId = 1, string mapId = DefaultMap,
            TerritoryOwner localTeam = TerritoryOwner.Blue, int campaignVictory = 0, CampaignChallengeRules campaignChallenges = null,
            LocalPvpDevices localDevices = null)
        {
            string campaignScene = CampaignScene(level);
            bool validMap = mode == BattleMode.Campaign
                ? campaignScene != null && (mapId == campaignScene || level == 1 && mapId == DefaultMap)
                : mapId == DefaultMap || mapId == CampaignMap && mode != BattleMode.OnlinePvP ||
                    IsCompetitiveScene(mapId) && (mode is BattleMode.LocalPvP or BattleMode.BattleVsAI) &&
                    UnityEngine.Application.CanStreamedLevelBeLoaded(mapId);
            if (!validMap || !Enum.IsDefined(typeof(BattleMode), mode)
                || mode != BattleMode.Campaign && level != 0 || difficulty < 0 || difficulty > 2)
                throw new ArgumentException("Invalid battle configuration.");
            if (mode == BattleMode.OnlinePvP && (lobby == 0 || string.IsNullOrEmpty(match) || blueId < 0 || redId < 0 || blueId == redId))
                throw new ArgumentException("Missing authenticated roster.");
            if (localTeam != TerritoryOwner.Blue && localTeam != TerritoryOwner.Red)
                throw new ArgumentException("Invalid local team.");
            bool opponentShield = mode == BattleMode.Campaign && level >= 2;
            if (mode == BattleMode.Campaign)
            {
                ushort opponent = BattleCards.Starters;
                if (opponentShield) opponent |= BattleCards.EncodeSlot(BattleCards.Shield, 3, true);
                if (localTeam == TerritoryOwner.Blue) red = opponent;
                else blue = opponent;
            }
            DevelopmentCards = mode != BattleMode.OnlinePvP && BattleCards.EditorUnlockEnabled;
            bool shieldAvailable = campaignVictory >= 2 || DevelopmentCards;
            bool valid = mode == BattleMode.OnlinePvP
                ? BattleCards.ValidOnline(blue,campaignVictory) && BattleCards.ValidOnline(red,campaignVictory)
                : BattleCards.ValidOffline(blue, shieldAvailable || opponentShield && localTeam == TerritoryOwner.Red)
                    && BattleCards.ValidOffline(red, shieldAvailable || opponentShield && localTeam == TerritoryOwner.Blue);
            if (!valid) throw new ArgumentException("Invalid battle loadout.");
            LocalTeam = localTeam;
            LocalDevices = mode == BattleMode.LocalPvP
                ? (localDevices ?? LocalPvpDevices.EditorKeyboardPair())?.Snapshot() : null;
            MapId = mapId; Mode = mode; CampaignLevelId = level; AiDifficulty = difficulty;
            CampaignChallenges = mode == BattleMode.Campaign ? campaignChallenges : null;
            BlueLoadout = blue; RedLoadout = red; LobbyId = lobby; MatchId = match;
            BluePlayerId = blueId; RedPlayerId = redId;
        }
    }
}
