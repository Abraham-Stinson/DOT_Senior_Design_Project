using System;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay
{
    // Online protocol retains two bits per slot. Offline Shield Tower uses a separate slot bit.
    public static class BattleCards
    {
        public const ushort Starters = 1 | (2 << 2) | (3 << 4);
        public const int SlotCount = 5;
        public const int Shield = 3;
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
        public readonly string MapId;
        public readonly BattleMode Mode;
        public readonly TerritoryOwner LocalTeam;
        public readonly int CampaignLevelId, AiDifficulty;
        public readonly ushort BlueLoadout, RedLoadout;
        public readonly ulong LobbyId;
        public readonly string MatchId;
        // Team 1 is blue, team 2 red. Online player IDs are authenticated FishNet connection IDs.
        public readonly int BluePlayerId, RedPlayerId;
        public BattleLaunchContext(BattleMode mode, int level, int difficulty, ushort blue, ushort red,
            ulong lobby = 0, string match = "", int blueId = 0, int redId = 1, string mapId = DefaultMap, TerritoryOwner localTeam = TerritoryOwner.Blue, int campaignVictory = 0)
        {
            if (mapId != DefaultMap || !Enum.IsDefined(typeof(BattleMode), mode)
                || level != (mode == BattleMode.Campaign ? 1 : 0) || difficulty < 0 || difficulty > 2)
                throw new ArgumentException("Invalid battle configuration.");
            if (mode == BattleMode.OnlinePvP && (lobby == 0 || string.IsNullOrEmpty(match) || blueId < 0 || redId < 0 || blueId == redId))
                throw new ArgumentException("Missing authenticated roster.");
            if (localTeam != TerritoryOwner.Blue && localTeam != TerritoryOwner.Red)
                throw new ArgumentException("Invalid local team.");
            if (mode == BattleMode.Campaign)
            {
                // Level 01's authored enemy hand is independent of the player's card unlocks.
                if (localTeam == TerritoryOwner.Blue) red = BattleCards.Starters;
                else blue = BattleCards.Starters;
            }
            bool valid = mode == BattleMode.OnlinePvP
                ? BattleCards.Valid(blue) && BattleCards.Valid(red)
                : BattleCards.ValidOffline(blue,campaignVictory >= 2) && BattleCards.ValidOffline(red,campaignVictory >= 2);
            if (!valid) throw new ArgumentException("Invalid battle loadout.");
            LocalTeam = localTeam;
            MapId = mapId; Mode = mode; CampaignLevelId = level; AiDifficulty = difficulty;
            BlueLoadout = blue; RedLoadout = red; LobbyId = lobby; MatchId = match;
            BluePlayerId = blueId; RedPlayerId = redId;
        }
    }
}
