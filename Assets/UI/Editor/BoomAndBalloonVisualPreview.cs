using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Editor
{
    // The prototype dresses scene instances in Play Mode. Prefabs and serialized styles stay untouched.
    [InitializeOnLoad]
    public static class BoomAndBalloonVisualPreview
    {
        const string Menu = "Tools/UI/Preview Boom & Balloon";
        const string Art = "Assets/UI/Art/Design_System/";
        static readonly Color Ink = new Color32(20, 43, 51, 255);
        static readonly Color Paper = new Color32(240, 231, 213, 255);
        static readonly Color Tide = new Color32(30, 63, 71, 255);
        static readonly Color Smoke = new Color32(46, 66, 76, 255);
        static readonly Color Focus = new Color32(214, 176, 106, 255);
        static readonly HashSet<int> Styled = new();
        static readonly Dictionary<Vector4, Material> EnvironmentMaterials = new();
        static TMP_FontAsset display, body;
        static Sprite rounded;
        static double nextRefresh;

        static BoomAndBalloonVisualPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.ExitingPlayMode) return;
                EditorApplication.update -= Refresh;
                Styled.Clear();
                CoveLayer.Release();
                foreach (var material in EnvironmentMaterials.Values)
                    if (material) Object.DestroyImmediate(material);
                EnvironmentMaterials.Clear();
                if (rounded)
                {
                    var texture = rounded.texture;
                    Object.DestroyImmediate(rounded);
                    Object.DestroyImmediate(texture);
                }
                rounded = null;
            };
        }

        [MenuItem(Menu, true)]
        private static bool InPlayMode() => EditorApplication.isPlaying;

        [MenuItem(Menu)]
        public static void Enable()
        {
            if (!EditorApplication.isPlaying) return;
            display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/UI/Editor/TypographyComparison/lilitaone/LilitaOne-Regular SDF.asset");
            body = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Art + "Fonts/Nunito/Nunito-ExtraBold SDF.asset");
            if (!display || !body) return;
            EditorApplication.update -= Refresh;
            EditorApplication.update += Refresh;
            Refresh();
        }

        private static void Refresh()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < nextRefresh) return;
            nextRefresh = EditorApplication.timeSinceStartup + .05;
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            if (!router || !router.View) return;
            var view = router.View;
            if (router.Current == Page.MainMenu) StyleMenu(view);
            if (router.Current is Page.Local or Page.AI) StylePreparation(view.transform.Find("Battle Preparation"));
            if (router.launch && router.launch.IsActive && router.launch.Context.Mode == PirateGame.Gameplay.BattleMode.Campaign)
            {
                GradeCampaignEnvironment();
                StyleHud();
            }
        }

        private static void StyleMenu(ScreenView view)
        {
            var menu = view.Item("menu").transform;
            if (Styled.Add(menu.GetInstanceID()))
            {
                if (menu.Find("Main Menu Background") is { } oldBackground)
                    oldBackground.gameObject.SetActive(false);
                var cove = CoveLayer.Build(menu);
                var ship = ShowOriginalSprite(cove, "Anchored Classic Pirate",
                    "Assets/Gameplay/Art/ClassicPirateShip/ClassicPirateShip_Blue_Composite.png", 1284, 460, 165, 122);
                if (ship)
                {
                    ship.transform.SetSiblingIndex(3);
                    ship.color = new Color32(137, 108, 91, 255);
                }
                var title = menu.Find("Game Title")?.GetComponent<TMP_Text>() ??
                    view.transform.Find("Game Title")?.GetComponent<TMP_Text>();
                if (title)
                {
                    Place(title.rectTransform, 156, 179, 720, 126);
                    SetText(title, display, 146, Paper, TextAlignmentOptions.MidlineLeft);
                    title.text = "BOOM";
                    var second = NewText(menu, "Boom & Balloon wordmark", "BALLOON", 211, 294, 650, 90, display, 94);
                    second.color = Focus;
                    var amp = NewText(menu, "Wordmark ampersand", "&", 158, 304, 50, 70, display, 57);
                    amp.color = Paper;
                    Block(menu, "Wordmark rule", 164, 402, 414, 2, new Color32(174, 152, 115, 190));
                }

                string[] main = { "campaign", "skirmish", "multiplayer" };
                for (int i = 0; i < main.Length; i++)
                    LayoutButton(view.Item(main[i]), 160, 454 + 69 * i, 410, 57, false);
                string[] utility = { "settings", "credits", "quit" };
                for (int i = 0; i < utility.Length; i++)
                    LayoutButton(view.Item(utility[i]), 155 + 151 * i, 689, 138, 46, true);
            }
            foreach (string key in new[] { "campaign", "skirmish", "multiplayer", "settings", "credits", "quit" })
                PaintButton(view.Item(key), key is "settings" or "credits" or "quit");
        }

        private static void LayoutButton(GameObject obj, float x, float y, float width, float height, bool secondary)
        {
            if (!obj) return;
            Place((RectTransform)obj.transform, x, y, width, height);
            var visual = obj.transform.Find("Visual");
            if (!visual) return;
            var label = visual.Find("Label")?.GetComponent<TMP_Text>();
            if (label && !secondary)
            {
                Place(label.rectTransform, 26, 0, width - 52, height);
                SetText(label, body, 29, Paper, TextAlignmentOptions.MidlineLeft);
            }
            else if (label) label.fontSize = 24;
            if (!secondary)
            {
                Block(visual, "Focus edge", 0, 11, 5, height - 22, Focus);
                var arrow = NewText(visual, "Focus arrow", "›", width - 46, -2, 32, height, body, 38);
                arrow.color = Ink;
            }
        }

        private static void PaintButton(GameObject obj, bool secondary)
        {
            if (!obj || !obj.TryGetComponent<Selectable>(out var button)) return;
            var visual = obj.transform.Find("Visual");
            if (!visual) return;
            bool active = button.IsInteractable();
            bool focused = active && EventSystem.current && EventSystem.current.currentSelectedGameObject == obj;
            bool fightReady = obj.name == "FIGHT" && active;
            Surface(visual.Find("Surface"), focused || fightReady ? Focus :
                active ? new Color32(20, 43, 51, 202) : new Color32(38, 63, 69, 240), !secondary || focused);
            InkLabel(visual, "Label", focused || fightReady ? Ink : active ? Paper : new Color32(180, 192, 188, 255));
            if (visual.Find("Icon")?.GetComponent<Image>() is { } icon) icon.color = focused ? Ink : Paper;
            visual.Find("Focus edge")?.gameObject.SetActive(focused);
            visual.Find("Focus arrow")?.gameObject.SetActive(focused);
        }

        private static void StylePreparation(Transform root)
        {
            if (!root) return;
            var layout = root.Find("Reference layout");
            var content = layout.Find("Preparation panels");
            if (Styled.Add(root.GetInstanceID()))
            {
                var title = content.Find("Title").GetComponent<TMP_Text>();
                Place(title.rectTransform, 676, 35, 568, 62);
                SetText(title, display, 51, Ink, TextAlignmentOptions.Center);
                Place((RectTransform)content.Find("FIGHT"), 827, 961, 266, 61);
            }
            if (root.GetComponent<Image>() is { sprite: not null } map)
                map.color = new Color32(214, 224, 222, 255);
            Surface(layout.Find("Map input"), Tide);
            PaintButton(content.Find("FIGHT")?.gameObject, false);
            foreach (Transform seat in content)
            {
                if ((!seat.name.StartsWith("Seat ") && seat.name != "AI Seat") ||
                    seat.childCount < 2 || !Styled.Add(seat.GetInstanceID())) continue;
                StyleSeat((RectTransform)seat);
            }
        }

        private static void StyleSeat(RectTransform seat)
        {
            bool blue = seat.name == "Seat 1";
            bool ai = seat.name == "AI Seat";
            Place(seat, blue ? 85 : 1285, 128, 550, 765);
            var shell = seat.GetChild(1);
            var team = blue ? new Color32(52, 94, 124, 255) : new Color32(134, 70, 68, 255);
            Surface(seat.GetChild(0), Color.clear, false);
            Surface(shell, Color.clear, false);

            var header = (RectTransform)shell.Find("Team header");
            Place(header, 0, 0, 550, 60);
            Surface(header, team);
            Surface(header.Find("Team header light"), Color.clear, false);
            Place((RectTransform)header.Find("Seat status"), 252, 0, 278, 58);
            SetText(header.Find("Player").GetComponent<TMP_Text>(), display, 34, Paper, TextAlignmentOptions.Left);
            InkLabel(header, "Seat status", Paper);

            // The existing trays retain their four-column navigation and card rendering.
            DockSection(shell.Find("Selected tray"), 0, 72, .72f, Tide);
            DockSection(shell.Find("Choices tray"), 0, 218, .78125f, Smoke);
            DockSection(shell.Find("Building details"), 0, 511, .78125f, Ink);
            var details = shell.Find("Building details");
            if (details)
            {
                Block(details, "Focused information accent", 14, 16, 3, 174, team).transform.SetAsFirstSibling();
                foreach (var label in details.GetComponentsInChildren<TMP_Text>()) label.color = Paper;
                InkLabel(details, "Catalog cost", Focus);
                if (details.Find("Detail separation")?.GetComponent<Image>() is { } rule)
                    rule.color = new Color32(146, 167, 168, 78);
            }
            InkLabel(shell.Find("Selected tray"), "Selected heading", Paper);
            InkLabel(shell.Find("Choices tray"), "Choices heading", Paper);
            DockSection(shell.Find(ai ? "Difficulty inset" : "Waiting inset"), 0, 72, .78125f, Ink);
            var inset = shell.Find(ai ? "Difficulty inset" : "Waiting inset");
            if (inset)
            {
                ((RectTransform)inset).SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 660);
                Surface(inset.Find("Difficulty card"), team);
                foreach (var label in inset.GetComponentsInChildren<TMP_Text>())
                    if (label.name != "Key label") label.color = Paper;
                foreach (Transform item in inset)
                    if (item is RectTransform rect) rect.anchoredPosition += Vector2.up * 68f;
            }
            foreach (Transform item in shell)
            {
                if (item.name is "Ready state" or "Ready focus" or "Gamepad join instruction" ||
                    item.name.EndsWith(" cue"))
                {
                    var rect = (RectTransform)item;
                    rect.anchoredPosition = new Vector2(Mathf.Min(rect.anchoredPosition.x, 408), rect.anchoredPosition.y + 170);
                }
            }
            if (shell.Find("Ready confirmation") is RectTransform confirmation)
            {
                Place(confirmation, 69, 315, 450, 178);
                Surface(confirmation, Paper);
                if (shell.Find("Ready dimmer") is RectTransform dimmer) Place(dimmer, 0, 218, 550, 454);
            }
        }

        private static void DockSection(Transform child, float x, float y, float scale, Color color)
        {
            if (child is not RectTransform rect) return;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.localScale = Vector3.one * scale;
            Surface(child, color);
        }

        private static void StyleHud()
        {
            var field = GameObject.Find("Gameplay presentation");
            if (field && Styled.Add(field.GetInstanceID()))
            {
                var wallet = field.transform.Find("Wallet");
                Surface(wallet, Tide);
                InkLabel(wallet, "Balance", Paper);
                InkLabel(wallet, "Income per minute", Focus);
                Surface(field.transform.Find("LiveChallengeTracker"), Smoke);
                var title = field.transform.Find("LiveChallengeTracker/Title")?.GetComponent<TMP_Text>();
                if (title) SetText(title, body, 21, Focus, title.alignment);
                var shop = field.transform.Find("Ship shop");
                Surface(shop, Tide);
                InkLabel(shop, "Selected card", Paper);
                foreach (var image in field.GetComponentsInChildren<Image>(true))
                {
                    if (image.name == "Command") Surface(image.transform, Ink);
                    if (image.name == "Keycap" && image.transform.parent.name == "Command")
                        image.color = new Color32(226, 219, 204, 255);
                }
            }
            // The tracker updates state colors independently; preserve its dimmed state.
            var tracker = field ? field.transform.Find("LiveChallengeTracker") : null;
            if (tracker)
            {
                var theme = GameplayPresentationTheme.Shared;
                foreach (var label in tracker.GetComponentsInChildren<TMP_Text>())
                {
                    if (label.name is not ("ChallengeName" or "LiveValue")) continue;
                    if (label.color == theme.commandInk) label.color = Paper;
                    else if (label.color == theme.challengeInactiveInk) label.color = new Color32(164, 178, 174, 255);
                }
            }
            var tutorial = Object.FindFirstObjectByType<TutorialHUD>();
            if (!tutorial || !Styled.Add(tutorial.GetInstanceID())) return;
            var panel = tutorial.transform.Find("Panel");
            if (!panel) return;
            Surface(panel, Tide);
            InkLabel(panel, "Content/InstructionText", Paper);
            InkLabel(panel, "Content/OptionalSecondaryText", Paper);
            InkLabel(panel, "Content/KeycapGroup/Or", Paper);
            if (panel.Find("Content/KeycapGroup") is { } keycaps)
                foreach (var image in keycaps.GetComponentsInChildren<Image>(true))
                    image.color = new Color32(226, 219, 204, 255);
            var heading = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (heading) SetText(heading, body, 21, Focus, heading.alignment);
        }

        private static void GradeCampaignEnvironment()
        {
            var marker = GameObject.Find("Environment");
            if (!marker || marker.scene.name != "Campaign_01" || !Styled.Add(marker.GetInstanceID())) return;
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/UI/Editor/MutedEnvironmentPreview.shader");
            if (!shader) return;
            foreach (var root in marker.scene.GetRootGameObjects())
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Vector4 grade = renderer.name switch
                {
                    "Sky" => new(.85f, .91f, .94f, .80f),
                    "Clouds" => new(.91f, .94f, .93f, .78f),
                    "DistantIslands" => new(.90f, .99f, 1.03f, .76f),
                    "DistantSea" => new(.74f, .85f, .88f, .79f),
                    "SeaVisual" or "UnderwaterOverlay" or "UnderwaterDecoration" => new(.65f, .82f, .79f, .79f),
                    "Terrain Body" when renderer.transform.parent.name == "Terrain artwork" => new(.94f, .97f, 1.02f, .78f),
                    "Back Vegetation" or "Front Vegetation" when renderer.transform.parent.name == "Terrain artwork" =>
                        new(.94f, .93f, .80f, .76f),
                    _ => Vector4.zero
                };
                if (grade == Vector4.zero) continue;
                if (!EnvironmentMaterials.TryGetValue(grade, out var material))
                {
                    material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                    material.SetVector("_Grade", grade);
                    EnvironmentMaterials.Add(grade, material);
                }
                // Sprite and terrain visibility property block remain owned by the original renderer.
                renderer.sharedMaterial = material;
            }
        }

        private static void InkLabel(Transform root, string path, Color color)
        {
            if (root && root.Find(path)?.GetComponent<TMP_Text>() is { } text) text.color = color;
        }

        private static void SetText(TMP_Text label, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
        {
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static TMP_Text NewText(Transform parent, string name, string value, float x, float y,
            float width, float height, TMP_FontAsset font, float size)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
            text.transform.SetParent(parent, false);
            Place(text.rectTransform, x, y, width, height);
            SetText(text, font, size, Ink, TextAlignmentOptions.MidlineLeft);
            text.text = value;
            text.raycastTarget = false;
            return text;
        }

        private static Image Block(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            Place(image.rectTransform, x, y, width, height);
            image.raycastTarget = false;
            Surface(image.transform, color);
            return image;
        }

        private static Image ShowOriginalSprite(Transform parent, string name, string path,
            float x, float y, float width, float height)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) return null;
            var image = Block(parent, name, x, y, width, height, Color.white);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            return image;
        }

        private static void Surface(Transform surface, Color color, bool visible = true)
        {
            if (!surface || !surface.TryGetComponent<Image>(out var image)) return;
            image.enabled = visible;
            if (!visible) return;
            image.sprite = Rounded();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        private static Sprite Rounded()
        {
            if (rounded) return rounded;
            const int size = 32, radius = 9;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - Mathf.Clamp(x, radius, size - 1 - radius);
                float dy = y - Mathf.Clamp(y, radius, size - 1 - radius);
                texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy))));
            }
            texture.Apply(false, true);
            rounded = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, Vector4.one * radius);
            rounded.hideFlags = HideFlags.HideAndDontSave;
            return rounded;
        }
    }
}
