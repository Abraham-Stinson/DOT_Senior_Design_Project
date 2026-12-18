using System;
using PirateGame.Audio;
using PirateGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.Gameplay
{
    internal sealed class LiveChallengeTracker : MonoBehaviour
    {
        private enum RowState { InProgress, Ineligible, Earned }

        private sealed class Row
        {
            public Image Star;
            public TMP_Text Name, Value;
            public RowState? State;
        }

        private BattleMatch match;
        private CampaignChallengeRules rules;
        private GameplayPresentationTheme theme;
        private Row victory, speed, survival;
        private int shownSeconds = -1, shownHealthPercent = -2;
        private bool tutorialSpeedWaitingVisual;
        private bool previewSpeedWaiting;

        internal static LiveChallengeTracker Create(RectTransform parent, Vector2 offset, BattleMatch match,
            CampaignChallengeRules rules, GameplayPresentationTheme theme)
        {
            var panel = Rect("LiveChallengeTracker", parent, new Vector2(240, 144), Vector2.zero);
            panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
            panel.anchoredPosition = offset;
            var background = panel.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            theme.Apply(background, theme.commandPanel, Color.white);

            var tracker = panel.gameObject.AddComponent<LiveChallengeTracker>();
            tracker.match = match;
            tracker.rules = rules;
            tracker.theme = theme;
            tracker.Build(panel);
            tracker.PresentLive();
            return tracker;
        }

        private void Build(RectTransform panel)
        {
            var title = Label("Title", panel, new Vector2(208, 42), new Vector2(0, 48),
                theme.challengeTitleFont, 26, TextAlignmentOptions.Midline);
            title.text = "CHALLENGES";
            title.color = theme.commandInk;

            var rows = Rect("ChallengeRows", panel, new Vector2(204, 84), new Vector2(0, -16));
            victory = CreateRow(rows, CampaignChallenge.Victory, 28, false);
            speed = CreateRow(rows, CampaignChallenge.Speed, 0, true);
            survival = CreateRow(rows, CampaignChallenge.Survival, -28, true);
        }

        private Row CreateRow(RectTransform parent, CampaignChallenge challenge, float y, bool hasValue)
        {
            var row = Rect($"{challenge}Row", parent, new Vector2(204, 26), new Vector2(0, y));
            var star = Rect("StarIcon", row, new Vector2(24, 24), new Vector2(-90, 0)).gameObject.AddComponent<Image>();
            star.preserveAspect = true;
            star.raycastTarget = false;
            var label = Label("ChallengeName", row, new Vector2(115, 26), new Vector2(-16.5f, 0),
                theme.commandKeyFont, 19, TextAlignmentOptions.MidlineLeft);
            label.text = challenge.ToString();
            var value = hasValue ? Label("LiveValue", row, new Vector2(60, 26), new Vector2(71, 0),
                theme.commandActionFont, 19, TextAlignmentOptions.MidlineRight) : null;
            return new Row { Star = star, Name = label, Value = value };
        }

        internal void PresentLive()
        {
            if (!match || match.Result.HasValue) return;
            double? activeSeconds = match.SpeedChallengeSeconds;
            ApplySpeedWaitingVisual(previewSpeedWaiting || !activeSeconds.HasValue);
            var ship = match.PlayerHeadquarters;
            float healthRatio = ship ? Mathf.Clamp01(ship.HealthNormalized) : 0f;
            int maxHealth = ship ? ship.MaxHealth : 0;
            SetState(victory, RowState.InProgress);
            SetState(speed, !activeSeconds.HasValue || rules.IsSpeedEligible(activeSeconds.Value) ? RowState.InProgress : RowState.Ineligible);
            SetState(survival, rules.IsSurvivalEligible(healthRatio, maxHealth) ? RowState.InProgress : RowState.Ineligible);
            SetValues(activeSeconds ?? 0d, healthRatio, maxHealth);
        }

        internal void PresentResult(BattleMatchResult result)
        {
            ApplySpeedWaitingVisual(false);
            var earned = result.EarnedChallenges ?? rules.Evaluate(result);
            SetState(victory, (earned & CampaignChallenge.Victory) != 0 ? RowState.Earned : RowState.Ineligible);
            SetState(speed, (earned & CampaignChallenge.Speed) != 0 ? RowState.Earned : RowState.Ineligible);
            SetState(survival, (earned & CampaignChallenge.Survival) != 0 ? RowState.Earned : RowState.Ineligible);
            var metrics = result.CampaignMetrics;
            SetValues(metrics?.SpeedSeconds ?? 0d, metrics?.HealthRatio ?? 0f, metrics?.ShipMaxHealth ?? 0);
            if (metrics is { SpeedSeconds: null }) speed.Value.text = "—";
        }

        internal void SetTutorialSpeedWaitingVisual(bool waiting)
        {
            if (previewSpeedWaiting == waiting) return;
            previewSpeedWaiting = waiting;
            PresentLive();
        }

        private void ApplySpeedWaitingVisual(bool waiting)
        {
            if (tutorialSpeedWaitingVisual == waiting) return;
            tutorialSpeedWaitingVisual = waiting;
            speed.Value.fontSize = waiting ? 16f : 19f;
            speed.Value.rectTransform.sizeDelta = new Vector2(waiting ? 124f : 60f, 26f);
            speed.Value.rectTransform.anchoredPosition = new Vector2(waiting ? 39f : 71f, 0f);
            shownSeconds = -1;
            if (waiting)
            {
                int limit = rules.speedLimitSeconds;
                speed.Value.text = FormattableString.Invariant($"{limit / 60:00}:{limit % 60:00} · Paused");
            }
        }

        private void SetValues(double activeSeconds, float healthRatio, int maxHealth)
        {
            int seconds = (int)Math.Ceiling(Math.Max(0d, rules.speedLimitSeconds - activeSeconds));
            if (!tutorialSpeedWaitingVisual && shownSeconds != seconds)
            {
                if (shownSeconds >= 0 && seconds > 0 && seconds <= 10) GameAudio.PlayChallengeTimerTick();
                shownSeconds = seconds;
                speed.Value.text = FormattableString.Invariant($"{seconds / 60:00}:{seconds % 60:00}");
            }

            int healthPercent = maxHealth > 0 ? Mathf.RoundToInt(healthRatio * 100f) : -1;
            if (shownHealthPercent == healthPercent) return;
            shownHealthPercent = healthPercent;
            if (healthPercent < 0) survival.Value.text = "—";
            else survival.Value.SetText("{0}%", healthPercent);
        }

        private void SetState(Row row, RowState state)
        {
            if (row.State == state) return;
            row.State = state;
            row.Star.sprite = state == RowState.Earned ? theme.challengeEarnedStar : theme.challengeUnearnedStar;
            row.Name.color = state == RowState.Ineligible ? theme.challengeInactiveInk : theme.commandInk;
            if (row.Value) row.Value.color = row.Name.color;
        }

        private static RectTransform Rect(string name, RectTransform parent, Vector2 size, Vector2 point)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = point;
            return rect;
        }

        private static TMP_Text Label(string name, RectTransform parent, Vector2 size, Vector2 point, TMP_FontAsset font,
            float fontSize, TextAlignmentOptions alignment)
        {
            var label = Rect(name, parent, size, point).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }
    }
}
