using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class MenuKitButton : Button
    {
        [SerializeField] private MenuKitStyle style;
        [SerializeField] private RectTransform visual;
        [SerializeField] private Image surface;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image icon;
        [SerializeField] private bool emphasized;
        private Coroutine submit;
        internal MenuKitStyle Style => style;

        internal void SetEmphasized(bool value)
        {
            emphasized = value;
            DoStateTransition(currentSelectionState,true);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (!style || !visual || !surface || !label) return;
            bool enabled = state != SelectionState.Disabled;
            bool selected = enabled && (submit != null || state is SelectionState.Selected or SelectionState.Pressed);
            bool pressed = selected && (submit != null || state == SelectionState.Pressed);
            visual.localScale = Vector3.one * (selected && !icon && !emphasized ? style.selectedScale : 1f);
            label.color = selected || emphasized && enabled || !enabled && !icon ? style.darkText : enabled ? style.lightText : style.disabledTint;
            if (icon)
            {
                icon.color = label.color;
                surface.sprite = style.secondaryFocus;
                surface.color = pressed ? new Color(.84f, .81f, .73f) : Color.white;
                surface.enabled = selected;
            }
            else surface.sprite = !enabled ? style.disabled : pressed ? style.pressed : selected || emphasized ? style.selected : style.normal;
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            if (!style || !IsActive() || !IsInteractable() || submit != null) return;
            submit = StartCoroutine(SubmitAfterPress());
            DoStateTransition(SelectionState.Pressed, true);
        }

        private IEnumerator SubmitAfterPress()
        {
            yield return new WaitForSecondsRealtime(style.pressSeconds);
            submit = null;
            DoStateTransition(currentSelectionState, true);
            if (IsInteractable() && EventSystem.current?.currentSelectedGameObject == gameObject)
                onClick.Invoke();
        }

        public void CancelPendingSubmit()
        {
            if (submit == null) return;
            StopCoroutine(submit);
            submit = null;
            DoStateTransition(currentSelectionState, true);
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            CancelPendingSubmit();
            base.OnDeselect(eventData);
        }

        protected override void OnDisable()
        {
            CancelPendingSubmit();
            base.OnDisable();
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (navigation.mode != Navigation.Mode.Explicit) { base.OnMove(eventData); return; }

            Selectable candidate = this;
            for (int i = 0; i < allSelectableCount; i++)
            {
                var edges = candidate.navigation;
                candidate = eventData.moveDir switch
                {
                    MoveDirection.Up => edges.selectOnUp,
                    MoveDirection.Down => edges.selectOnDown,
                    MoveDirection.Left => edges.selectOnLeft,
                    MoveDirection.Right => edges.selectOnRight,
                    _ => null
                };
                if (!candidate || candidate == this) return;
                if (!candidate.IsActive() || !candidate.IsInteractable()) continue;
                eventData.selectedObject = candidate.gameObject;
                return;
            }
        }
    }
}
