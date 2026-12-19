using System.Collections;
using System.Globalization;
using System.Linq;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Object;

namespace PirateGame.UI
{
    public sealed class BattlePreparationView
    {
        const int PanelWidth = 740;
        const int PanelHeight = 903;
        const int ChoicesTop = 268;
        const int ChoicesHeight = 370;
        const int DetailsTop = 647;
        static readonly Color Ink = new Color32(25, 56, 76, 255);
        static readonly Color Cream = new Color32(255, 244, 222, 255);
        static readonly Color Gold = new Color32(244, 202, 112, 255);
        static readonly Color Blue = new Color32(38, 116, 169, 255);
        static readonly Color Red = new Color32(172, 64, 73, 255);
        static readonly Color Green = new Color32(45, 128, 86, 255);
        static readonly Color PaleBlue = new Color32(207, 234, 241, 255);
        static readonly Color PanelInk = new Color32(27, 59, 80, 255);
        static Sprite rounded;
        public const int ChoiceColumns = 4;

        [System.Serializable]
        public sealed class Artwork
        {
            public Sprite key, lockIcon;
            public TMP_FontAsset title, bold, extra;
            public BuildingCardView card;
            public MenuKitButton button;
        }

        public enum ActionHint { None, Pick, Unpick }
        public enum ReadyPhase { Selecting, Confirmation, Ready }

        public readonly struct Seat
        {
            public readonly int Cursor, Hand;
            public readonly bool Joined, ReadyFocused, CanReady, CanRandom;
            public readonly ReadyPhase Phase;
            public readonly string Device, ConfirmKey, BackKey, MapKey;
            public readonly ActionHint Hint;

            public Seat(int cursor, bool joined, ReadyPhase phase, bool readyFocused, bool canReady,
                string device, string confirmKey, string backKey, string mapKey, ActionHint hint, bool canRandom, int hand)
            {
                (Cursor, Joined, Phase, ReadyFocused, CanReady) = (cursor, joined, phase, readyFocused, canReady);
                (Device, ConfirmKey, BackKey, MapKey) = (device, confirmKey, backKey, mapKey);
                (Hint, CanRandom, Hand) = (hint, canRandom, hand);
            }
        }

        readonly GameplayPresentationTheme theme = GameplayPresentationTheme.Shared;
        readonly Artwork art;
        readonly PreviewCatalog catalog;
        readonly LoadoutPresenter loadout;
        readonly MonoBehaviour animations;
        readonly RectTransform page, contents;
        readonly RectTransform[] seats = new RectTransform[2];
        readonly Seat?[] rendered = new Seat?[2];
        readonly Image background;
        readonly MenuKitButton fight;
        readonly TMP_Text mapName;
        readonly RectTransform mapBanner;
        RectTransform mapPrompt;
        string mapPromptKey;
        bool mapPromptVisible;
        int renderedAccess = int.MinValue;
        bool renderedShared;
        readonly bool solo;
        int renderedDifficulty = -1;
        bool renderedDifficultyEditable;

        public GameObject Root { get; }

        public BattlePreparationView(Transform parent, Artwork art, PreviewCatalog catalog, LoadoutPresenter loadout,
            bool solo, MonoBehaviour animations = null)
        {
            this.art = art;
            this.catalog = catalog;
            this.loadout = loadout;
            this.solo = solo;
            this.animations = animations;
            var root = new GameObject("Battle Preparation",typeof(RectTransform));
            root.hideFlags = HideFlags.DontSave;
            Root = root;
            var bounds = (RectTransform)root.transform;
            if (parent)
            {
                bounds.SetParent(parent,false);
                bounds.anchorMin = Vector2.zero;
                bounds.anchorMax = Vector2.one;
                bounds.offsetMin = bounds.offsetMax = Vector2.zero;
            }
            else
            {
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;
                var scale = root.AddComponent<CanvasScaler>();
                scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scale.referenceResolution = new Vector2(1920,1080);
                scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            background = root.AddComponent<Image>();
            background.preserveAspect = true;
            background.raycastTarget = false;
            page = Box(root.transform,"Reference layout",0,0,1920,1080);
            page.anchorMin = page.anchorMax = new Vector2(.5f,.5f);
            page.anchoredPosition = new Vector2(-960,540);
            contents = Box(page,"Preparation panels",0,0,1920,1080);
            Text(contents,"Title","BATTLE PREPARATION",625,4,670,76,51,Ink,art.title,TextAlignmentOptions.Center);
            fight = CreateFight();
            mapBanner = Shape(page,"Selected map panel",PanelInk,687,28,546,64);
            mapName = Text(mapBanner,"Map name","",10,3,526,58,38,Cream,art.title,TextAlignmentOptions.Center);
            ShowMap(false);
        }

        public void SetMap(SkirmishMapSelection.MapEntry map)
        {
            background.sprite = map?.thumbnail;
            background.color = background.sprite ? Color.white : Ink;
            mapName.text = map == null ? "MAP PREVIEW UNAVAILABLE" :
                (string.IsNullOrWhiteSpace(map.displayName) ? map.scene.Replace('_',' ') : map.displayName).ToUpperInvariant();
        }

        public void ShowMap(bool visible)
        {
            contents.gameObject.SetActive(!visible);
            mapBanner.gameObject.SetActive(visible);
            if (mapPrompt) SetMapPrompt(mapPromptKey,visible);
        }

        public void Present(Seat blue, Seat red, int victory, bool shared, bool fightReady,
            int difficulty = 0, bool difficultyEditable = true)
        {
            UpdateSeat(0,blue,victory,shared);
            if (solo) UpdateAiSeat(difficulty,difficultyEditable);
            else UpdateSeat(1,red,victory,shared);
            renderedAccess = victory;
            renderedShared = shared;
            fight.interactable = fightReady;
            SetMapPrompt(string.IsNullOrEmpty(blue.MapKey) ? red.MapKey : blue.MapKey,mapBanner.gameObject.activeSelf);
        }

        void UpdateSeat(int player, Seat state, int victory, bool shared)
        {
            if (renderedAccess == victory && renderedShared == shared && rendered[player].Equals(state)) return;
            if (seats[player])
            {
                seats[player].gameObject.SetActive(false);
                Destroy(seats[player].gameObject);
            }
            int x = player == 0 ? 120 : 1060;
            var seat = Box(contents,$"Seat {player + 1}",x,84,PanelWidth,PanelHeight);
            seats[player] = seat;
            rendered[player] = state;
            if (player == 1 && !state.Joined) Waiting(seat,shared);
            else Panel(seat,player,state,victory);
        }

        RectTransform PlayerSurface(RectTransform seat, int player, string device, string playerLabel = null)
        {
            Shape(seat,"Panel shadow",new Color(0,0,0,.28f),0,8,PanelWidth,PanelHeight);
            var shell = Shape(seat,"Player " + (player + 1),PanelInk,0,0,PanelWidth,PanelHeight);
            var header = Shape(shell,"Team header",player == 0 ? Blue : Red,7,7,726,63);
            Shape(header,"Team header light",new Color(1,1,1,.16f),5,4,716,34);
            Text(header,"Player",playerLabel ?? $"PLAYER {player + 1}",19,0,320,63,47,Cream,art.title);
            Text(header,"Seat status",device,366,0,338,63,18,Cream,art.extra,TextAlignmentOptions.Right);
            return shell;
        }

        void Panel(RectTransform seat, int player, Seat model, int victory)
        {
            var team = player == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red;
            string teamName = player == 0 ? "BLUE TEAM" : "RED TEAM";
            var shell = PlayerSurface(seat,player,string.IsNullOrEmpty(model.Device) ? teamName : $"{teamName}  ·  {model.Device}");
            int inspected = model.Cursor;
            var selected = Shape(shell,"Selected tray",Cream,18,76,704,184);
            Text(selected,"Selected heading","SELECTED",19,0,420,32,27,Ink,art.extra);
            for (int slot = 0; slot < BattleCards.SlotCount; slot++)
            {
                int id = loadout.Equipped(player,slot);
                var state = id < 0 ? BuildingCardState.EmptySlot : slot == 0 ? BuildingCardState.Fixed : BuildingCardState.Normal;
                PutCard(selected,id,team,BuildingCardContext.Selected,state,27 + slot * 133,31,118,149,false,false);
            }

            var choices = Shape(shell,"Choices tray",new Color32(48,89,115,255),18,ChoicesTop,704,ChoicesHeight);
            Text(choices,"Choices heading","CHOICES",19,3,420,32,27,Cream,art.extra);
            const int cardWidth = 112, cardHeight = 140, pitch = 155, rowPitch = 150, columns = ChoiceColumns;
            int count = catalog.cards.Length;
            int rowCount = (count + columns - 1) / columns;
            var viewport = Box(choices,"Choices viewport",0,31,704,306);
            if (rowCount > 2) viewport.gameObject.AddComponent<RectMask2D>();
            int firstVisibleRow = Mathf.Clamp(inspected / columns - 1,0,Mathf.Max(0,rowCount - 2));
            var grid = Box(viewport,"Choices grid",0,-firstVisibleRow * rowPitch,704,rowCount * rowPitch);
            RectTransform focused = null;
            float choiceCenter = 0;
            for (int id = 0; id < count; id++)
            {
                bool locked = id > 0 && !loadout.IsAvailable(id,victory);
                bool equipped = id > 0 && loadout.EquippedSlot(player,id) > 0;
                var state = locked ? BuildingCardState.Locked : equipped ? BuildingCardState.Equipped : BuildingCardState.Normal;
                if (id == 0 && !model.CanRandom) state |= BuildingCardState.Disabled;
                bool hasFocus = model.Joined && model.Phase == ReadyPhase.Selecting && !model.ReadyFocused && inspected == id;
                if (hasFocus) state |= BuildingCardState.Focused;
                int cardX = 62 + (id % columns) * pitch;
                int cardY = 6 + id / columns * rowPitch;
                var card = PutCard(grid,id,team,BuildingCardContext.Choices,state,cardX,cardY,cardWidth,cardHeight,equipped,locked);
                if (hasFocus)
                {
                    focused = card;
                    choiceCenter = cardX + cardWidth * .5f;
                }
            }
            if (focused)
            {
                focused.SetAsLastSibling();
                CardPrompt(choices,model,choiceCenter,337);
                if (animations) animations.StartCoroutine(ScaleFocus(focused));
                else focused.localScale = new Vector3(1.09f,1.09f,1);
            }
            Details(shell,team,inspected,victory);
            Footer(shell,model);
            if (model.Phase == ReadyPhase.Confirmation) Confirmation(shell,model);
        }

        void Confirmation(RectTransform shell, Seat model)
        {
            Shape(shell,"Ready dimmer",new Color(.05f,.12f,.17f,.79f),18,ChoicesTop,704,586);
            var dialog = Shape(shell,"Ready confirmation",Cream,145,465,450,178);
            Text(dialog,"Ready question","READY?",18,18,414,66,47,Ink,art.title,TextAlignmentOptions.Center);
            Prompt(dialog,model.ConfirmKey,"READY",124,111);
            Prompt(dialog,model.BackKey,"BACK",326,111);
        }

        void UpdateAiSeat(int difficulty, bool editable)
        {
            if (seats[1] && renderedDifficulty == difficulty && renderedDifficultyEditable == editable) return;
            if (seats[1])
            {
                seats[1].gameObject.SetActive(false);
                Destroy(seats[1].gameObject);
            }
            renderedDifficulty = difficulty;
            renderedDifficultyEditable = editable;
            var seat = Box(contents,"AI Seat",1060,84,PanelWidth,PanelHeight);
            seats[1] = seat;
            var shell = PlayerSurface(seat,1,"RED TEAM","AI");
            var inset = Shape(shell,"Difficulty inset",Cream,18,76,704,809);
            Text(inset,"Difficulty heading","CHOOSE DIFFICULTY",22,211,660,63,48,Ink,art.title,TextAlignmentOptions.Center);
            var value = Shape(inset,"Difficulty card",PanelInk,154,307,396,117);
            string label = difficulty == 0 ? "EASY" : difficulty == 1 ? "NORMAL" : "HARD";
            Text(value,"Difficulty value",label,12,0,372,117,53,Gold,art.title,TextAlignmentOptions.Center);
            if (editable)
            {
                var cue = Fill(inset,"Change difficulty cue",theme.commandPanel,Color.white,192,477,320,49).rectTransform;
                Keycap(cue,theme.commandKeycap,"SHIFT",8,7,81,35,18);
                Text(cue,"Contextual command","CHANGE DIFFICULTY",98,0,214,49,19,Cream,art.extra);
            }
        }

        void Waiting(RectTransform seat, bool shared)
        {
            var shell = PlayerSurface(seat,1,shared ? "RED TEAM  ·  EDITOR" : "RED TEAM");
            var inset = Shape(shell,"Waiting inset",Cream,18,76,704,809);
            var pad = Shape(inset,"Controller medallion",shared ? PaleBlue : new Color32(244,222,200,255),243,114,218,198);
            if (shared) Keycap(pad,art.key,"ENTER",32,69,154,58);
            else DrawGamepad(pad);
            Text(inset,"Connection title",shared ? "JOIN WITH KEYBOARD" : "CONNECT CONTROLLER",24,338,656,61,48,
                Ink,art.title,TextAlignmentOptions.Center);
            Text(inset,"Join instruction",shared ? "Press Enter to join as Player 2." : "Press A on a separate gamepad to join.",
                24,411,656,38,24,Ink,art.bold,TextAlignmentOptions.Center);
            if (shared)
            {
                Text(inset,"Gamepad alternative","Or press A on a separate gamepad.",24,470,656,34,21,Ink,art.bold,TextAlignmentOptions.Center);
            }
        }

        static void DrawGamepad(Transform parent)
        {
            Grip("Left grip",58,-19);
            Grip("Right grip",160,19);
            Shape(parent,"Controller body",Ink,29,59,160,62);
            Shape(parent,"Controller inset",new Color32(57,95,118,255),37,65,144,46);
            Fill(parent,"D-pad horizontal",null,Cream,54,84,32,8);
            Fill(parent,"D-pad vertical",null,Cream,66,72,8,32);
            Shape(parent,"Left stick",Ink,94,98,14,14);
            Shape(parent,"Right stick",Ink,115,98,14,14);
            for (int i = 0; i < 4; i++)
                Shape(parent,"Face button",i == 3 ? Gold : Cream,135 + i % 2 * 13,76 + i / 2 * 13,10,10);

            void Grip(string label, float x, float angle)
            {
                var grip = Shape(parent,label,Ink,0,0,50,58);
                grip.pivot = new Vector2(.5f,.5f);
                grip.anchoredPosition = new Vector2(x,-107);
                grip.localRotation = Quaternion.Euler(0,0,angle);
            }
        }

        void Details(RectTransform shell, TerritoryOwner team, int id, int victory)
        {
            var region = Shape(shell,"Building details",PaleBlue,18,DetailsTop,704,207);
            if (id == 0)
            {
                Text(region,"Random mark","?",12,13,121,180,88,Ink,art.extra,TextAlignmentOptions.Center);
                Text(region,"Building name","Random",148,23,510,37,27,Ink,art.extra);
                Text(region,"Catalog description","Pick a random available building!",
                    149,66,510,64,19,Ink,art.bold);
                return;
            }
            var info = catalog.cards[id];
            var entry = catalog.gameplayCards.Get(id);
            var portrait = entry?.PortraitFor(team);
            if (portrait) ImageSimple(region,"Team portrait",portrait,Color.white,12,13,121,180).preserveAspect = true;
            else ImageSimple(region,"Locked icon",art.lockIcon,Ink,41,74,55,55);
            Text(region,"Building name",info.title,148,23,228,37,27,Ink,art.extra);
            Text(region,"Catalog description",info.description,149,66,218,64,19,Ink,art.bold,wrap:true);
            if (victory < info.requiredVictory)
                Text(region,"Unlock condition",$"WIN CAMPAIGN LEVEL {info.requiredVictory}",148,143,224,29,15,Ink,art.extra);
            Fill(region,"Detail separation",null,new Color(.10f,.22f,.30f,.24f),374,17,1,173);
            if (entry == null || !entry.prefab) return;
            Text(region,"Catalog cost",$"{entry.cost} G",392,10,289,34,28,Ink,art.extra,TextAlignmentOptions.Right);

            var prefab = entry.prefab;
            int row = 0;
            if (prefab.TryGetComponent<BuildingUpgrade>(out var upgrade) && upgrade.Data)
            {
                var levels = Enumerable.Range(1,upgrade.Data.MaxLevel).Select(upgrade.Data.GetStats).ToArray();
                Metric("Health",Join(levels.Select(level => level.maxHealth)));
                if (prefab.GetComponent<CannonTower>())
                {
                    Metric("Damage",Join(levels.Select(level => level.damage)));
                    Metric("Max speed",Join(levels.Select(level => level.maxProjectileSpeed)));
                    Metric("Blast radius",Join(levels.Select(level => level.explosionRadius)));
                }
                else if (prefab.GetComponent<ShieldTower>())
                    Metric("Layers",Join(Enumerable.Range(1,levels.Length).Select(ShieldTower.LayersForLevel)));
                Metric("Cooldown",Join(levels.Select(level => level.cooldown)) + " s");
                Metric("Upgrade","— / " + Join(levels.Skip(1).Select(level => level.upgradeCost)) + " G");
            }
            else
            {
                if (prefab.TryGetComponent<CombatHealth>(out var health)) Metric("Health",$"{health.ConstructionCapacity} HP");
                if (prefab.TryGetComponent<MiningCamp>(out var mine)) Metric("Production",mine.ProductionDescription);
                if (prefab.TryGetComponent<TerritorySource>(out var territory))
                    Metric("Territory radius",territory.Radius.ToString("0.##",CultureInfo.InvariantCulture));
            }

            void Metric(string label, string value)
            {
                float y = 48 + row++ * 24;
                Text(region,label,label,391,y,118,24,17,Ink,art.bold);
                Text(region,label + " value",value,510,y,171,24,18,Ink,art.extra,TextAlignmentOptions.Right);
            }
        }

        static string Join<T>(System.Collections.Generic.IEnumerable<T> values) =>
            string.Join(" / ",values.Select(value => System.Convert.ToString(value,CultureInfo.InvariantCulture)));

        static IEnumerator ScaleFocus(RectTransform card)
        {
            float started = Time.unscaledTime;
            while (card)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - started) / .12f);
                float scale = Mathf.SmoothStep(1,1.09f,progress);
                card.localScale = new Vector3(scale,scale,1);
                if (progress >= 1) yield break;
                yield return null;
            }
        }

        void Footer(RectTransform shell, Seat model)
        {
            if (model.Phase == ReadyPhase.Ready)
            {
                var badge = Shape(shell,"Ready state",Green,22,862,151,33);
                Text(badge,"Ready","READY",0,0,151,33,19,Cream,art.extra,TextAlignmentOptions.Center);
                Prompt(shell,model.BackKey,"UNREADY",640,861);
            }
            else if (!model.Joined)
            {
                Prompt(shell,model.ConfirmKey,"JOIN",98,861);
                Text(shell,"Gamepad join instruction","OR PRESS A ON A GAMEPAD",177,860,440,30,17,Cream,art.extra);
            }
            else if (model.Phase == ReadyPhase.Selecting && model.CanReady)
            {
                Prompt(shell,model.ReadyFocused ? model.ConfirmKey : model.BackKey,"READY",98,861);
                if (model.ReadyFocused)
                {
                    var accent = Shape(shell,"Ready focus",Gold,19,858,158,36);
                    accent.SetSiblingIndex(shell.Find("READY cue").GetSiblingIndex());
                    Prompt(shell,model.BackKey,"BACK",640,861);
                }
            }
        }

        void CardPrompt(RectTransform region, Seat model, float x, float y)
        {
            string action = model.Hint switch
            {
                ActionHint.Pick => "PICK",
                ActionHint.Unpick => "UNPICK",
                _ => null
            };
            if (action != null) Prompt(region,model.ConfirmKey,action,x,y);
        }

        MenuKitButton CreateFight()
        {
            var button = Instantiate(art.button,contents);
            button.name = "FIGHT";
            Position((RectTransform)button.transform,780,1001,360,66);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = "FIGHT";
            label.fontSize = 30;
            button.SetEmphasized(true);
            button.interactable = false;
            foreach (var graphic in button.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
            return button;
        }

        void SetMapPrompt(string binding, bool visible)
        {
            if (binding == mapPromptKey && visible == mapPromptVisible) return;
            mapPromptKey = binding;
            mapPromptVisible = visible;
            if (mapPrompt)
            {
                mapPrompt.gameObject.SetActive(false);
                Destroy(mapPrompt.gameObject);
                mapPrompt = null;
            }
            if (string.IsNullOrEmpty(binding)) return;
            mapPrompt = Fill(page,"Map input",theme.commandPanel,Color.white,120,1006,324,51).rectTransform;
            Keycap(mapPrompt,theme.commandKeycap,binding,9,8,45,35);
            Text(mapPrompt,"Map instruction",visible ? "RELEASE TO RETURN" : "HOLD TO SHOW MAP",
                64,5,246,41,19,Cream,art.extra);
        }

        void Prompt(RectTransform parent, string action, string command, float center, float y)
        {
            int keyWidth = action == "BACKSPACE" ? 88 : 59;
            int width = keyWidth + 87;
            float x = Mathf.Clamp(center - width / 2,8,parent.rect.width - width - 8);
            var prompt = Fill(parent,command + " cue",theme.commandPanel,Color.white,x,y,width,30).rectTransform;
            Keycap(prompt,theme.commandKeycap,action,4,3,keyWidth,24,14);
            Text(prompt,"Contextual command",command,keyWidth + 10,1,73,28,16,Cream,art.extra);
        }

        RectTransform PutCard(RectTransform parent, int id, TerritoryOwner team, BuildingCardContext context,
            BuildingCardState state, int x, int y, int width, int height, bool check, bool locked)
        {
            var view = Instantiate(art.card,parent);
            bool random = context == BuildingCardContext.Choices && id == 0;
            view.name = random ? "Random" : id < 0 ? "Empty card slot" : catalog.cards[id].title;
            var rect = (RectTransform)view.transform;
            Position(rect,x,y,width,height);
            rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = new Vector2(x + width * .5f,-y - height * .5f);
            if (random) view.ShowChoiceAction("Random",state);
            else view.Show(catalog,id,team,context,state);
            var face = view.transform.Find("Visual/Card face");
            if (context == BuildingCardContext.Selected)
                face.Find("Price row/Gold purse").localScale = Vector3.one * 1.2f;
            else
            {
                // Prevent the cream full-card sprite from showing through the antialiased lower frame.
                var paper = (RectTransform)face.Find("Card background");
                var ink = Instantiate(paper,face);
                ink.SetSiblingIndex(paper.GetSiblingIndex());
                ink.GetComponent<Image>().color = new Color32(29,64,84,255);
                var crop = Box(face,"Portrait paper viewport",0,0,width,height * .655f);
                crop.gameObject.AddComponent<RectMask2D>();
                crop.SetSiblingIndex(paper.GetSiblingIndex());
                paper.SetParent(crop,false);
                Position(paper,0,0,width,height);
            }
            if (random)
                Text(face,"Random mark","?",0,2,width,height * .63f,60,Ink,art.extra,TextAlignmentOptions.Center);
            if (check)
            {
                var shade = face.Find("Portrait shade").GetComponent<Image>();
                shade.enabled = true;
                shade.color = new Color(.08f,.19f,.26f,.25f);
                if (context == BuildingCardContext.Choices) face.Find("Status plate").gameObject.SetActive(false);
                var mark = Shape(face,"Equipped check",Green,width - 36,11,26,26);
                var shortStroke = Fill(mark,"Check short stroke",null,Cream,6,13,7,3).rectTransform;
                shortStroke.localRotation = Quaternion.Euler(0,0,-42);
                var longStroke = Fill(mark,"Check long stroke",null,Cream,10,17,14,3).rectTransform;
                longStroke.localRotation = Quaternion.Euler(0,0,47);
            }
            if (locked)
            {
                face.Find("Lock icon").gameObject.SetActive(false);
                var statusPlate = face.Find("Status plate");
                var existingStatus = statusPlate.GetComponentInChildren<TMP_Text>(true);
                string unlock = existingStatus.text;
                statusPlate.gameObject.SetActive(false);
                var cover = Shape(face,"Locked portrait",new Color32(72,93,109,
                    id < catalog.gameplayCards.Count ? (byte)170 : (byte)255),4,4,width - 8,height * .63f - 4);
                cover.SetSiblingIndex(face.Find("Information plate").GetSiblingIndex());
                ImageSimple(cover,"Large lock",art.lockIcon,Cream,(width - 42) * .5f,13,34,34);
                if (unlock.Length > 0)
                {
                    var plate = Shape(cover,"Unlock badge",PanelInk,14,51,width - 36,22);
                    Text(plate,"Unlock label",unlock,0,0,width - 36,22,14,Cream,art.extra,TextAlignmentOptions.Center);
                }
            }
            return rect;
        }

        void Keycap(Transform parent, Sprite sprite, string label, float x, float y, float width, float height, int size = 19)
        {
            var rect = Fill(parent,label + " keycap",sprite,Color.white,x,y,width,height).rectTransform;
            Text(rect,"Key label",label,0,0,width,height,size,Ink,art.extra,TextAlignmentOptions.Center);
        }

        static RectTransform Shape(Transform parent, string name, Color color, float x, float y, float width, float height)
        {
            if (!rounded)
            {
                const int size = 40;
                const float radius = 15;
                var texture = new Texture2D(size,size,TextureFormat.RGBA32,false) { hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (int row = 0; row < size; row++)
                    for (int col = 0; col < size; col++)
                    {
                        float dx = Mathf.Max(0,Mathf.Abs(col + .5f - size * .5f) - (size * .5f - radius));
                        float dy = Mathf.Max(0,Mathf.Abs(row + .5f - size * .5f) - (size * .5f - radius));
                        byte alpha = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy)));
                        pixels[row * size + col] = new Color32(255,255,255,alpha);
                    }
                texture.SetPixels32(pixels);
                texture.Apply(false,true);
                rounded = Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,
                    SpriteMeshType.FullRect,new Vector4(16,16,16,16));
                rounded.hideFlags = HideFlags.HideAndDontSave;
            }
            return Fill(parent,name,rounded,color,x,y,width,height).rectTransform;
        }

        static Image ImageSimple(Transform parent,string name,Sprite sprite,Color tint,float x,float y,float width,float height)
        {
            var image = Fill(parent,name,sprite,tint,x,y,width,height);
            image.type = Image.Type.Simple;
            return image;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.SetParent(parent,false);
            Position(rect,x,y,width,height);
            return rect;
        }

        static void Position(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0,1);
            rect.pivot = new Vector2(0,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(width,height);
        }

        static Image Fill(Transform parent,string name,Sprite sprite,Color tint,float x,float y,float width,float height)
        {
            var image = Box(parent,name,x,y,width,height).gameObject.AddComponent<Image>();
            image.color = tint;
            image.sprite = sprite;
            image.raycastTarget = false;
            if (sprite)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.5f;
            }
            return image;
        }

        static TMP_Text Text(Transform parent,string key,string value,float x,float y,float width,float height,
            float size,Color color,TMP_FontAsset font,TextAlignmentOptions align = TextAlignmentOptions.Left,bool wrap = false)
        {
            float lineBox = Mathf.Max(height,size * 1.58f);
            var text = Box(parent,key,x,y - (lineBox - height) * .5f,width,lineBox).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
        }
    }
}
