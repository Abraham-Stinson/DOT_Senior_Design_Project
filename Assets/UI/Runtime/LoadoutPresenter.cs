using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Combat;

namespace PirateGame.UI
{
    public sealed class LoadoutPresenter
    {
        private readonly PreviewCatalog catalog;
        private readonly PreviewLoadout[] players = { new(), new() };
        private readonly int[] detail = { 2, 2 }, preferred = { -1, -1 };
        private readonly System.Random randomBuilding = new();
        public LoadoutPresenter(PreviewCatalog catalog) { this.catalog = catalog; }
        public bool IsAvailable(int card, int victory) =>
            card >= 0 && card < catalog.cards.Length && card < (catalog.gameplayCards ? catalog.gameplayCards.Count : 4) &&
            victory >= catalog.cards[card].requiredVictory;

        public bool CanConfirm(int player, int victory)
        {
            int equipped = 0;
            int available = 0;
            for (int i = 0; i < catalog.cards.Length; i++)
                if (IsAvailable(i, victory)) available++;
            for (int slot = 0; slot < PreviewLoadout.Capacity; slot++)
                if (IsAvailable(Equipped(player, slot), victory)) equipped++;
            return equipped == Mathf.Min(PreviewLoadout.Capacity, available);
        }

        public string Price(int card) => catalog.gameplayCards && catalog.gameplayCards.Get(card) is { } data
            ? $"{data.cost} G" : "—";

        string Statistics(int card)
        {
            if (!catalog.gameplayCards || catalog.gameplayCards.Get(card) is not { } data || !data.prefab) return "";
            var prefab = data.prefab;
            var result = Price(card);
            if (prefab.TryGetComponent<BuildingUpgrade>(out var upgrade) && upgrade.Data)
            {
                result += "   ·   ";
                bool cannon = prefab.GetComponent<CannonTower>();
                bool shield = prefab.GetComponent<ShieldTower>();
                for (int level = 1; level <= upgrade.Data.MaxLevel; level++)
                {
                    var stats = upgrade.Data.GetStats(level);
                    string mechanic = cannon ? $" · {stats.damage} DMG · {stats.maxProjectileSpeed:0.0} speed · R {stats.explosionRadius:0.00}" :
                        shield ? $" · {ShieldTower.LayersForLevel(level)} layers" : "";
                    result += (level > 1 ? "\n" : "") + $"L{level}   {stats.maxHealth} HP · {stats.cooldown:0.#} s{mechanic}" +
                        (level > 1 ? $" · {stats.upgradeCost} G" : "");
                }
            }
            else if (prefab.TryGetComponent<CombatHealth>(out var health)) result += $"   ·   {health.ConstructionCapacity} HP";
            if (prefab.TryGetComponent<MiningCamp>(out var mine)) result += $"   ·   {mine.ProductionDescription}";
            return result;
        }

        public int Equipped(int player, int slot) => players[player][slot];
        public int EquippedSlot(int player, int card) => players[player].SlotOf(card);
        public bool HasEmptySlot(int player) => players[player].Contains(-1);
        public bool HasRandomChoice(int player, int victory) =>
            HasEmptySlot(player) && RandomCandidates(player,victory).Any();

        public bool TryRandomChoice(int player, int victory)
        {
            if (!HasEmptySlot(player)) return false;
            var candidates = RandomCandidates(player,victory).ToArray();
            return candidates.Length > 0 && Choice(player,candidates[randomBuilding.Next(candidates.Length)],victory,out _);
        }

        IEnumerable<int> RandomCandidates(int player, int victory)
        {
            if (!catalog.gameplayCards) yield break;
            for (int card = 1; card < catalog.cards.Length; card++)
                if (IsAvailable(card,victory) && !players[player].Contains(card) &&
                    catalog.gameplayCards.Get(card)?.prefab)
                    yield return card;
        }
        public void Inspect(int player, int card) { detail[player] = card; }
        public void Slot(int player, int slot)
        {
            if (slot == 0) return;
            Inspect(player, Equipped(player, slot));
            players[player].Remove(slot);
            preferred[player] = slot;
        }
        public bool Choice(int player, int card, int level, out int slot)
        {
            slot = -1;
            if (!IsAvailable(card,level) || !players[player].Add(card, catalog, level, preferred[player])) return false;
            slot = players[player].SlotOf(card);
            preferred[player] = slot;
            Inspect(player, card);
            return true;
        }
        public void Render(ScreenView view, int player, int level, bool editable)
        {
            string p = "p" + player;
            for (int i = 0; i < PreviewLoadout.Capacity; i++)
            {
                RenderSlot(view, p, i, Equipped(player, i), preferred[player] == i);
                PaintCard(view.Item(p + "slot" + i), Equipped(player, i) < 0, preferred[player] == i);
                view.Enable(p + "slot" + i, editable && i > 0);
            }
            for (int i = 1; i < catalog.cards.Length; i++)
            {
                var card = catalog.cards[i];
                bool locked = !IsAvailable(i,level);
                bool equipped = players[player].Contains(i);
                view.Label(p + "condition" + (i-1), locked ? "WIN L" + card.requiredVictory : equipped ? "EQUIPPED" : "AVAILABLE");
                if (i == 3) view.Show(p + "shieldAvailable", !locked);
                if (i >= 3) view.Show(p + "choiceIcon" + (i-1), locked);
                ApplyIcon(view.Item(p + "choice" + (i-1)), i, locked);
                PaintCard(view.Item(p + "choice" + (i-1)), locked, detail[player] == i);
                view.Enable(p + "choice" + (i-1), editable && !locked && !equipped);
            }
            if (detail[player] < 0)
            {
                RenderPortrait(view,p,-1);
                view.Label(p + "card", "EMPTY SLOT");
                view.Label(p + "description", "Choose an available card or leave this slot empty.");
                view.Label(p + "rule", "");
                view.Label(p + "stats", "");
                return;
            }
            var shown = catalog.cards[detail[player]];
            RenderPortrait(view,p,detail[player]);
            view.Label(p + "card", shown.title.ToUpperInvariant());
            view.Label(p + "description", shown.description);
            view.Label(p + "rule", level < shown.requiredVictory ? $"Win campaign level {shown.requiredVictory}" :
                detail[player] == 0 ? "Fixed in slot 1" : "Select a slot to remove • choose a card to equip");
            if (view.Item(p + "stats") is { } statsView && statsView.TryGetComponent<TMPro.TMP_Text>(out var label))
            {
                label.enableAutoSizing = true;
                label.fontSizeMin = 12;
                label.fontSizeMax = 16;
                if (GameplayPresentationTheme.Shared) label.color = GameplayPresentationTheme.Shared.ink;
                label.overflowMode = TMPro.TextOverflowModes.Truncate;
                var rect = label.rectTransform;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x,-825);
                rect.sizeDelta = new Vector2(rect.sizeDelta.x,58);
            }
            view.Label(p + "stats", Statistics(detail[player]));
        }

        static void PaintCard(GameObject card, bool unavailable, bool selected)
        {
            var look = GameplayPresentationTheme.Shared;
            if (!look || !card || !card.TryGetComponent<Button>(out var button) || button.targetGraphic is not Image face) return;
            Color tint = unavailable ? new(.68f,.64f,.60f) : selected ? new(1f,.90f,.65f) : Color.white;
            look.Apply(face, selected ? look.keycap : look.parchment, tint);
        }
        readonly System.Collections.Generic.Dictionary<GameObject, Image> icons = new();
        readonly System.Collections.Generic.Dictionary<GameObject, Image> portraits = new();
        void RenderPortrait(ScreenView view, string prefix, int card)
        {
            var panel = view.Item(prefix + "panel");
            if (!panel || !catalog.gameplayCards) return;
            if (!portraits.TryGetValue(panel, out var portrait))
            {
                portrait = new GameObject("Card detail icon",typeof(RectTransform)).AddComponent<Image>();
                portrait.transform.SetParent(panel.transform,false);
                var rect = portrait.rectTransform;
                rect.anchorMin = rect.anchorMax = new Vector2(0,1);
                rect.pivot = new Vector2(0,1);
                rect.anchoredPosition = new Vector2(48,-743);
                rect.sizeDelta = new Vector2(85,112);
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
                portraits.Add(panel,portrait);
                foreach (var key in new[] { "card", "description", "rule", "stats" })
                {
                    if (view.Item(prefix + key)?.transform is not RectTransform label) continue;
                    label.anchoredPosition += new Vector2(99,0);
                    label.sizeDelta -= new Vector2(99,0);
                }
            }
            portrait.sprite = CardIcon(card,prefix.StartsWith("p1"));
            portrait.enabled = portrait.sprite != null;
        }

        public void Highlight(ScreenView view, int player, int position, bool visible)
        {
            string prefix = "p" + player;
            for (int i = 0; i < 11; i++)
            {
                var item = view.Item(prefix + (i < 5 ? "slot" + i : "choice" + (i - 5)));
                if (!item || !item.TryGetComponent<Graphic>(out _)) continue;
                if (!item.TryGetComponent<Outline>(out var ring))
                {
                    ring = item.AddComponent<Outline>();
                    ring.effectColor = player == 0 ? new Color(.19f,.62f,.83f) : new Color(.82f,.30f,.32f);
                    ring.effectDistance = new Vector2(3,-3);
                    ring.useGraphicAlpha = false;
                }
                ring.enabled = visible && position == i;
            }
        }
        Sprite CardIcon(int card, bool red)
        {
            var entry = catalog.gameplayCards.Get(card);
            return entry?.prefab && entry.prefab.TryGetComponent<TeamBuildingArt>(out var balloon)
                ? balloon.IconFor(red ? TerritoryOwner.Red : TerritoryOwner.Blue) : entry?.icon;
        }

        void ApplyIcon(GameObject parent, int card, bool locked)
        {
            if (!parent || !catalog.gameplayCards) return;
            if (!icons.TryGetValue(parent, out var image))
            {
                image = new GameObject("Building card icon", typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(parent.transform, false);
                image.rectTransform.anchorMin = new(.23f, .27f);
                image.rectTransform.anchorMax = new(.77f, .81f);
                image.rectTransform.offsetMin = image.rectTransform.offsetMax = Vector2.zero;
                image.preserveAspect = true;
                image.raycastTarget = false;
                icons.Add(parent, image);
            }
            image.sprite = CardIcon(card,parent.name.StartsWith("p1"));
            image.enabled = image.sprite && !locked;
            image.color = Color.white;
        }

        public void RenderSlot(ScreenView view, string p, int slot, int card, bool highlight)
        {
            string key = p + "slot" + slot;
            bool occupied = card >= 0;
            view.Show(key + "empty", !occupied);
            view.Show(key + "tile", occupied);
            view.Show(key + "highlight", highlight);
            bool custom = occupied && catalog.gameplayCards && catalog.gameplayCards.Get(card)?.icon;
            for (int i = 0; i < 4; i++) view.Show(key + "icon" + i, occupied && !custom && Mathf.Min(card, 3) == i);
            view.Label(key + "name", occupied ? catalog.cards[card].shortName : "");
            ApplyIcon(view.Item(key), card, false);
            view.Label(key + "price", occupied ? Price(card) + (card == 0 && p != "shop" ? " / FIXED" : "") : "");
        }
    }
}
