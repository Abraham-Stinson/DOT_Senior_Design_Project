using System;
using System.Collections;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class BattleResultOverlay : MonoBehaviour
    {
        private static readonly CampaignChallenge[] ChallengeOrder =
            { CampaignChallenge.Victory, CampaignChallenge.Speed, CampaignChallenge.Survival };

        [SerializeField] private Image backgroundDimmer;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject starGroup, challengePanel;
        [SerializeField] private CanvasGroup starReveal, challengeReveal, buttonReveal;
        [SerializeField] private Image[] stars;
        [SerializeField] private TMP_Text[] challengeNames, challengeValues;
        [SerializeField] private Sprite earnedStar, unearnedStar;
        [SerializeField] private Button replay, returnToCampaign, mainMenu;
        [SerializeField] private Color victoryInk = new Color32(244, 202, 112, 255);
        [SerializeField] private Color defeatInk = new Color32(232, 120, 120, 255);
        [SerializeField] private Color normalInk = new Color32(255, 244, 222, 255);
        [SerializeField] private Color unearnedInk = new Color32(173, 192, 204, 255);

        [Header("Result Animation")]
        [SerializeField, Min(0)] private float postMatchPresentationDelay = 1f;
        [SerializeField, Min(0)] private float backgroundFadeDuration = .35f;
        [SerializeField, Min(0)] private float resultTitleDuration = .30f;
        [SerializeField, Min(0)] private float emptyStarsRevealDuration = .20f;
        [SerializeField, Min(0)] private float starAwardDuration = .35f;
        [SerializeField, Min(1)] private float starPeakScale = 1.15f;
        [SerializeField, Min(0)] private float challengePanelFadeDuration = .25f;
        [SerializeField, Min(0)] private float buttonGroupFadeDuration = .25f;

        private bool begun, inputReady, keysReleased, submitting;
        private int readyFrame;
        private Button[] options;
        private BattleLaunchContext skirmish;

        public Button ReplayButton => replay;
        public Button ReturnToCampaignButton => returnToCampaign;
        public Button MainMenuButton => mainMenu;
        public bool InputReady => inputReady;

        internal void Begin(BattleMatchResult result, Action onReplay, Action onCampaign, Action onMainMenu)
        {
            if (begun) return;
            begun = true;
            var metrics = result.CampaignMetrics;
            var earned = result.EarnedChallenges ?? CampaignChallenge.None;
            Present(result.Won, earned, metrics?.SpeedSeconds, metrics is { ShipMaxHealth: > 0 } health ? health.HealthRatio : null);
            BindButtons(() => { onReplay(); return true; },onCampaign,onMainMenu);
            StartCoroutine(Animate(result.Won, result.Won ? earned : CampaignChallenge.None));
        }

        internal void BeginSkirmish(BattleMatchResult result, BattleLaunchContext context, Func<bool> onRematch,
            Action onSkirmish, Action onMainMenu)
        {
            if (begun) return;
            begun = true;
            skirmish = context;
            PresentSkirmish(result);
            BindButtons(onRematch,onSkirmish,onMainMenu);
            StartCoroutine(Animate(result.Winner != MatchWinner.Draw &&
                (result.Mode == BattleMode.LocalPvP || result.Won),CampaignChallenge.None));
        }

        internal void PresentSkirmish(BattleMatchResult result)
        {
            bool local = result.Mode == BattleMode.LocalPvP;
            bool draw = result.Winner == MatchWinner.Draw;
            title.text = draw ? "DRAW" : local
                ? result.Winner == MatchWinner.Blue ? "PLAYER 1 WINS" : "PLAYER 2 WINS"
                : result.Won ? "VICTORY" : "DEFEAT";
            title.color = draw ? normalInk : local
                ? result.Winner == MatchWinner.Blue ? new Color32(119,203,255,255) : defeatInk
                : result.Won ? victoryInk : defeatInk;
            starGroup.SetActive(false);
            challengePanel.SetActive(true);
            title.rectTransform.anchoredPosition = new Vector2(0,198);
            ((RectTransform)challengePanel.transform).anchoredPosition = new Vector2(0,58);
            ((RectTransform)buttonReveal.transform).anchoredPosition = new Vector2(0,-132);
            replay.GetComponentInChildren<TMP_Text>().text = "Rematch";
            returnToCampaign.GetComponentInChildren<TMP_Text>().text = "Return to Skirmish";
            var metrics = result.SkirmishMetrics;
            bool humanRed = result.LocalTeam == TerritoryOwner.Red;
            SetStatistic(0,"Match time",FormatTime(metrics?.ActiveSeconds));
            SetStatistic(1,"Player 1 HQ",metrics is { } value ? FormatHitPoints(
                !local && humanRed ? value.RedHealth : value.BlueHealth,!local && humanRed ? value.RedMaximum : value.BlueMaximum) : "—");
            SetStatistic(2,local ? "Player 2 HQ" : "AI HQ",metrics is { } opponent ? FormatHitPoints(
                !local && humanRed ? opponent.BlueHealth : opponent.RedHealth,!local && humanRed ? opponent.BlueMaximum : opponent.RedMaximum) : "—");
        }

        private void SetStatistic(int index,string name,string value)
        {
            challengeNames[index].text = name;
            challengeNames[index].color = normalInk;
            challengeValues[index].text = value;
            challengeValues[index].color = normalInk;
        }

        private static string FormatHitPoints(float current,float maximum) => FormattableString.Invariant($"{current:0.##} / {maximum:0.##} HP");

        private void BindButtons(Func<bool> onReplay, Action onBack, Action onMainMenu)
        {
            options = new[] { replay, returnToCampaign, mainMenu };
            for (int i = 0; i < options.Length; i++)
            {
                var button = options[i];
                button.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? options[i - 1] : null,
                    selectOnDown = i < options.Length - 1 ? options[i + 1] : null
                };
            }
            replay.onClick.AddListener(() => CommitAction(onReplay));
            returnToCampaign.onClick.AddListener(() => CommitAction(() => { onBack(); return true; }));
            mainMenu.onClick.AddListener(() => CommitAction(() => { onMainMenu(); return true; }));
        }

        private IEnumerator Animate(bool won, CampaignChallenge earned)
        {
            Color dim = backgroundDimmer.color;
            backgroundDimmer.color = new Color(dim.r, dim.g, dim.b, 0f);
            title.alpha = 0f;
            starReveal.alpha = challengeReveal.alpha = buttonReveal.alpha = 0f;
            buttonReveal.interactable = false;
            foreach (var star in stars) star.sprite = unearnedStar;

            if (postMatchPresentationDelay > 0f) yield return new WaitForSecondsRealtime(postMatchPresentationDelay);
            yield return Ease(backgroundFadeDuration, t => backgroundDimmer.color = new Color(dim.r, dim.g, dim.b, dim.a * t));
            yield return Ease(resultTitleDuration, t =>
            {
                title.alpha = t;
                if (won) title.rectTransform.localScale = Vector3.one * Mathf.Lerp(.90f, 1f, t);
            });
            if (skirmish == null)
            {
                yield return Ease(emptyStarsRevealDuration, t => starReveal.alpha = t);
                for (int i = 0; i < stars.Length; i++)
                {
                    if ((earned & ChallengeOrder[i]) == 0) continue;
                    var star = stars[i];
                    Vector3 baseScale = star.rectTransform.localScale;
                    star.sprite = earnedStar;
                    yield return Ease(starAwardDuration, t =>
                        star.rectTransform.localScale = baseScale * Mathf.Lerp(1f, starPeakScale, Mathf.Sin(Mathf.PI * t)));
                }
            }
            yield return Ease(challengePanelFadeDuration, t => challengeReveal.alpha = t);
            yield return Ease(buttonGroupFadeDuration, t => buttonReveal.alpha = t);
            buttonReveal.interactable = true;
            UpdateRematchAvailability();
            (replay.IsInteractable() ? replay : returnToCampaign).Select();
            readyFrame = Time.frameCount;
            inputReady = true;
        }

        private static IEnumerator Ease(float duration, Action<float> apply)
        {
            if (duration > 0f)
            {
                for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
                {
                    apply(Mathf.SmoothStep(0f, 1f, elapsed / duration));
                    yield return null;
                }
            }
            apply(1f);
        }

        internal void ReadKeyboard(Keyboard keyboard)
        {
            var events = EventSystem.current;
            if (!events) return;
            events.sendNavigationEvents = false;
            if (!inputReady || !replay.IsInteractable() || Time.frameCount == readyFrame || keyboard == null || submitting) return;

            if (!keysReleased)
            {
                keysReleased = !(keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.wKey.isPressed ||
                    keyboard.sKey.isPressed || keyboard.upArrowKey.isPressed || keyboard.downArrowKey.isPressed);
                return;
            }

            bool up = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
            bool down = keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
            bool confirm = keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame;
            if (up == down && !confirm) return;

            var selected = events.currentSelectedGameObject;
            if (!Array.Exists(options, option => option.gameObject == selected))
            {
                replay.Select();
                selected = replay.gameObject;
            }
            if (up != down)
            {
                ExecuteEvents.Execute(selected, new AxisEventData(events)
                {
                    moveDir = up ? MoveDirection.Up : MoveDirection.Down
                }, ExecuteEvents.moveHandler);
            }
            if (!confirm) return;
            submitting = true;
            ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        internal void ReadSkirmishInput()
        {
            var events = EventSystem.current;
            if (!events) return;
            events.sendNavigationEvents = false;
            UpdateRematchAvailability();
            if (!inputReady || Time.frameCount == readyFrame || submitting) return;
            bool local = skirmish.Mode == BattleMode.LocalPvP;
            var blue = ReadSeat(local ? skirmish.AssignedLocalDevice(0) : Keyboard.current,false,!local);
            var red = ReadSeat(local ? skirmish.AssignedLocalDevice(1) : null,skirmish.UsesSharedKeyboard,false);
            if (local && skirmish.AssignedLocalDevice(0) == null && skirmish.AssignedLocalDevice(1) == null)
                blue = ReadSeat(Keyboard.current,false,true);
            if (!keysReleased)
            {
                keysReleased = !blue.held && !red.held;
                return;
            }
            var input = blue.step != 0 || blue.confirm ? blue : red;
            int index = Array.FindIndex(options, button => button.gameObject == events.currentSelectedGameObject && button.IsInteractable());
            if (index < 0)
            {
                index = replay.IsInteractable() ? 0 : 1;
                options[index].Select();
            }
            if (input.step != 0)
            {
                for (int next = index + input.step; next >= 0 && next < options.Length; next += input.step)
                {
                    if (!options[next].IsInteractable()) continue;
                    options[next].Select();
                    break;
                }
                return;
            }
            if (!input.confirm) return;
            submitting = true;
            ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        private static (int step,bool confirm,bool held) ReadSeat(InputDevice device,bool arrows,bool both)
        {
            if (device is Gamepad pad)
                return ((LocalPvpDevices.Down(pad) ? 1 : 0) - (LocalPvpDevices.Up(pad) ? 1 : 0),
                    pad.buttonSouth.wasPressedThisFrame, pad.buttonSouth.isPressed || LocalPvpDevices.Movement(pad) != Vector2.zero);
            if (device is not Keyboard keys) return default;
            bool letters = !arrows || both;
            arrows |= both;
            bool up = letters && keys.wKey.wasPressedThisFrame || arrows && keys.upArrowKey.wasPressedThisFrame;
            bool down = letters && keys.sKey.wasPressedThisFrame || arrows && keys.downArrowKey.wasPressedThisFrame;
            return ((down ? 1 : 0) - (up ? 1 : 0),
                letters && keys.spaceKey.wasPressedThisFrame || arrows && keys.enterKey.wasPressedThisFrame,
                letters && (keys.spaceKey.isPressed || keys.wKey.isPressed || keys.sKey.isPressed) ||
                arrows && (keys.enterKey.isPressed || keys.upArrowKey.isPressed || keys.downArrowKey.isPressed));
        }

        private void UpdateRematchAvailability()
        {
            if (skirmish?.Mode != BattleMode.LocalPvP) return;
            replay.interactable = skirmish.LocalRosterComplete;
            if (!replay.interactable && inputReady && EventSystem.current?.currentSelectedGameObject == replay.gameObject)
            {
                submitting = false;
                returnToCampaign.Select();
            }
        }

        private void CommitAction(Func<bool> action)
        {
            if (!inputReady || skirmish != null && !keysReleased) return;
            inputReady = false;
            buttonReveal.interactable = false;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (action()) return;
            inputReady = true;
            submitting = keysReleased = false;
            buttonReveal.interactable = true;
            UpdateRematchAvailability();
        }

        public void Present(bool won, CampaignChallenge earned, double? activeSeconds, float? headquartersHealth,
            bool showChallenges = true)
        {
            title.text = won ? "VICTORY" : "DEFEAT";
            title.color = won ? victoryInk : defeatInk;
            starGroup.SetActive(showChallenges);
            challengePanel.SetActive(showChallenges);
            if (!showChallenges) return;
            if (!won) earned = CampaignChallenge.None;

            bool victory = (earned & CampaignChallenge.Victory) != 0;
            bool speed = (earned & CampaignChallenge.Speed) != 0;
            bool survival = (earned & CampaignChallenge.Survival) != 0;
            SetRow(0, victory, won ? "Completed" : "Failed");
            SetRow(1, speed, activeSeconds.HasValue ? WithStatus(FormatTime(activeSeconds), speed) : "Not started");
            SetRow(2, survival, WithStatus(FormatHealth(headquartersHealth), survival));
        }

        public void SetMenuOptions(bool showReplay, bool showCampaign, bool showMainMenu)
        {
            replay.gameObject.SetActive(showReplay);
            returnToCampaign.gameObject.SetActive(showCampaign);
            mainMenu.gameObject.SetActive(showMainMenu);
        }

        private void SetRow(int index, bool earned, string value)
        {
            stars[index].sprite = earned ? earnedStar : unearnedStar;
            challengeNames[index].color = earned ? normalInk : unearnedInk;
            challengeValues[index].color = earned ? victoryInk : unearnedInk;
            challengeValues[index].text = value;
        }

        private static string WithStatus(string value, bool earned) => $"{value}  |  {(earned ? "Earned" : "Missed")}";

        private static string FormatTime(double? seconds)
        {
            if (seconds is not { } time || !double.IsFinite(time) || time < 0) return "—";
            return FormattableString.Invariant($"{Math.Floor(time / 60):00}:{Math.Floor(time % 60):00}");
        }

        private static string FormatHealth(float? ratio)
        {
            if (ratio is not { } health || !float.IsFinite(health)) return "—";
            return FormattableString.Invariant($"{Mathf.RoundToInt(Mathf.Clamp01(health) * 100)}% HP");
        }
    }
}
