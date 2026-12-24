using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class CampaignMapScreen : MonoBehaviour
    {
        [SerializeField] private CampaignMapGeometry geometry;
        [SerializeField] private RectTransform mapContent, ship, progressClip, progressFill;
        [SerializeField] private CampaignLevelNode[] nodes;
        [SerializeField] private CampaignLevelPanel panel;
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private Sprite firstVoyageThumbnail;
        [SerializeField] private int badgesPerLevel = 3;
        [SerializeField] private float fullProgressWidth = 240f;

        [Header("Ship motion in map pixels")]
        [SerializeField, Min(1f)] private float maxMoveSpeed = 300f;
        [SerializeField, Min(.01f)] private float accelerationTime = .25f, decelerationTime = .20f;
        [SerializeField, Min(1f)] private float rotationSpeed = 540f;
        [Header("Camera tracking in map pixels")]
        [SerializeField, Min(.01f)] private float cameraSmoothTime = .30f;
        [SerializeField, Min(0f)] private float horizontalDeadZone = 120f, verticalDeadZone = 80f;

        [Header("Level interaction")]
        [SerializeField, Min(.01f)] private float nodeGlowPulsePeriod = 1.2f;
        [SerializeField, Range(0f, 1f)] private float nodeGlowMinAlpha = .35f, nodeGlowMaxAlpha = .85f;
        [SerializeField, Min(0f)] private float nodeGlowMinScale = 1f, nodeGlowMaxScale = 1.15f;
        [SerializeField, Min(.01f)] private float panelShowDuration = .25f, panelHideDuration = .20f;
        [SerializeField, Min(.01f)] private float levelEntryMoveDuration = .5f, levelTransitionDuration = .35f;

        private CampaignRouteMotion motion;
        private CampaignPreviewProgress progress;
        private PreviewStage[] stages;
        private bool[] available;
        private Vector2 trackingCenter, cameraCenter, cameraVelocity;
        private float endpointCameraY, panelVisibility, glowTime, entryTime, entryStartDistance;
        private int activeIndex = -1;
        private Image entryFade;

        public CampaignMapGeometry Geometry => geometry;
        public float RouteDistance => motion?.Distance ?? geometry.ShipStartArcPixels;
        public Vector2 CameraCenterPixels => cameraCenter;
        public bool IsEntering { get; private set; }
        public bool CanFight => isActiveAndEnabled && motion != null && !IsEntering && InApproachArea && panel.CanFight;
        private bool InApproachArea => activeIndex >= 0 && geometry.Levels[activeIndex].CanApproach(motion.Distance);

        public void Present(CampaignPreviewProgress progress, Predicate<CampaignMapGeometry.Level> canPrepare,
            PreviewStage[] stages = null)
        {
            motion = null;
            activeIndex = -1;
            panelVisibility = glowTime = 0f;
            IsEntering = false;
            SetFade(0f);
            panel.SetPresentation(0f, false);
            bool ready = geometry && geometry.TryInitialize();
            if (!ready || geometry.Levels.Length != nodes.Length)
            {
                if (ready)
                    Debug.LogError("Campaign node bindings do not match level metadata.", this);
                return;
            }
            this.progress = progress;
            this.stages = stages;
            var levels = geometry.Levels;
            var initialMotion = new CampaignRouteMotion(geometry.Route, geometry.ShipStartArcPixels, geometry.ShipStartAngle);
            available ??= new bool[nodes.Length];
            int completedCount = 0;
            for (int i = 0; i < levels.Length; i++)
            {
                available[i] = levels[i].Playable && canPrepare(levels[i]);
                nodes[i].GetComponent<RectTransform>().anchoredPosition = geometry.ToMapLocal(levels[i].Pixels);
                nodes[i].ResetHalo();
                PresentNode(i);
                if (progress.IsCompleted(levels[i].sequence)) completedCount++;
            }

            SetCameraCenter(geometry.CameraCenter(levels[0].id));
            geometry.Route.Evaluate(geometry.Route.Length, out var endpoint, out _);
            var safe = geometry.CameraSafeArea;
            endpointCameraY = endpoint.y + geometry.ViewportSize.y * .5f - Mathf.Lerp(safe.yMin, safe.yMax, .82f);
            SetShipPose(initialMotion.Position, initialMotion.Angle);
            SetProgress(completedCount);
            motion = initialMotion;
            UpdateActiveLevel();
            UpdateInteractionVisuals(0f);
        }

        public CampaignMapGeometry.Level StepNavigation(Vector2 input, float deltaTime)
        {
            if (!isActiveAndEnabled || motion == null || deltaTime <= 0f) return null;

            CampaignMapGeometry.Level finished = null;
            if (IsEntering) finished = StepEntry(deltaTime);
            else
            {
                motion.Step(input, deltaTime, maxMoveSpeed, accelerationTime, decelerationTime, rotationSpeed);
                UpdateActiveLevel();
            }
            SetShipPose(motion.Position, motion.Angle);
            FollowShip(deltaTime);
            UpdateInteractionVisuals(deltaTime);
            return finished;
        }

        private void UpdateActiveLevel()
        {
            var levels = geometry.Levels;
            if (activeIndex >= 0 && levels[activeIndex].CanRetain(motion.Distance)) return;

            int previous = activeIndex;
            activeIndex = -1;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < levels.Length; i++)
            {
                if (!available[i] || !levels[i].CanApproach(motion.Distance)) continue;
                float distance = Mathf.Abs(motion.Distance - levels[i].arc_distance_px);
                if (distance >= nearest) continue;
                nearest = distance;
                activeIndex = i;
            }
            if (previous == activeIndex) return;
            if (previous >= 0) PresentNode(previous);
            if (activeIndex < 0) return;

            var level = levels[activeIndex];
            PresentNode(activeIndex);
            var thumbnail = stages != null && level.sequence > 0 && level.sequence <= stages.Length
                ? stages[level.sequence - 1]?.thumbnail : null;
            panel.Present(level, thumbnail ? thumbnail : level.sequence == 1 ? firstVoyageThumbnail : null, EarnedMask(level));
            glowTime = 0f;
        }

        private int EarnedMask(CampaignMapGeometry.Level level) =>
            (int)progress.ChallengesFor(level.sequence) & ((1 << badgesPerLevel) - 1);

        private void PresentNode(int index)
        {
            var level = geometry.Levels[index];
            nodes[index].Present(level, available[index], index == activeIndex, progress.IsCompleted(level.sequence), EarnedMask(level));
        }

        private void UpdateInteractionVisuals(float deltaTime)
        {
            bool showPanel = activeIndex >= 0 && !IsEntering;
            float duration = showPanel ? panelShowDuration : panelHideDuration;
            panelVisibility = Mathf.MoveTowards(panelVisibility, showPanel ? 1f : 0f, deltaTime / duration);
            panel.SetPresentation(panelVisibility, !IsEntering && InApproachArea);

            glowTime = Mathf.Repeat(glowTime + deltaTime, nodeGlowPulsePeriod);
            float wave = .5f - .5f * Mathf.Cos(glowTime / nodeGlowPulsePeriod * 2f * Mathf.PI);
            float alpha = Mathf.Lerp(nodeGlowMinAlpha, nodeGlowMaxAlpha, wave);
            float scale = Mathf.Lerp(nodeGlowMinScale, nodeGlowMaxScale, wave);
            for (int i = 0; i < nodes.Length; i++)
                nodes[i].AnimateHalo(i == activeIndex, alpha, scale, deltaTime);
        }

        public bool TryBeginEntry()
        {
            if (!CanFight || panel.LevelId != geometry.Levels[activeIndex].id) return false;
            IsEntering = true;
            entryTime = 0f;
            entryStartDistance = motion.Distance;
            motion.MoveToEntryDistance(entryStartDistance, 0f);
            UpdateInteractionVisuals(0f);
            return true;
        }

        private CampaignMapGeometry.Level StepEntry(float deltaTime)
        {
            var level = geometry.Levels[activeIndex];
            entryTime += deltaTime;
            float travel = Mathf.SmoothStep(0f, 1f, entryTime / levelEntryMoveDuration);
            motion.MoveToEntryDistance(Mathf.Lerp(entryStartDistance, level.arc_distance_px, travel), rotationSpeed * deltaTime);
            float fade = Mathf.Clamp01((entryTime - levelEntryMoveDuration) / levelTransitionDuration);
            SetFade(Mathf.SmoothStep(0f, 1f, fade));
            return fade >= 1f ? level : null;
        }

        public void RecoverEntry()
        {
            IsEntering = false;
            SetFade(0f);
            UpdateInteractionVisuals(0f);
        }

        private void SetFade(float alpha)
        {
            if (!entryFade && alpha > 0f)
            {
                var overlay = new GameObject("Campaign Entry Fade", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var rect = (RectTransform)overlay.transform;
                rect.SetParent(GetComponentInParent<Canvas>().rootCanvas.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                entryFade = overlay.GetComponent<Image>();
                entryFade.raycastTarget = false;
            }
            if (!entryFade) return;
            entryFade.color = new Color(1f, .96f, .88f, alpha);
            entryFade.enabled = alpha > 0f;
        }

        private void FollowShip(float deltaTime)
        {
            Vector2 ideal = motion.Position + geometry.CameraFollowOffset;
            trackingCenter.x = Mathf.Clamp(trackingCenter.x, ideal.x - horizontalDeadZone, ideal.x + horizontalDeadZone);
            trackingCenter.y = Mathf.Clamp(trackingCenter.y, ideal.y - verticalDeadZone, ideal.y + verticalDeadZone);
            trackingCenter = geometry.ClampCamera(trackingCenter);

            // The eastern frame cannot move further right. Ease into a lower on-screen ship
            // position at the endpoint so the route clears the header while the ship stays in the safe area.
            float length = geometry.Route.Length;
            float endpointWeight = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(length - geometry.ViewportSize.x / 3f, length, motion.Distance));
            var target = trackingCenter;
            target.y = Mathf.Lerp(target.y, endpointCameraY, endpointWeight);
            cameraCenter = geometry.ClampCamera(Vector2.SmoothDamp(cameraCenter, geometry.ClampCamera(target),
                ref cameraVelocity, cameraSmoothTime, Mathf.Infinity, deltaTime));
            ApplyCameraCenter();
        }

        public void SetCameraCenter(Vector2 pixels)
        {
            trackingCenter = cameraCenter = geometry.ClampCamera(pixels);
            cameraVelocity = Vector2.zero;
            ApplyCameraCenter();
        }

        private void ApplyCameraCenter() => mapContent.anchoredPosition = -geometry.ToMapLocal(cameraCenter);

        private void OnDisable()
        {
            motion = null;
            cameraVelocity = Vector2.zero;
            activeIndex = -1;
            IsEntering = false;
            SetFade(0f);
        }

        private void OnDestroy()
        {
            if (entryFade) Destroy(entryFade.gameObject);
        }

        public void SetShipPose(Vector2 pixels, float angle)
        {
            ship.anchoredPosition = geometry.ToMapLocal(pixels);
            ship.localRotation = Quaternion.Euler(0, 0, angle);
        }

        public void SetProgress(int earned)
        {
            int total = geometry.Levels.Length;
            earned = Mathf.Clamp(earned, 0, total);
            progressLabel.text = $"{earned} / {total}";
            float width = fullProgressWidth * earned / total;
            progressClip.gameObject.SetActive(earned > 0);
            progressClip.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            progressFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(21f, width));
        }
    }
}
