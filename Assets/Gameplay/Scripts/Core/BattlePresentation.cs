using System;
using System.Globalization;
using PirateGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay
{
    // Uses the existing Battle Canvas and its reference resolution.
    public sealed class BattlePresentation : MonoBehaviour
    {
        [SerializeField] GameplayPresentationTheme theme;
        [SerializeField, Min(0)] float cueClearance = 13;
        [SerializeField] Color gold = new(.99f, .78f, .36f);
        [SerializeField] Color blue = new(.36f, .78f, .94f);
        [SerializeField] Color red = new(1f, .51f, .52f);
        [SerializeField] Vector2 shopSize = new(382, 134);
        [SerializeField] Sprite purse, incomeCoin;
        RectTransform area;
        Camera fieldCamera;
        GoldEconomy economy;
        LiveChallengeTracker challengeTracker;
        readonly Seat[] seats = new Seat[2];
        readonly Coin[] coins = new Coin[12];
        [SerializeField, Min(.1f)] float coinSeconds = .58f;
        internal readonly struct EconomyReading
        {
            public readonly TerritoryOwner Team;
            public readonly int Gold;
            public readonly float PerMinute;
            public EconomyReading(TerritoryOwner team, int gold, float perMinute)
            { Team = team; Gold = gold; PerMinute = perMinute; }
        }

        sealed class Seat
        {
            public ZeppelinTowerController Input;
            public CombatTarget PreviousTarget;
            public TerritoryOwner Team;
            public RectTransform Wallet, Purse, Shop, Context;
            public TMP_Text Balance, Income, Gain, Caption;
            public CueRow Buy;
            public readonly CueRow[] Rows = new CueRow[3];
            public Rect Obstacle, CargoObstruction;
            public bool CueAbove;
            public Image Bar;
            public readonly BuildingCardView[] Cards = new BuildingCardView[BattleCards.SlotCount];
            public BuildingCardView PurchaseFeedback;
            public float FeedbackUntil;
            public float GainUntil, NextIncome;
            public int PreviousGold = -1;
        }

        sealed class CueRow
        {
            public Image Plate, Keycap;
            public TMP_Text Key, Action;
            public ZeppelinTowerController.CommandHint Previous;
            public bool Pressed;
            public float Width;
        }

        sealed class Coin
        {
            public RectTransform Rect;
            public Vector2 From;
            public Seat Seat;
            public int Amount;
            public float Start;
        }

        internal void Bind(BattleLaunchContext context, Transform canvas)
        {
            var root = new GameObject("Gameplay presentation", typeof(RectTransform));
            area = root.GetComponent<RectTransform>();
            area.SetParent(canvas, false);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            if (!theme) theme = GameplayPresentationTheme.Shared;
            fieldCamera = Camera.main;
            economy = FindFirstObjectByType<GoldEconomy>();
            foreach (var input in FindObjectsByType<ZeppelinTowerController>(FindObjectsSortMode.None))
            {
                var team = input.Placement.Owner;
                if (input.gameObject.scene != gameObject.scene ||
                    context.Mode != BattleMode.LocalPvP && context.LocalTeam != team) continue;
                int index = context.Mode == BattleMode.LocalPvP && team == TerritoryOwner.Red ? 1 : 0;
                seats[index] = CreateSeat(input, team, index == 1);
            }
            if (context.Mode == BattleMode.Campaign && context.CampaignChallenges != null && seats[0] != null &&
                BattleSessionBootstrap.TryGetField(gameObject.scene, out var field) && field.TryGetComponent<BattleMatch>(out var match))
            {
                var walletOffset = seats[0].Wallet.anchoredPosition;
                challengeTracker = LiveChallengeTracker.Create(area, new Vector2(-walletOffset.x, walletOffset.y),
                    match, context.CampaignChallenges, theme);
            }
            for (int i = 0; i < coins.Length; i++)
            {
                var icon = Image("Income coin", area, new(21, 21), Vector2.zero, incomeCoin ? Color.white : gold);
                icon.sprite = incomeCoin;
                icon.gameObject.SetActive(false);
                coins[i] = new Coin { Rect = icon.rectTransform };
            }
            if (economy) economy.MinePaid += AnimateIncome;
        }

        internal void SetPaused(bool paused)
        {
            if (area) area.gameObject.SetActive(!paused);
            if (paused)
                foreach (var seat in seats)
                {
                    if (seat?.PreviousTarget) seat.PreviousTarget.SetInteraction(false, false);
                    if (seat?.PurchaseFeedback) seat.PurchaseFeedback.gameObject.SetActive(false);
                }
        }

        internal void PresentResult(BattleMatchResult result)
        {
            if (challengeTracker) challengeTracker.PresentResult(result);
        }

        public void SetTutorialSpeedWaitingVisual(bool waiting)
        {
            if (challengeTracker) challengeTracker.SetTutorialSpeedWaitingVisual(waiting);
        }

        public RectTransform VisibleTutorialCard(TerritoryOwner team, int slot)
        {
            foreach (var seat in seats)
                if (seat?.Team == team && seat.Shop.gameObject.activeInHierarchy &&
                    slot >= 0 && slot < seat.Cards.Length && seat.Cards[slot])
                    return (RectTransform)seat.Cards[slot].transform;
            return null;
        }

        public RectTransform VisibleTutorialBuildingCard(TerritoryOwner team, int building)
        {
            foreach (var seat in seats)
                if (seat?.Team == team)
                    return VisibleTutorialCard(team, seat.Input.Placement.FindShopSlotForBuilding(building));
            return null;
        }

        Seat CreateSeat(ZeppelinTowerController input, TerritoryOwner team, bool right)
        {
            Color accent = team == TerritoryOwner.Blue ? blue : red;
            var wallet = Skin("Wallet", area, new(151, 62), Vector2.zero, theme.goldIndicatorPanel).rectTransform;
            wallet.anchorMin = wallet.anchorMax = new Vector2(right ? 1 : 0, 1);
            wallet.pivot = new Vector2(right ? 1 : 0, 1);
            wallet.anchoredPosition = new(right ? -22 : 22, -20);
            Image("Team stripe", wallet, new(4, 28), new(65, 0), accent);
            var icon = Image("Gold purse", wallet, new(36, 36), new(-45, 2), Color.white);
            icon.sprite = purse;
            icon.preserveAspect = true;
            if (purse == null)
            {
                icon.enabled = false;
                var fallback = Label("Gold", wallet, 22, new(38, 38), new(-45, 2));
                fallback.text = "G";
                fallback.color = gold;
            }

            var seat = new Seat
            {
                Input = input, Team = team, Wallet = wallet, Purse = icon.rectTransform,
                Balance = Label("Balance", wallet, 28, new(80, 34), new(19, 14)),
                Income = Label("Income per minute", wallet, 16, new(80, 21), new(19, -18)),
                Gain = Label("Income feedback", wallet, 19, new(90, 26), new(8, -46)),
                Shop = Skin("Ship shop", area, shopSize, Vector2.zero, theme.commandPanel).rectTransform,
                Context = Rect("Interaction", area, Vector2.zero, Vector2.zero)
            };
            StyleWalletLabel(seat.Balance, theme.goldAmountFont, theme.goldAmountInk);
            StyleWalletLabel(seat.Income, theme.goldIncomeFont, theme.goldIncomeInk);
            seat.Gain.color = gold;
            seat.Caption = Label("Selected card", seat.Shop, 21, new(340, 25), new(0, 50));
            seat.Caption.font = theme.commandKeyFont;
            seat.Caption.fontSharedMaterial = theme.commandKeyFont.material;
            seat.Caption.color = theme.commandInk;
            seat.Caption.fontSizeMin = 10f;
            seat.Caption.fontSizeMax = 21f;
            seat.Caption.enableAutoSizing = true;
            seat.Caption.overflowMode = TextOverflowModes.Ellipsis;
            for (int i = 0; i < seat.Rows.Length; i++) seat.Rows[i] = MakeCue(seat.Context);
            seat.Bar = Image("Sale progress", seat.Context, Vector2.zero, Vector2.zero, theme.commandProgressInk);
            seat.Buy = MakeCue(seat.Shop);
            seat.Buy.Plate.rectTransform.anchoredPosition = new(-77,-54);
            var leave = MakeCue(seat.Shop);
            PresentCue(leave, new(input.CancelKeyLabel, "LEAVE", -1, true));
            leave.Plate.rectTransform.anchoredPosition = new(77,-54);
            seat.Buy.Plate.rectTransform.localScale = leave.Plate.rectTransform.localScale = Vector3.one * .8f;
            var prefab = theme.compactShopCard ? theme.compactShopCard : GameplayPresentationTheme.Shared.compactShopCard;
            if (prefab)
            {
                for (int i = 0; i < seat.Cards.Length; i++)
                {
                    var card = Instantiate(prefab, seat.Shop);
                    card.name = "Card slot " + (i + 1);
                    var rect = (RectTransform)card.transform;
                    rect.sizeDelta = new(62, 70);
                    rect.anchoredPosition = new((i - 2) * 68, 0);
                    seat.Cards[i] = card;
                }
                seat.PurchaseFeedback = Instantiate(prefab, area);
                seat.PurchaseFeedback.name = "HQ purchase feedback";
                seat.PurchaseFeedback.gameObject.SetActive(false);
            }
            seat.Gain.gameObject.SetActive(false);
            seat.Shop.gameObject.SetActive(false);
            seat.Context.gameObject.SetActive(false);
            return seat;
        }

        static void StyleWalletLabel(TMP_Text label, TMP_FontAsset font, Color color)
        {
            if (font)
            {
                label.font = font;
                label.fontSharedMaterial = font.material;
            }
            label.color = color;
            label.alignment = TextAlignmentOptions.MidlineRight;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = 10f;
            label.enableAutoSizing = true;
        }

        void LateUpdate()
        {
            if (!area || !economy || !area.gameObject.activeSelf) return;
            foreach (var seat in seats) if (seat != null) Present(seat);
            ResolveOverlap();
            if (challengeTracker) challengeTracker.PresentLive();
            foreach (var coin in coins) if (coin.Seat != null) MoveCoin(coin);
        }

        void Present(Seat seat)
        {
            int balance = economy.GetGold(seat.Team);
            if (balance != seat.PreviousGold)
            {
                seat.Balance.text = balance.ToString(CultureInfo.InvariantCulture);
                seat.PreviousGold = balance;
            }
            if (Time.unscaledTime >= seat.NextIncome)
            {
                seat.NextIncome = Time.unscaledTime + .2f;
                var reading = new EconomyReading(seat.Team, balance, economy.IncomePerMinute(seat.Team));
                seat.Income.text = "+" + reading.PerMinute.ToString("0.#", CultureInfo.InvariantCulture) + "/min";
            }
            bool gain = Time.unscaledTime < seat.GainUntil;
            seat.Gain.gameObject.SetActive(gain);
            seat.Wallet.localScale = Vector3.one * (gain ? 1 + .07f * Mathf.Sin((seat.GainUntil - Time.unscaledTime) * 5f) : 1);

            var focus = seat.Input.Focus;
            CombatTarget target = focus ? focus.GetComponent<CombatTarget>() : null;
            if (seat.PreviousTarget && seat.PreviousTarget != target) seat.PreviousTarget.SetInteraction(false, false);
            if (target) target.SetInteraction(true, seat.Input.LargeHighlight);
            seat.PreviousTarget = target;
            var placement = seat.Input.Placement;
            bool shop = placement.ShopOpen && seat.Input.Focus && fieldCamera;
            bool carrying = seat.Input.HasCargoPrompt;
            bool building = seat.Input.HasBuildPrompt;
            bool prompt = !shop && focus && fieldCamera && seat.Input.HintCount > 0 &&
                (carrying == placement.IsCarrying);
            PresentShop(seat, shop, balance);
            seat.Context.gameObject.SetActive(prompt);
            if (prompt)
            {
                seat.CueAbove = carrying;
                Bounds bounds = carrying ? (building ? placement.PilotBounds() : placement.CargoBounds()) :
                    target && target.Hitbox && focus != placement.Ship ? target.Hitbox.bounds :
                    new Bounds(focus.position + Vector3.up * .12f,
                        focus == placement.Ship ? new Vector3(2.85f,.84f,0) : new Vector3(.9f,1.35f,0));
                seat.Obstacle = ProjectBounds(bounds);
                seat.CargoObstruction = carrying ? ProjectBounds(placement.CarryBounds()) : default;
                float roomAbove = area.rect.yMax - seat.Obstacle.yMax - 2;
                float stackedHeight = seat.Input.HintCount * (theme.commandHeight + theme.commandGap) - theme.commandGap;
                LayoutCues(seat, building && roomAbove < stackedHeight);
                PlaceCues(seat, default);
            }
        }

        void PresentShop(Seat seat, bool open, int balance)
        {
            var placement = seat.Input.Placement;
            int selected = placement.SelectedSlot;
            bool wasOpen = seat.Shop.gameObject.activeSelf;
            if (seat.PurchaseFeedback)
            {
                // A purchase closes the panel in the input frame. Keep only the pressed card briefly visible.
                if (!open && wasOpen && placement.IsCarrying && seat.Cards[selected])
                {
                    var source = (RectTransform)seat.Cards[selected].transform;
                    var feedback = (RectTransform)seat.PurchaseFeedback.transform;
                    feedback.position = source.position;
                    feedback.sizeDelta = source.sizeDelta;
                    feedback.localScale = source.localScale;
                    seat.PurchaseFeedback.gameObject.SetActive(true);
                    ShowShopCard(seat.PurchaseFeedback, placement.SelectedCard, seat.Team, BuildingCardState.Pressed);
                    seat.FeedbackUntil = Time.unscaledTime + BuildingCardView.PressDuration;
                }
                else if (open || !placement.IsCarrying || Time.unscaledTime >= seat.FeedbackUntil)
                    seat.PurchaseFeedback.gameObject.SetActive(false);
            }

            seat.Shop.gameObject.SetActive(open);
            if (!open) return;
            seat.Caption.text = placement.SelectedCard?.buildingName ?? "Empty slot";
            PresentCue(seat.Buy, new(seat.Input.ActionKeyLabel, "BUY", -1, placement.CanBuy));
            for (int i = 0; i < seat.Cards.Length; i++)
            {
                var card = seat.Cards[i];
                if (!card) continue;
                var slot = placement.GetSlot(i);
                var state = i == selected ? BuildingCardState.Focused : BuildingCardState.Normal;
                if (!slot?.prefab) state |= BuildingCardState.EmptySlot;
                else if (slot.cost > balance) state |= BuildingCardState.Unaffordable;
                else if (!placement.CanBuySlot(slot)) state |= BuildingCardState.Disabled;
                ShowShopCard(card, slot, seat.Team, state);
                var target = Vector3.one * (i == selected ? 1.08f : .94f);
                card.transform.localScale = wasOpen ? Vector3.Lerp(card.transform.localScale, target, .2f) : target;
            }
            Place(seat.Shop, seat.Input.Focus.position, 108);
        }

        static void ShowShopCard(BuildingCardView card, BuildingPlacementController.BuildingSlot slot,
            TerritoryOwner team, BuildingCardState state)
        {
            var portrait = slot?.Definition?.PortraitFor(team);
            if (!portrait && slot?.prefab)
                portrait = slot.prefab.TryGetComponent<TeamBuildingArt>(out var art) ? art.IconFor(team) : slot.icon;
            card.Show(portrait, slot?.prefab ? slot.cost : null, BuildingCardContext.HqShop, state);
        }

        CueRow MakeCue(Transform parent)
        {
            var plate = Skin("Command", parent, Vector2.zero, Vector2.zero, theme.commandPanel);
            var cap = Skin("Keycap", plate.transform, Vector2.zero, Vector2.zero, theme.commandKeycap);
            var key = Label("Key",cap.transform,theme.labelFontSize-1,Vector2.zero,Vector2.zero);
            var action = Label("Action",plate.transform,theme.labelFontSize,Vector2.zero,Vector2.zero);
            // Keep the shared 9-slice corners compact at command row height.
            plate.pixelsPerUnitMultiplier = cap.pixelsPerUnitMultiplier = 2;
            key.font = theme.commandKeyFont;
            key.fontSharedMaterial = key.font.material;
            action.font = theme.commandActionFont;
            action.fontSharedMaterial = action.font.material;
            key.alignment = action.alignment = TextAlignmentOptions.Midline;
            key.color = theme.commandKeyInk;
            action.color = theme.commandInk;
            return new CueRow { Plate = plate, Keycap = cap, Key = key, Action = action };
        }

        float PresentCue(CueRow row, ZeppelinTowerController.CommandHint hint, bool pressed = false)
        {
            if (row.Previous.Key == hint.Key && row.Previous.Action == hint.Action &&
                row.Previous.Cost == hint.Cost && row.Previous.Available == hint.Available && row.Pressed == pressed)
                return row.Width;
            row.Previous = hint;
            row.Pressed = pressed;
            row.Key.text = hint.Key;
            row.Action.text = hint.Cost >= 0 ? $"{hint.Action}  {hint.Cost} G" : hint.Action;
            row.Keycap.sprite = !hint.Available ? theme.commandKeycapUnavailable :
                pressed ? theme.commandKeycapPressed : theme.commandKeycap;
            float keyWidth = Mathf.Max(32, Mathf.Ceil(row.Key.GetPreferredValues().x) + theme.labelPadding);
            float actionWidth = Mathf.Ceil(row.Action.GetPreferredValues().x) + theme.labelPadding * 2;
            float height = theme.commandHeight;
            row.Width = Mathf.Max(theme.commandMinWidth,keyWidth + actionWidth + 9);
            row.Plate.rectTransform.sizeDelta = new(row.Width,height);
            row.Keycap.rectTransform.sizeDelta = new(keyWidth,height-6);
            row.Keycap.rectTransform.anchoredPosition = new(-row.Width/2+keyWidth/2+4,0);
            row.Key.rectTransform.sizeDelta = row.Keycap.rectTransform.sizeDelta;
            row.Action.rectTransform.sizeDelta = new(row.Width-keyWidth-8,height);
            row.Action.rectTransform.anchoredPosition = new(keyWidth/2+2,0);
            return row.Width;
        }

        void LayoutCues(Seat seat, bool singleLine)
        {
            float width=0;
            int count=seat.Input.HintCount;
            bool selling=seat.Input.SellProgress>0;
            float rowHeight=theme.commandHeight+theme.commandGap;
            float height=count*rowHeight-theme.commandGap+(selling?7:0);
            for (int i=0; i<seat.Rows.Length; i++)
            {
                var row=seat.Rows[i];
                row.Plate.gameObject.SetActive(i<count);
                if (i>=count) continue;
                float rowWidth = PresentCue(row, seat.Input.HintAt(i), selling);
                width = singleLine ? width + rowWidth + (i > 0 ? theme.commandGap : 0) : Mathf.Max(width, rowWidth);
                row.Plate.rectTransform.anchoredPosition=new(0,height*.5f-theme.commandHeight*.5f-i*rowHeight);
            }
            if (singleLine)
            {
                height = theme.commandHeight;
                float left = -width * .5f;
                for (int i = 0; i < count; i++)
                {
                    var row = seat.Rows[i];
                    row.Plate.rectTransform.anchoredPosition = new(left + row.Width * .5f, 0);
                    left += row.Width + theme.commandGap;
                }
            }
            seat.Context.sizeDelta=new(width,height);
            seat.Bar.enabled=selling;
            seat.Bar.rectTransform.sizeDelta=new(width*seat.Input.SellProgress,4);
            seat.Bar.rectTransform.anchoredPosition=new(-width*(1-seat.Input.SellProgress)*.5f,-height*.5f+2);
        }

        static Rect RectFrom(Vector2 min, Vector2 max) => UnityEngine.Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        Rect ProjectBounds(Bounds bounds) => RectFrom(Project(bounds.min), Project(bounds.max));

        void PlaceCues(Seat seat, Rect reserved)
        {
            Rect anchor = seat.Obstacle;
            Vector2 half = seat.Context.sizeDelta * .5f;
            float x = anchor.center.x;
            float y = seat.CueAbove ? anchor.yMax + half.y + cueClearance : anchor.yMin - half.y - cueClearance;
            y = Mathf.Clamp(y, area.rect.yMin + half.y + 2, area.rect.yMax - half.y - 2);
            if (TryCuePosition(seat, new(x, y), reserved)) return;

            // Avoid the rope, tender and the other seat by shifting sideways within the same vertical zone.
            float left = anchor.xMin, right = anchor.xMax;
            ExpandBlockedRange(seat.CargoObstruction, y, half.y, ref left, ref right);
            ExpandBlockedRange(reserved, y, half.y, ref left, ref right);
            var leftPosition = new Vector2(left - half.x - cueClearance, y);
            var rightPosition = new Vector2(right + half.x + cueClearance, y);
            if (x > 0
                ? TryCuePosition(seat, leftPosition, reserved) || TryCuePosition(seat, rightPosition, reserved)
                : TryCuePosition(seat, rightPosition, reserved) || TryCuePosition(seat, leftPosition, reserved)) return;
            seat.Context.gameObject.SetActive(false);
        }

        static void ExpandBlockedRange(Rect blocked, float y, float halfHeight, ref float left, ref float right)
        {
            if (blocked.width <= 0 || y + halfHeight <= blocked.yMin || y - halfHeight >= blocked.yMax) return;
            left = Mathf.Min(left, blocked.xMin);
            right = Mathf.Max(right, blocked.xMax);
        }

        bool TryCuePosition(Seat seat, Vector2 point, Rect reserved)
        {
            float halfWidth = seat.Context.sizeDelta.x * .5f;
            point.x = Mathf.Clamp(point.x, area.rect.xMin + halfWidth + 10, area.rect.xMax - halfWidth - 10);
            var candidate=PanelBounds(seat.Context,point);
            if (seat.CueAbove ? candidate.yMin < seat.Obstacle.yMax : candidate.yMax > seat.Obstacle.yMin) return false;
            if (seat.CargoObstruction.width > 0 && candidate.Overlaps(seat.CargoObstruction) ||
                reserved.width > 0 && candidate.Overlaps(reserved)) return false;
            seat.Context.anchoredPosition=point;
            return true;
        }

        static Rect PanelBounds(RectTransform panel, Vector2 position) =>
            new(position-panel.sizeDelta*.5f,panel.sizeDelta);

        void ResolveOverlap()
        {
            if (seats[0] == null || seats[1] == null) return;
            RectTransform a = seats[0].Shop.gameObject.activeSelf ? seats[0].Shop : seats[0].Context;
            RectTransform b = seats[1].Shop.gameObject.activeSelf ? seats[1].Shop : seats[1].Context;
            if (!a.gameObject.activeSelf || !b.gameObject.activeSelf) return;
            var first=PanelBounds(a,a.anchoredPosition);
            if (!first.Overlaps(PanelBounds(b,b.anchoredPosition))) return;
            if (b == seats[1].Context) PlaceCues(seats[1],first);
            else if (a == seats[0].Context) PlaceCues(seats[0],PanelBounds(b,b.anchoredPosition));
            else
            {
                float shift=(a.sizeDelta.y+b.sizeDelta.y)*.5f+8;
                var pos=new Vector2(b.anchoredPosition.x,a.anchoredPosition.y+shift);
                b.anchoredPosition=Clamp(b,pos);
            }
        }

        void Place(RectTransform target, Vector3 origin, float offset)
        {
            Vector2 point = Project(origin);
            if (point.y - offset - target.sizeDelta.y / 2 < area.rect.yMin + 10) offset = -offset;
            target.anchoredPosition = Clamp(target, point - Vector2.up * offset);
        }

        Vector2 Clamp(RectTransform target, Vector2 point) => new(
            Mathf.Clamp(point.x, area.rect.xMin + target.sizeDelta.x / 2 + 10, area.rect.xMax - target.sizeDelta.x / 2 - 10),
            Mathf.Clamp(point.y, area.rect.yMin + target.sizeDelta.y / 2 + 10, area.rect.yMax - target.sizeDelta.y / 2 - 84));

        Vector2 Project(Vector3 origin)
        {
            if (!fieldCamera) return Vector2.zero;
            Vector2 viewport = fieldCamera.WorldToViewportPoint(origin);
            return area.rect.min + Vector2.Scale(area.rect.size, viewport);
        }

        void AnimateIncome(TerritoryOwner team, int amount, Vector3 origin)
        {
            Seat seat = Array.Find(seats, s => s != null && s.Team == team);
            if (seat == null) return;
            foreach (var coin in coins)
            {
                if (coin.Seat != null) continue;
                coin.Seat = seat;
                coin.From = Project(origin);
                coin.Start = Time.unscaledTime;
                coin.Amount = amount;
                coin.Rect.gameObject.SetActive(true);
                return;
            }
            ShowGain(seat, amount);
        }

        void MoveCoin(Coin coin)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - coin.Start) / coinSeconds);
            Vector2 destination = area.InverseTransformPoint(coin.Seat.Purse.position);
            coin.Rect.anchoredPosition = Vector2.Lerp(coin.From, destination, t) + Vector2.up * (115 * 4 * t * (1 - t));
            if (t < 1) return;
            ShowGain(coin.Seat, coin.Amount);
            coin.Seat = null;
            coin.Rect.gameObject.SetActive(false);
        }

        void ShowGain(Seat seat, int amount)
        {
            seat.Gain.SetText("+{0}", amount);
            seat.GainUntil = Time.unscaledTime + .52f;
        }

        static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 point)
        {
            var result = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            result.SetParent(parent, false);
            result.sizeDelta = size;
            result.anchoredPosition = point;
            return result;
        }

        static Image Image(string name, Transform parent, Vector2 size, Vector2 point, Color color)
        {
            var result = Rect(name,parent,size,point).gameObject.AddComponent<Image>();
            result.color = color;
            result.raycastTarget = false;
            return result;
        }

        Image Skin(string name, Transform parent, Vector2 size, Vector2 point, Sprite sprite)
        {
            var image=Image(name,parent,size,point,Color.white);
            theme.Apply(image,sprite,Color.white);
            return image;
        }

        TMP_Text Label(string name, Transform parent, float fontSize, Vector2 size, Vector2 point)
        {
            var result = Rect(name,parent,size,point).gameObject.AddComponent<TextMeshProUGUI>();
            result.fontSize = fontSize;
            result.color = theme.lightInk;
            if (theme.font) result.font = theme.font;
            result.alignment = TextAlignmentOptions.Center;
            result.textWrappingMode = TextWrappingModes.NoWrap;
            result.raycastTarget = false;
            return result;
        }

        void OnDestroy()
        {
            if (economy) economy.MinePaid -= AnimateIncome;
        }
    }
}
