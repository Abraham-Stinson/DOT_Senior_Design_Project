using TMPro;
using UnityEngine;

namespace PirateGame.UI
{
    public sealed class TutorialHUD : MonoBehaviour
    {
        [SerializeField] private RectTransform panel, keycaps;
        [SerializeField] private CanvasGroup panelFade, contentFade;
        [SerializeField] private TMP_Text instruction, secondary;
        [SerializeField] private TMP_Text[] keys;
        [SerializeField] private TutorialTargetIndicator targetIndicator;
        [SerializeField, Min(0)] private float openDuration = .20f, changeDuration = .15f, closeDuration = .20f;
        private string nextInstruction, nextSecondary;
        private string[] nextKeys;
        private bool visible, suspended, pending;
        private float opacity;

        public TutorialTargetIndicator Targets => targetIndicator;

        private void Awake()
        {
            panelFade.alpha = 0f;
            panel.gameObject.SetActive(false);
        }

        public void Show(string text, string[] controls = null, string note = null)
        {
            targetIndicator.Clear();
            nextInstruction = text;
            nextSecondary = note;
            nextKeys = controls;
            if (!visible || opacity <= 0f) ApplyContent();
            else pending = true;
            visible = true;
            panel.gameObject.SetActive(true);
        }

        public void Hide()
        {
            visible = pending = false;
            targetIndicator.Clear();
        }

        public void SetSuspended(bool value)
        {
            if (suspended == value) return;
            suspended = value;
            panelFade.alpha = value ? 0f : Mathf.SmoothStep(0f, 1f, opacity);
            targetIndicator.SetSuspended(value);
        }

        private void Update()
        {
            if (suspended) return;
            float delta = Time.unscaledDeltaTime;
            opacity = Advance(opacity, visible ? 1f : 0f, visible ? openDuration : closeDuration, delta);
            panelFade.alpha = Mathf.SmoothStep(0f, 1f, opacity);
            if (!visible && opacity == 0f)
            {
                panel.gameObject.SetActive(false);
                return;
            }
            contentFade.alpha = Advance(contentFade.alpha, pending ? 0f : 1f, changeDuration * .5f, delta);
            if (pending && contentFade.alpha == 0f)
            {
                ApplyContent();
                if (changeDuration > 0f) contentFade.alpha = 0f;
            }
        }

        private void ApplyContent()
        {
            pending = false;
            instruction.text = nextInstruction;
            secondary.text = nextSecondary ?? string.Empty;
            secondary.gameObject.SetActive(!string.IsNullOrEmpty(nextSecondary));
            float y = 52f;
            y += PositionText(instruction, y, 27f);
            int count = Mathf.Min(nextKeys?.Length ?? 0, keys.Length);
            float rowWidth = 0f;
            for (int i = 0; i < keys.Length; i++)
            {
                var cap = (RectTransform)keys[i].transform.parent;
                cap.gameObject.SetActive(i < count);
                if (i >= count) continue;
                keys[i].text = nextKeys[i];
                float width = Mathf.Max(32f, Mathf.Ceil(keys[i].preferredWidth) + 20f);
                cap.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                rowWidth += width;
            }
            keycaps.gameObject.SetActive(count > 0);
            if (count > 0)
            {
                keycaps.anchoredPosition = new Vector2(0f, -y - 4f);
                float x = -(rowWidth + 6f * (count - 1)) * .5f;
                for (int i = 0; i < count; i++)
                {
                    var cap = (RectTransform)keys[i].transform.parent;
                    cap.anchoredPosition = new Vector2(x + cap.rect.width * .5f, 0f);
                    x += cap.rect.width + 6f;
                }
                y += 32f;
            }
            if (secondary.gameObject.activeSelf) y += 4f + PositionText(secondary, y + 4f, 21f);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Clamp(y + 12f, 110f, 180f));
            contentFade.alpha = 1f;
        }

        private static float PositionText(TMP_Text label, float y, float minimumHeight)
        {
            var rect = label.rectTransform;
            float height = Mathf.Max(minimumHeight, Mathf.Ceil(label.GetPreferredValues(label.text, rect.rect.width, 0f).y));
            rect.anchoredPosition = new Vector2(0f, -y);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            return height;
        }

        private static float Advance(float current, float target, float duration, float delta) =>
            duration <= 0f ? target : Mathf.MoveTowards(current, target, delta / duration);
    }
}
