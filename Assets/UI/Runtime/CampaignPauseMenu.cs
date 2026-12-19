using System;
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
        private readonly BattleLaunchContext context;
        private readonly TMP_Text connectionNotice;
        private State state;
        private int selected, switchFrame;
        private int ownerSeat;
        private bool submitArmed;
        private bool confirmNeedsDevices;
        private Action pendingAction, pendingCancel;

        public bool IsSettings => state == State.Settings;
        public bool IsBound => hud;

        public CampaignPauseMenu(BattleFieldHud hud, GameObject pausePrefab, GameObject dialogPrefab,
            Action settings, Action restart, Action returnToMode, Action mainMenu, BattleLaunchContext context = null)
        {
            this.hud = hud;
            this.context = context;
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
            options[1].onClick.AddListener(() =>
            {
                Confirm(context == null ? "RESTART LEVEL?" : "RESTART MATCH?", ProgressWarning, restart, ShowPause);
                confirmNeedsDevices = true;
            });
            options[2].onClick.AddListener(() => { Show(State.Settings); settings(); });
            options[3].onClick.AddListener(() => Confirm(context == null ? "RETURN TO CAMPAIGN?" : "RETURN TO SKIRMISH?",
                ProgressWarning, returnToMode, ShowPause));
            options[4].onClick.AddListener(() => Confirm("RETURN TO MAIN MENU?", ProgressWarning, mainMenu, ShowPause));
            answers[0].onClick.AddListener(Accept);
            answers[1].onClick.AddListener(CancelConfirmation);
            overlay.SetActive(false);
            if (context == null) hud.OfflinePauseRequested += Escape;
            else
            {
                hud.SkirmishPausePoll += OpenSkirmishPause;
                var label = options[3].GetComponentInChildren<TMP_Text>();
                label.text = "Return to Skirmish";
                connectionNotice = new GameObject("Controller reconnect notice",typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                var rect = connectionNotice.rectTransform;
                rect.SetParent(menu.transform,false);
                rect.anchorMin = rect.anchorMax = new Vector2(.5f,.08f);
                rect.sizeDelta = new Vector2(900,45);
                rect.anchoredPosition = Vector2.zero;
                connectionNotice.font = label.font;
                connectionNotice.fontSize = 24;
                connectionNotice.alignment = TextAlignmentOptions.Center;
                connectionNotice.color = new Color32(255,244,222,255);
                connectionNotice.raycastTarget = false;
                connectionNotice.text = "Reconnect the assigned controller to resume or restart.";
                connectionNotice.gameObject.SetActive(false);
            }
        }

        private void Escape()
        {
            if (switchFrame == Time.frameCount) return;
            switch (state)
            {
                case State.Playing:
                    selected = 0;
                    hud.SetOfflinePaused(true);
                    ShowPause();
                    break;
                case State.Paused: RequestResume(); break;
                case State.Confirming: CancelConfirmation(); break;
            }
        }

        public void Tick(Keyboard keys)
        {
            bool released = keys == null || !keys.spaceKey.isPressed && !keys.enterKey.isPressed;
            if (state == State.Resuming && released && MovementKeysReleased(keys))
            {
                Show(State.Playing);
                hud.SetOfflinePaused(false);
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

        private bool LocalPvP => context?.Mode == BattleMode.LocalPvP;
        private bool RequiresReconnect => LocalPvP && !context.LocalRosterComplete;
        private InputDevice Device(int seat) => LocalPvP ? context.AssignedLocalDevice(seat) : seat == 0 ? Keyboard.current : null;

        private void OpenSkirmishPause()
        {
            if (state != State.Playing) return;
            int pressed = PausePressed(0) ? 0 : PausePressed(1) ? 1 : -1;
            if (pressed < 0 && !RequiresReconnect) return;
            ownerSeat = pressed >= 0 ? pressed : Device(0) != null ? 0 : 1;
            UpdateDeviceOptions();
            Escape();
        }

        public void TickSkirmish(Action closeSettings)
        {
            if (state == State.Playing) return;
            UpdateDeviceOptions();
            if (state == State.Resuming)
            {
                if (RequiresReconnect) ShowPause();
                else if (Neutral(0) && Neutral(1))
                {
                    Show(State.Playing);
                    hud.SetOfflinePaused(false);
                }
                return;
            }
            if (switchFrame == Time.frameCount || state == State.Transition) return;
            int seat = ownerSeat;
            bool emergency = false;
            if (LocalPvP && Device(seat) == null)
            {
                if (Device(1 - seat) != null) seat = 1 - seat;
                else emergency = true;
            }
            var input = ReadInput(seat,emergency);
            if (input.Back)
            {
                if (state == State.Settings) closeSettings();
                else Escape();
                return;
            }
            if (state == State.Settings)
            {
                MoveSettings(input.Horizontal,input.Vertical);
                Submit(input.Released,input.Confirm);
                return;
            }
            bool confirming = state == State.Confirming;
            Navigate(confirming ? answers : options, confirming ? input.Horizontal : input.Vertical,confirming);
            Submit(input.Released,input.Confirm);
        }

        private bool PausePressed(int seat)
        {
            var device = Device(seat);
            return device is Gamepad pad ? pad.startButton.wasPressedThisFrame :
                device is Keyboard keys && (seat == 0 ? keys.escapeKey.wasPressedThisFrame : keys.endKey.wasPressedThisFrame);
        }

        private bool Neutral(int seat)
        {
            var device = Device(seat);
            if (device is Gamepad pad)
                return LocalPvpDevices.Movement(pad) == Vector2.zero && !pad.startButton.isPressed &&
                    !pad.buttonSouth.isPressed && !pad.buttonEast.isPressed && !pad.buttonNorth.isPressed;
            return device is not Keyboard keys || MovementKeysReleased(keys) && !keys.spaceKey.isPressed &&
                !keys.enterKey.isPressed && !keys.xKey.isPressed && !keys.backspaceKey.isPressed &&
                !keys.leftShiftKey.isPressed && !keys.rightShiftKey.isPressed &&
                !keys.escapeKey.isPressed && !keys.endKey.isPressed;
        }

        private readonly struct MenuInput
        {
            public readonly int Horizontal, Vertical;
            public readonly bool Confirm, Released, Back;
            public MenuInput(int horizontal,int vertical,bool confirm,bool released,bool back) =>
                (Horizontal,Vertical,Confirm,Released,Back) = (horizontal,vertical,confirm,released,back);
        }

        private MenuInput ReadInput(int seat,bool emergency)
        {
            var device = emergency ? Keyboard.current : Device(seat);
            if (device is Gamepad pad)
                return new MenuInput(Axis(LocalPvpDevices.Right(pad),LocalPvpDevices.Left(pad)),
                    Axis(LocalPvpDevices.Down(pad),LocalPvpDevices.Up(pad)),pad.buttonSouth.wasPressedThisFrame,
                    !pad.buttonSouth.isPressed,pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
            if (device is not Keyboard keys) return default;
            bool both = emergency || !LocalPvP || !context.UsesSharedKeyboard;
            bool p2 = !emergency && seat == 1;
            bool letters = both || !p2;
            bool arrows = both || p2;
            return new MenuInput(
                Axis(letters && keys.dKey.wasPressedThisFrame || arrows && keys.rightArrowKey.wasPressedThisFrame,
                    letters && keys.aKey.wasPressedThisFrame || arrows && keys.leftArrowKey.wasPressedThisFrame),
                Axis(letters && keys.sKey.wasPressedThisFrame || arrows && keys.downArrowKey.wasPressedThisFrame,
                    letters && keys.wKey.wasPressedThisFrame || arrows && keys.upArrowKey.wasPressedThisFrame),
                letters && keys.spaceKey.wasPressedThisFrame || arrows && keys.enterKey.wasPressedThisFrame,
                (!letters || !keys.spaceKey.isPressed) && (!arrows || !keys.enterKey.isPressed),
                p2 ? keys.endKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame :
                    keys.escapeKey.wasPressedThisFrame || keys.xKey.wasPressedThisFrame);
        }

        private void UpdateDeviceOptions()
        {
            bool available = !RequiresReconnect;
            options[0].interactable = options[1].interactable = available;
            if (state == State.Confirming) answers[0].interactable = available || !confirmNeedsDevices;
            connectionNotice.gameObject.SetActive(!available);
        }

        private void Navigate(Button[] buttons,int step,bool confirming)
        {
            var events = EventSystem.current;
            if (!events) return;
            int index = Array.FindIndex(buttons,button => button.gameObject == events.currentSelectedGameObject && button.IsInteractable());
            if (index < 0)
            {
                int fallback = confirming ? 1 : selected;
                var target = buttons[fallback].IsInteractable() ? buttons[fallback] : Array.Find(buttons,button => button.IsInteractable());
                if (target) target.Select();
                return;
            }
            if (step == 0) return;
            for (int next = index + step; next >= 0 && next < buttons.Length; next += step)
            {
                if (!buttons[next].IsInteractable()) continue;
                if (!confirming) selected = next;
                buttons[next].Select();
                return;
            }
        }

        private static void MoveSettings(int x,int y)
        {
            var events = EventSystem.current;
            if (!events || !events.currentSelectedGameObject || x == 0 && y == 0) return;
            var direction = y < 0 ? MoveDirection.Up : y > 0 ? MoveDirection.Down : x < 0 ? MoveDirection.Left : MoveDirection.Right;
            var move = new AxisEventData(events) { moveDir = direction, moveVector = new Vector2(x,-y) };
            ExecuteEvents.Execute(events.currentSelectedGameObject,move,ExecuteEvents.moveHandler);
        }

        private void Submit(bool released,bool confirm)
        {
            if (released) submitArmed = true;
            var events = EventSystem.current;
            if (!confirm || !submitArmed || !events || !events.currentSelectedGameObject) return;
            submitArmed = false;
            ExecuteEvents.Execute(events.currentSelectedGameObject,new BaseEventData(events),ExecuteEvents.submitHandler);
        }

        private static int Axis(bool positive, bool negative) => (positive ? 1 : 0) - (negative ? 1 : 0);

        private static bool MovementKeysReleased(Keyboard keys) => keys == null ||
            !(keys.wKey.isPressed || keys.aKey.isPressed || keys.sKey.isPressed || keys.dKey.isPressed ||
              keys.upArrowKey.isPressed || keys.leftArrowKey.isPressed || keys.downArrowKey.isPressed || keys.rightArrowKey.isPressed);

        private void RequestResume()
        {
            if (!RequiresReconnect) Show(State.Resuming);
        }

        public void ShowPause()
        {
            Show(State.Paused);
            (options[selected].IsInteractable() ? options[selected] : Array.Find(options,button => button.IsInteractable()))?.Select();
        }

        private void Confirm(string title, string description, Action action, Action cancel)
        {
            dialogTitle.text = title;
            dialogDescription.text = description;
            pendingAction = action;
            pendingCancel = cancel;
            confirmNeedsDevices = false;
            answers[0].interactable = true;
            Show(State.Confirming);
            answers[1].Select();
        }

        private void Accept()
        {
            if (state != State.Confirming || (confirmNeedsDevices && RequiresReconnect)) return;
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
            if (hud)
            {
                hud.OfflinePauseRequested -= Escape;
                hud.SkirmishPausePoll -= OpenSkirmishPause;
            }
            if (overlay) Object.Destroy(overlay);
        }
    }
}
