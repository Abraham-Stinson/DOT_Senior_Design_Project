using System.Globalization;
using PirateGame.Audio;
using PirateGame.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class LevelObjectiveOverlay : MonoBehaviour
    {
        [SerializeField] private Image dimmer;
        [SerializeField] private Shader spotlightShader;
        [SerializeField] private RectTransform content, arrow;
        [SerializeField] private CanvasGroup contentGroup, continueHint, arrowGroup;
        [SerializeField] private CampaignBadges badges;
        [SerializeField] private TMP_Text speedDescription, survivalDescription;
        [SerializeField] private Color dimColor = new Color32(25, 56, 76, 255);
        [SerializeField, Range(0f, 1f)] private float dimAlpha = .65f;
        [SerializeField, Min(0f)] private float spotlightPadding = 18f, spotlightFeather = 30f;
        [SerializeField, Min(0f)] private float arrowMovementAmplitude = 12f;
        [SerializeField, Min(.01f)] private float arrowMovementPeriod = .9f;
        [SerializeField, Min(.01f)] private float openDuration = .30f, closeDuration = .25f;

        private static readonly int HoleId = Shader.PropertyToID("_Hole"), AreaId = Shader.PropertyToID("_Area");
        private Material materialInstance;
        private ClassicPirateArt target;
        private Camera fieldCamera;
        private Vector2 displayPosition;
        private float visibility, time;
        private bool closing;
        public bool CanContinue => !closing && visibility >= 1f;
        public bool IsClosed => closing && visibility <= 0f;
        public bool Ready => dimmer && spotlightShader && content && arrow && contentGroup && continueHint &&
            arrowGroup && badges != null && speedDescription && survivalDescription;

        public void Begin(ClassicPirateArt enemy, Camera camera, CampaignChallengeRules rules, CampaignChallenge earned)
        {
            target = enemy;
            fieldCamera = camera;
            displayPosition = content.anchoredPosition;
            materialInstance = new Material(spotlightShader);
            dimmer.material = materialInstance;
            int limit = rules.speedLimitSeconds;
            string duration = limit % 60 == 0 ? $"{limit / 60} minutes" : $"{limit} seconds";
            speedDescription.text = $"Win within {duration}.";
            string minimum = (rules.survivalMinimum * 100f).ToString("0.##", CultureInfo.InvariantCulture);
            survivalDescription.text = $"Win with at least {minimum}% ship health.";
            badges.Present((int)earned);
            GameAudio.PlayUiSlide();
            GameAudio.PlayParchmentWrite();
            Tick(0f);
        }

        public void Continue()
        {
            if (CanContinue)
            {
                closing = true;
                GameAudio.PlayParchmentCheckmark();
                GameAudio.PlayBattleFoghorn();
            }
        }

        public void Tick(float delta)
        {
            time += delta;
            visibility = Mathf.MoveTowards(visibility, closing ? 0f : 1f, delta / (closing ? closeDuration : openDuration));
            float eased = Mathf.SmoothStep(0f, 1f, visibility);
            var color = dimColor;
            color.a = dimAlpha * eased;
            dimmer.color = color;
            content.anchoredPosition = displayPosition - Vector2.up * (100f * (1f - eased));
            contentGroup.alpha = eased;
            continueHint.alpha = CanContinue ? 1f : 0f;
            UpdateSpotlight(eased);
        }

        private void UpdateSpotlight(float opacity)
        {
            arrowGroup.alpha = 0f;
            if (!target || !fieldCamera || !target.TryGetVisualBounds(out var bounds))
            {
                materialInstance.SetVector(HoleId, Vector4.zero);
                return;
            }

            Vector2 min = new(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 8; i++)
            {
                var offset = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                var point = fieldCamera.WorldToScreenPoint(bounds.center + Vector3.Scale(bounds.extents, offset));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(dimmer.rectTransform, point, null, out var local);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            var center = (min + max) * .5f;
            var half = (max - min) * .5f + Vector2.one * spotlightPadding;
            var area = dimmer.rectTransform.rect;
            center -= area.center;
            materialInstance.SetVector(HoleId, new Vector4(center.x, center.y, half.x, half.y));
            materialInstance.SetVector(AreaId, new Vector4(area.width, area.height, spotlightFeather, spotlightPadding));

            var arrowParent = (RectTransform)arrow.parent;
            var top = dimmer.rectTransform.TransformPoint(new Vector3(center.x + area.center.x, max.y, 0f));
            var localTop = (Vector2)arrowParent.InverseTransformPoint(top);
            float bob = Mathf.Sin(time / arrowMovementPeriod * 2f * Mathf.PI) * arrowMovementAmplitude;
            arrow.anchoredPosition = localTop + Vector2.up * (arrow.rect.height * .5f + 24f + bob);
            arrowGroup.alpha = closing ? 0f : opacity;
        }

        private void OnDestroy()
        {
            if (materialInstance) Destroy(materialInstance);
        }
    }
}
