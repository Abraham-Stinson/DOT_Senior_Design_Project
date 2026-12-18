using System;
using PirateGame.Audio;
using PirateGame.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace PirateGame.UI
{
    internal sealed class CampaignPauseMenu : IDisposable
    {
        private enum State { Playing, Paused, Confirming, Settings, Resuming, Transition }
        private const string ProgressWarning = "Your current battle progress will be lost.";

        private readonly BattleFieldHud hud;
        private readonly GameObject overlay, menu, dialog;
        private readonly Button[] options, answers;
        private readonly TMP_Text dialogTitle, dialogDescription;
        private State state;
        private int selected, switchFrame;
        private bool submitArmed;
        private Action pendingAction, pendingCancel;

        public bool IsSettings => state == State.Settings;
        public bool IsBound => hud;

        public CampaignPauseMenu(BattleFieldHud hud, GameObject pausePrefab, GameObject dialogPrefab,
            Action settings, Action restart, Action returnToCampaign, Action mainMenu)
        {
            this.hud = hud;
            overlay = Object.Instantiate(pausePrefab, hud.pausePanel.transform.parent, false);
            overlay.name = pausePrefab.name;
            overlay.transform.SetAsLastSibling();
            menu = overlay.transform.Find("MenuContent").gameObject;
            dialog = Object.Instantiate(dialogPrefab, overlay.transform, false);
            dialog.name = dialogPrefab.name;
            dialogTitle = dialog.transform.Find("Title").GetComponent<TMP_Text>();
            dialogDescription = dialog.transform.Find("Description").GetComponent<TMP_Text>();
            options = menu.transform.Find("ButtonGroup").GetComponentsInChildren<Button>();
            answers = dialog.transform.Find("ButtonGroup").GetComponentsInChildren<Button>();
            options[0].onClick.AddListener(RequestResume);
            options[1].onClick.AddListener(() => Confirm("RESTART LEVEL?", ProgressWarning, restart, ShowPause));
            options[2].onClick.AddListener(() => { Show(State.Settings); settings(); });
            options[3].onClick.AddListener(() => Confirm("RETURN TO CAMPAIGN?", ProgressWarning, returnToCampaign, ShowPause));
            options[4].onClick.AddListener(() => Confirm("RETURN TO MAIN MENU?", ProgressWarning, mainMenu, ShowPause));
            answers[0].onClick.AddListener(Accept);
            answers[1].onClick.AddListener(CancelConfirmation);
            overlay.SetActive(false);
            hud.CampaignPauseRequested += Escape;
        }

        private void Escape()
        {
            if (switchFrame == Time.frameCount) return;
            switch (state)
            {
                case State.Playing:
                    selected = 0;
                    hud.SetCampaignPaused(true);
                    GameAudio.PlayUiSlide();
                    ShowPause();
                    break;
                case State.Paused: GameAudio.PlayUiSlide(); RequestResume(); break;
                case State.Confirming: GameAudio.PlayUiSlide(); CancelConfirmation(); break;
            }
        }

        public void Tick(Keyboard keys)
        {
            bool released = keys == null || !keys.spaceKey.isPressed && !keys.enterKey.isPressed;
            if (state == State.Resuming && released && MovementKeysReleased(keys))
            {
                Show(State.Playing);
                hud.SetCampaignPaused(false);
                return;
            }
            if (switchFrame == Time.frameCount || keys == null || state is not (State.Paused or State.Confirming)) return;

            bool confirming = state == State.Confirming;
            var buttons = confirming ? answers : options;
            var events = EventSystem.current;
            if (!events) return;
            int index = Array.FindIndex(buttons, button => button.gameObject == events.currentSelectedGameObject);
            int step = confirming
                ? Axis(keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame,
                       keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame)
                : Axis(keys.sKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame,
                       keys.wKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame);
            if (index < 0) buttons[confirming ? 1 : selected].Select();
            else if (step != 0)
            {
                for (int next = index + step; next >= 0 && next < buttons.Length; next += step)
                {
                    if (!buttons[next].IsInteractable()) continue;
                    if (!confirming) selected = next;
                    buttons[next].Select();
                    break;
                }
            }

            if (released) submitArmed = true;
            if (submitArmed && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame))
            {
                submitArmed = false;
                ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            }
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private static bool MovementKeysReleased(Keyboard keys) => keys == null ||
            !(keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed ||
              keys.upArrowKey.isPressed || keys.leftArrowKey.isPressed || keys.downArrowKey.isPressed || keys.rightArrowKey.isPressed);

        private void RequestResume() => Show(State.Resuming);

        public void ShowPause()
        {
            Show(State.Paused);
            options[selected].Select();
        }

        private void Confirm(string title, string description, Action action, Action cancel)
        {
            dialogTitle.text = title;
            dialogDescription.text = description;
            pendingAction = action;
            pendingCancel = cancel;
            Show(State.Confirming);
            answers[1].Select();
        }

        private void Accept()
        {
            if (state != State.Confirming) return;
            var action = pendingAction;
            pendingAction = pendingCancel = null;
            Show(State.Transition);
            action();
        }

        private void CancelConfirmation()
        {
            if (state != State.Confirming) return;
            var cancel = pendingCancel;
            pendingAction = pendingCancel = null;
            cancel();
        }

        private void Show(State next)
        {
            state = next;
            switchFrame = Time.frameCount;
            submitArmed = false;
            var events = EventSystem.current;
            if (events)
            {
                events.SetSelectedGameObject(null);
                events.sendNavigationEvents = false;
            }
            menu.SetActive(next is State.Paused or State.Resuming);
            dialog.SetActive(next == State.Confirming);
            overlay.SetActive(next is State.Paused or State.Confirming or State.Resuming or State.Transition);
        }

        public void Dispose()
        {
            if (hud) hud.CampaignPauseRequested -= Escape;
            if (overlay) Object.Destroy(overlay);
        }
    }
}
