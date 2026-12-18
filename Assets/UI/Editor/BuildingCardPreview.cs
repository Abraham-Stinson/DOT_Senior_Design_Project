using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI.Editor
{
    [InitializeOnLoad]
    public static class BuildingCardPreview
    {
        const string Pending = "PirateGame.BuildingCardPreview.Pending";
        const string Menu = "Tools/UI/Preview Building Cards";
        const string RootName = "Building Cards — Editor Preview";
        static GameObject board;
        static bool startedPlay;
        static readonly Color Ink = new Color32(25, 56, 76, 255);

        static BuildingCardPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
                SessionState.EraseBool(Pending);
                startedPlay = true;
                Show();
            };
        }

        [MenuItem(Menu)]
        static void Toggle()
        {
            if (!EditorApplication.isPlaying)
            {
                SessionState.SetBool(Pending, true);
                EditorApplication.EnterPlaymode();
            }
            else if (board)
            {
                board.SetActive(false);
                Object.Destroy(board);
                if (startedPlay) EditorApplication.ExitPlaymode();
            }
            else Show();
        }

        public static void Show()
        {
            if (!EditorApplication.isPlaying || board) return;
            var standard = AssetDatabase.LoadAssetAtPath<BuildingCardView>("Assets/UI/Components/BuildingCardStandard.prefab");
            var compact = AssetDatabase.LoadAssetAtPath<BuildingCardView>("Assets/UI/Components/BuildingCardCompact.prefab");
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            if (!standard || !compact || !catalog)
            {
                Debug.LogError("Building Card Preview needs both prefabs and PreviewCatalog.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/UI/Art/Design_System/Fonts/Nunito/Nunito-ExtraBold SDF.asset");
            board = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            board.hideFlags = HideFlags.DontSave;
            var canvas = board.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            var scaler = board.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var cover = background.GetComponent<RectTransform>();
            cover.SetParent(canvas.transform, false);
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.offsetMin = cover.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color32(231, 239, 240, 255);
            background.GetComponent<Image>().raycastTarget = false;

            Label("Building Cards", 0, 450, 50);
            Label("Battle Preparation  ·  Selected 118 × 149  ·  Choices 114 × 143", 0, 370, 26);
            Label("BLUE", -490, 325, 21);
            Label("RED", 490, 325, 21);
            Label("HQ Shop  ·  62 × 70", 0, 90, 26);
            Label("BLUE", -490, 49, 19);
            Label("RED", 490, 49, 19);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * 162f;
                var type = i % 2 == 0 ? BuildingCardContext.Selected : BuildingCardContext.Choices;
                var state = i == 0 ? BuildingCardState.Fixed : BuildingCardState.Normal;
                Add(standard, i, TerritoryOwner.Blue, type, state, x - 490, 223);
                Add(standard, i, TerritoryOwner.Red, type, state, x + 490, 223);
                Add(compact, i, TerritoryOwner.Blue, BuildingCardContext.HqShop, BuildingCardState.Normal, x - 490, -12);
                Add(compact, i, TerritoryOwner.Red, BuildingCardContext.HqShop, BuildingCardState.Normal, x + 490, -12);
            }

            Label("Card states", 0, -130, 28);
            Example("Fixed", 0, standard, BuildingCardContext.Selected, BuildingCardState.Fixed, 0);
            Example("Equipped + Focused", 1, standard, BuildingCardContext.Choices,
                BuildingCardState.Equipped | BuildingCardState.Focused, 2);
            Example("Locked", 2, standard, BuildingCardContext.Choices, BuildingCardState.Locked, 3);
            Example("Disabled", 3, standard, BuildingCardContext.Selected, BuildingCardState.Disabled, 1);
            Example("Empty slot", 4, standard, BuildingCardContext.Selected, BuildingCardState.EmptySlot, -1);
            Example("Focused", 5, compact, BuildingCardContext.HqShop, BuildingCardState.Focused, 1);
            Example("Pressed", 6, compact, BuildingCardContext.HqShop, BuildingCardState.Pressed, 2);
            Example("Unaffordable", 7, compact, BuildingCardContext.HqShop, BuildingCardState.Unaffordable, 3);
            Example("Empty slot", 8, compact, BuildingCardContext.HqShop, BuildingCardState.EmptySlot, -1);

            void Example(string title, int slot, BuildingCardView prefab, BuildingCardContext context,
                BuildingCardState state, int id)
            {
                float x = (slot - 4) * 191f;
                Add(prefab, id, slot % 2 == 0 ? TerritoryOwner.Blue : TerritoryOwner.Red,
                    context, state, x, -265);
                Label(title, x, -368, 19);
            }

            void Add(BuildingCardView prefab, int id, TerritoryOwner team, BuildingCardContext context,
                BuildingCardState state, float x, float y)
            {
                var card = Object.Instantiate(prefab, board.transform);
                var rect = (RectTransform)card.transform;
                rect.anchoredPosition = new Vector2(x, y);
                rect.sizeDelta = context switch
                {
                    BuildingCardContext.Selected => new Vector2(118, 149),
                    BuildingCardContext.Choices => new Vector2(114, 143),
                    _ => new Vector2(62, 70)
                };
                card.Show(catalog, id, team, context, state);
            }

            void Label(string value, float x, float y, float size)
            {
                var obj = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
                var rect = (RectTransform)obj.transform;
                rect.SetParent(board.transform, false);
                rect.sizeDelta = new Vector2(1200, 55);
                rect.anchoredPosition = new Vector2(x, y);
                var tmp = obj.GetComponent<TextMeshProUGUI>();
                tmp.font = font;
                tmp.text = value;
                tmp.fontSize = size;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = Ink;
                tmp.raycastTarget = false;
            }
        }
    }
}
