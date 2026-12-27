using System;
using UnityEngine;

namespace PirateGame.UI
{
    public sealed class TutorialTargetIndicator : MonoBehaviour
    {
        [SerializeField] private RectTransform worldArrow, cardBorder;
        [SerializeField, Min(0)] private float arrowAmplitude = 7f;
        [SerializeField, Min(.01f)] private float arrowPeriod = .9f;
        private readonly Vector3[] corners = new Vector3[4];
        private Transform worldTarget;
        private RectTransform cardTarget;
        private Camera fieldCamera, canvasCamera;
        private Vector3 worldOffset;
        private Func<bool> available;
        private bool suspended;
        private float elapsed;
        private TutorialCardGlow glow;

        private void Awake()
        {
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            glow = cardBorder.gameObject.AddComponent<TutorialCardGlow>();
            glow.raycastTarget = false;
            glow.color = new Color32(255, 211, 120, 255);
        }

        public void FollowWorld(Transform target, Camera camera, Vector3 offset, Func<bool> isAvailable = null)
        {
            Clear();
            worldTarget = target;
            fieldCamera = camera;
            worldOffset = offset;
            available = isAvailable;
        }

        public void FollowCard(RectTransform target)
        {
            Clear();
            cardTarget = target;
        }

        public void Clear()
        {
            worldTarget = null;
            cardTarget = null;
            available = null;
            SetTargetsVisible(false, false);
        }

        public void SetSuspended(bool value)
        {
            suspended = value;
            if (value) SetTargetsVisible(false, false);
        }

        private void LateUpdate()
        {
            if (suspended) return;
            elapsed += Time.unscaledDeltaTime;
            SetTargetsVisible(PositionArrow(), PositionCardBorder());
        }

        private bool PositionArrow()
        {
            if (!worldTarget || !worldTarget.gameObject.activeInHierarchy || !fieldCamera || available?.Invoke() == false)
                return false;
            var screen = fieldCamera.WorldToScreenPoint(worldTarget.position + worldOffset);
            var area = (RectTransform)transform;
            if (screen.z <= 0f || !RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, canvasCamera, out var local))
                return false;
            local.y += worldArrow.rect.height * .5f + 11f + arrowAmplitude * Mathf.Sin(elapsed * 2f * Mathf.PI / arrowPeriod);
            var halfSize = worldArrow.rect.size * .5f;
            if (!area.rect.Contains(local - halfSize) || !area.rect.Contains(local + halfSize)) return false;
            worldArrow.anchoredPosition = local;
            return true;
        }

        private bool PositionCardBorder()
        {
            if (!cardTarget || !cardTarget.gameObject.activeInHierarchy) return false;
            cardTarget.GetWorldCorners(corners);
            var min = (Vector2)transform.InverseTransformPoint(corners[0]);
            var max = (Vector2)transform.InverseTransformPoint(corners[2]);
            cardBorder.anchoredPosition = (min + max) * .5f;
            cardBorder.sizeDelta = max - min + Vector2.one * (2f * TutorialCardGlow.Spread);
            glow.canvasRenderer.SetAlpha(.76f + .20f * Mathf.Sin(elapsed * 2f * Mathf.PI / 1.65f));
            return true;
        }

        private void SetTargetsVisible(bool world, bool card)
        {
            if (worldArrow.gameObject.activeSelf != world) worldArrow.gameObject.SetActive(world);
            if (cardBorder.gameObject.activeSelf != card) cardBorder.gameObject.SetActive(card);
        }
    }
}
