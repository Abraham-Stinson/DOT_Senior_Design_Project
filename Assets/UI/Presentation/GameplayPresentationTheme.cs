using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    [CreateAssetMenu(menuName = "Pirate Game/Gameplay Presentation Theme")]
    public sealed class GameplayPresentationTheme : ScriptableObject
    {
        static GameplayPresentationTheme cached;
        public static GameplayPresentationTheme Shared => cached ? cached :
            cached = Resources.Load<GameplayPresentationTheme>("HarborPresentation");

        public Sprite panel, keycap, parchment;
        public TMP_FontAsset font;
        public Color ink = new(.19f,.105f,.065f);
        public Color lightInk = new(1f,.93f,.75f);
        public Color brass = new(.97f,.72f,.37f);
        public Color unavailable = new(.55f,.21f,.16f);
        [Min(20)] public float commandHeight = 32;
        [Min(0)] public float commandGap = 4;
        [Min(110)] public float commandMinWidth = 110;
        [Min(2)] public float labelPadding = 9;
        [Min(10)] public float labelFontSize = 19;
        [Min(.1f)] public float readyPulseHz = .65f;
        [Header("Gold indicator")]
        public Sprite goldIndicatorPanel;
        public TMP_FontAsset goldAmountFont, goldIncomeFont;
        public Color goldAmountInk = new Color32(255, 244, 222, 255);
        public Color goldIncomeInk = new Color32(141, 223, 229, 255);

        [Header("Contextual commands")]
        public Sprite commandPanel, commandKeycap, commandKeycapPressed, commandKeycapUnavailable;
        public TMP_FontAsset commandKeyFont, commandActionFont;
        public Color commandInk = new Color32(255, 244, 222, 255);
        public Color commandKeyInk = new Color32(25, 56, 76, 255);
        public Color commandProgressInk = new Color32(244, 202, 112, 255);

        [Header("HQ Shop")]
        public BuildingCardView compactShopCard;

        [Header("World health bars")]
        public TMP_FontAsset healthBarFont;
        public Color healthBarTrack = new Color32(25, 56, 76, 255);
        public Color healthBarFilled = new Color32(121, 214, 107, 255);
        public Color healthBarEmpty = new Color32(64, 85, 99, 255);
        public Color healthBarInk = new Color32(255, 244, 222, 255);

        [Header("Live Campaign challenges")]
        public TMP_FontAsset challengeTitleFont;
        public Sprite challengeEarnedStar, challengeUnearnedStar;
        public Color challengeInactiveInk = new Color32(112, 131, 141, 255);

        public void Apply(Image image, Sprite sprite, Color tint)
        {
            if (sprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            image.color = tint;
        }

        public void ApplyButton(Button button)
        {
            var feedback = button.GetComponent<ButtonFeedback>();
            var surface = button.transform.Find("Surface");
            if (surface && surface.TryGetComponent<Image>(out var background)) Apply(background, keycap, Color.white);
            if (button.targetGraphic is Image face && (!feedback || face != feedback.overlay)) Apply(face, keycap, Color.white);
            if (button.transition == Selectable.Transition.ColorTint)
            {
                var colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f,.91f,.73f);
                colors.selectedColor = new Color(1f,.87f,.63f);
                colors.pressedColor = new Color(.86f,.72f,.53f);
                colors.disabledColor = new Color(.72f,.68f,.61f);
                button.colors = colors;
            }
            foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                text.color = ink;
                text.fontStyle |= FontStyles.Bold;
                if (font) text.font = font;
            }
        }

        public void StyleMenu(Transform root)
        {
            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite || image.name != "Surface" || !image.transform.parent.TryGetComponent<RectTransform>(out var frame)) continue;
                Vector2 size = frame.sizeDelta;
                if (size.x >= 360 && size.x <= 1050 && size.y >= 145)
                    Apply(image, parchment, Color.white);
            }
            foreach (var button in root.GetComponentsInChildren<Button>(true)) ApplyButton(button);
        }
    }
}
