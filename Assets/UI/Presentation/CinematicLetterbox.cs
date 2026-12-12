using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class CinematicLetterbox : MonoBehaviour
    {
        [SerializeField] private Image topBar, bottomBar;
        [SerializeField, Range(0f, 540f)] private float letterboxHeight = 170f;
        [SerializeField] private Color letterboxColor = new Color32(16, 39, 53, 255);
        [SerializeField, Min(.01f)] private float letterboxOpenDuration = .40f;
        [SerializeField, Min(.01f)] private float letterboxCloseDuration = .35f;

        private float openness;
        public float OpenDuration => letterboxOpenDuration;
        public float CloseDuration => letterboxCloseDuration;
        public bool Ready => topBar && bottomBar;

        public void Show(float fraction)
        {
            openness = Mathf.Clamp01(fraction);
            Apply();
        }

        private void OnRectTransformDimensionsChange() => Apply();

        private void Apply()
        {
            if (!Ready) return;
            float portion = letterboxHeight / 1080f;
            float distance = (1f - openness) * portion * ((RectTransform)transform).rect.height;
            var color = letterboxColor;
            color.a = 1f;
            topBar.color = bottomBar.color = color;
            Place(topBar.rectTransform, 1f - portion, 1f, distance);
            Place(bottomBar.rectTransform, 0f, portion, -distance);
        }

        private static void Place(RectTransform bar, float min, float max, float offset)
        {
            bar.anchorMin = new Vector2(0f, min);
            bar.anchorMax = new Vector2(1f, max);
            bar.offsetMin = bar.offsetMax = new Vector2(0f, offset);
        }
    }
}
