using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class CampaignIntroduction : MonoBehaviour
    {
        public enum Phase { Opening, Entering, Holding, VersusExit, Dialogue, Closing, Complete, FinaleHold, FinaleFade, Finale }

        [SerializeField] private CinematicLetterbox letterbox;
        [SerializeField] private Image backgroundDimmer;
        [SerializeField] private RectTransform versusScreen, playerGroup, enemyGroup;
        [SerializeField] private TMP_Text versusText, dialogueSpeaker, dialogueLine;
        [SerializeField] private TMP_Text playerName, enemyName;
        [SerializeField] private CanvasGroup versusGroup, dialogueContainer, commandHints;
        [SerializeField, Range(0f, 1f)] private float backgroundDimAlpha = .60f;
        [SerializeField, Min(.01f)] private float versusEntranceDuration = .45f;
        [SerializeField, Min(.01f)] private float versusTextFadeDuration = .20f;
        [SerializeField, Min(0f)] private float versusHoldDuration = 2f;
        [Header("Story dialogue")]
        [SerializeField, Min(.01f)] private float versusExitDuration = .25f;
        [SerializeField, Min(.01f)] private float dialogueFadeDuration = .20f;
        [SerializeField, Min(1f)] private float typewriterCharactersPerSecond = 40f;
        [SerializeField] private Color dialogueTextColor = new Color32(255, 244, 222, 255);
        [SerializeField] private Color speakerNameColor = new Color32(244, 202, 112, 255);

        private Canvas canvas;
        private Vector2 playerTarget, enemyTarget;
        private float elapsed;
        private float lineElapsed;
        private int characterCount;
        private bool versusOnly;
        private CanvasGroup finale;
        public Phase CurrentPhase { get; private set; }
        public bool LineIsComplete => dialogueLine.maxVisibleCharacters >= characterCount;
        public bool Ready => letterbox && letterbox.Ready && backgroundDimmer && versusScreen && playerGroup &&
            enemyGroup && versusText && versusGroup && dialogueSpeaker && dialogueLine && dialogueContainer && commandHints;

        public void Begin()
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            playerTarget = playerGroup.anchoredPosition;
            enemyTarget = enemyGroup.anchoredPosition;
            versusScreen.gameObject.SetActive(true);
            versusGroup.alpha = 1f;
            dialogueContainer.gameObject.SetActive(false);
            commandHints.gameObject.SetActive(false);
            elapsed = 0f;
            CurrentPhase = Phase.Opening;
            PositionFleets(0f);
            versusText.alpha = 0f;
            SetCurtain(0f);
        }

        public bool VersusReady => Ready && playerName && enemyName;

        public void BeginVersus(string blueName, string redName)
        {
            versusOnly = true;
            playerName.text = blueName;
            enemyName.text = redName;
            Begin();
        }

        public void BeginVictoryDialogue(CampaignDialogueLine firstLine)
        {
            versusScreen.gameObject.SetActive(false);
            SetCurtain(1f);
            Enter(Phase.Dialogue);
            ShowDialogue(firstLine);
        }

        public void Tick(float deltaTime)
        {
            elapsed += deltaTime;
            switch (CurrentPhase)
            {
                case Phase.Opening:
                    PositionFleets(0f);
                    SetCurtain(Mathf.SmoothStep(0f, 1f, elapsed / letterbox.OpenDuration));
                    if (elapsed >= letterbox.OpenDuration) Enter(Phase.Entering);
                    break;
                case Phase.Entering:
                    PositionFleets(Mathf.SmoothStep(0f, 1f, elapsed / versusEntranceDuration));
                    float fadeStart = Mathf.Max(0f, versusEntranceDuration - versusTextFadeDuration);
                    versusText.alpha = Mathf.SmoothStep(0f, 1f, (elapsed - fadeStart) / versusTextFadeDuration);
                    if (elapsed >= Mathf.Max(versusEntranceDuration, versusTextFadeDuration)) Enter(Phase.Holding);
                    break;
                case Phase.Holding:
                    if (elapsed >= versusHoldDuration) Enter(Phase.VersusExit);
                    break;
                case Phase.VersusExit:
                    versusGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, elapsed / versusExitDuration);
                    if (elapsed >= versusExitDuration)
                    {
                        versusScreen.gameObject.SetActive(false);
                        Enter(versusOnly ? Phase.Closing : Phase.Dialogue);
                    }
                    break;
                case Phase.Dialogue:
                    dialogueContainer.alpha = commandHints.alpha = Mathf.SmoothStep(0f, 1f, elapsed / dialogueFadeDuration);
                    if (!LineIsComplete)
                    {
                        lineElapsed += deltaTime;
                        dialogueLine.maxVisibleCharacters = Mathf.Min(characterCount,
                            Mathf.FloorToInt(lineElapsed * typewriterCharactersPerSecond));
                    }
                    break;
                case Phase.Closing:
                    SetCurtain(1f - Mathf.SmoothStep(0f, 1f, elapsed / letterbox.CloseDuration));
                    if (elapsed >= letterbox.CloseDuration) Enter(Phase.Complete);
                    break;
                case Phase.FinaleHold:
                    if (elapsed >= 1.25f) Enter(Phase.FinaleFade);
                    break;
                case Phase.FinaleFade:
                    finale.alpha = Mathf.SmoothStep(0f, 1f, elapsed / .3f);
                    if (elapsed >= .3f) Enter(Phase.Finale);
                    break;
            }
        }

        public void ShowDialogue(CampaignDialogueLine line)
        {
            dialogueSpeaker.text = line.speakerDisplayName;
            dialogueSpeaker.color = speakerNameColor;
            dialogueLine.color = dialogueTextColor;
            dialogueLine.text = line.text;
            dialogueContainer.alpha = commandHints.alpha = Mathf.SmoothStep(0f, 1f, elapsed / dialogueFadeDuration);
            dialogueContainer.gameObject.SetActive(true);
            commandHints.gameObject.SetActive(true);
            dialogueLine.maxVisibleCharacters = int.MaxValue;
            dialogueLine.ForceMeshUpdate();
            characterCount = dialogueLine.textInfo.characterCount;
            lineElapsed = 0f;
            dialogueLine.maxVisibleCharacters = 0;
        }

        public void RevealLine() => dialogueLine.maxVisibleCharacters = characterCount;

        public void BeginCliffhanger(bool holdLastLine)
        {
            RevealLine();
            commandHints.gameObject.SetActive(false);
            var backdrop = new GameObject("Campaign Cliffhanger", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            Stretch((RectTransform)backdrop.transform, transform);
            backdrop.GetComponent<Image>().color = Color.black;
            finale = backdrop.GetComponent<CanvasGroup>();
            finale.alpha = 0f;
            var label = new GameObject("To Be Continued", typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            Stretch(label.rectTransform, backdrop.transform);
            label.font = versusText.font;
            label.text = "TO BE CONTINUED";
            label.alignment = TextAlignmentOptions.Center;
            label.fontSize = 82f;
            label.color = dialogueTextColor;
            label.raycastTarget = false;
            Enter(holdLastLine ? Phase.FinaleHold : Phase.FinaleFade);
        }

        private static void Stretch(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public void Close()
        {
            if (CurrentPhase != Phase.Dialogue) return;
            RevealLine();
            dialogueContainer.gameObject.SetActive(false);
            commandHints.gameObject.SetActive(false);
            Enter(Phase.Closing);
        }

        private void Enter(Phase phase)
        {
            elapsed = 0f;
            CurrentPhase = phase;
        }

        private void PositionFleets(float fraction)
        {
            float scale = Mathf.Max(.01f, versusScreen.localScale.x * canvas.scaleFactor);
            float edge = Mathf.Max(versusScreen.rect.width, canvas.pixelRect.width / scale) * .5f;
            playerGroup.anchoredPosition = Vector2.Lerp(
                new Vector2(-edge - playerGroup.rect.width * .5f, playerTarget.y), playerTarget, fraction);
            enemyGroup.anchoredPosition = Vector2.Lerp(
                new Vector2(edge + enemyGroup.rect.width * .5f, enemyTarget.y), enemyTarget, fraction);
        }

        private void SetCurtain(float openness)
        {
            letterbox.Show(openness);
            var color = backgroundDimmer.color;
            color.a = backgroundDimAlpha * openness;
            backgroundDimmer.color = color;
        }
    }
}
