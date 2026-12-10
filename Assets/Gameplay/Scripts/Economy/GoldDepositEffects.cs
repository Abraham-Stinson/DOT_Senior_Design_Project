using UnityEngine;

namespace PirateGame.Gameplay.Economy
{
    // Part of the ore art so it shares the interpolated replica pose and claim visibility.
    public sealed class GoldDepositEffects : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private SpriteRenderer sparkle;
        [SerializeField, Min(.1f)] private float glowPeriod = 2.6f;
        [SerializeField] private Vector2 glowOpacity = new(.38f, .64f);
        [SerializeField] private Vector2 glowScale = new(.97f, 1.10f);
        [SerializeField, Min(.1f)] private float sparkleInterval = 2.25f;
        [SerializeField, Min(.1f)] private float sparkleDuration = .68f;
        [SerializeField, Range(0f, 1f)] private float sparkleOpacity = .88f;
        [SerializeField, Min(.1f)] private float sparkleSize = .78f;

        private Vector3 sparkleOffset;
        private float phaseOffset;

        private void Awake()
        {
            if (!glow || !sparkle)
            {
                enabled = false;
                return;
            }
            sparkleOffset = sparkle.transform.localPosition;
            phaseOffset = Mathf.Repeat(transform.position.x * .73f, 1f);
        }

        private void LateUpdate()
        {
            float phase = Time.time / glowPeriod + phaseOffset;
            float wave = .5f - .5f * Mathf.Cos(phase * Mathf.PI * 2f);
            glow.color = new Color(1f, 1f, 1f, Mathf.Lerp(glowOpacity.x, glowOpacity.y, wave));
            glow.transform.localScale = Vector3.one * Mathf.Lerp(glowScale.x, glowScale.y, wave);

            float clock = Time.time + phaseOffset * sparkleInterval;
            float elapsed = Mathf.Repeat(clock, sparkleInterval);
            sparkle.enabled = elapsed < sparkleDuration;
            if (!sparkle.enabled) return;

            float envelope = Mathf.Sin(elapsed / sparkleDuration * Mathf.PI);
            float side = Mathf.FloorToInt(clock / sparkleInterval) % 2 == 0 ? 1f : -1f;
            sparkle.transform.localPosition = new Vector3(sparkleOffset.x * side, sparkleOffset.y, sparkleOffset.z);
            sparkle.transform.localScale = Vector3.one * (sparkleSize * Mathf.Lerp(.4f, 1f, envelope));
            sparkle.color = new Color(1f, 1f, 1f, sparkleOpacity * envelope);
        }
    }
}
