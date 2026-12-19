using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public enum BuildingCardContext { Selected, Choices, HqShop }

    [Flags]
    public enum BuildingCardState
    {
        Normal = 0, Focused = 1, Pressed = 2, Equipped = 4, Fixed = 8,
        Locked = 16, Unaffordable = 32, Disabled = 64, EmptySlot = 128
    }

    // The caller supplies interaction decisions. This component only renders them.
    public sealed class BuildingCardView : MonoBehaviour
    {
        public const float PressDuration = .14f;
        [SerializeField] bool compact;
        [SerializeField] RectTransform visual;
        [SerializeField] GameObject face;
        [SerializeField] Image portrait, portraitShade, focus, disabled, lockIcon;
        [SerializeField] GameObject emptySlot, goldIcon;
        [SerializeField] TMP_Text title, price, status;
        [SerializeField] GameObject statusPlate;

        static readonly Color Cream = new Color32(255, 244, 222, 255);
        static readonly Color Gold = new Color32(244, 202, 112, 255);
        static readonly Color PressedGold = new Color32(201, 155, 66, 255);
        static readonly Color Insufficient = new Color32(255, 183, 150, 255);

        Coroutine press;
        Sprite shownArtwork;
        int? shownCost;
        string shownName;
        int shownThreshold;
        BuildingCardContext shownContext;
        BuildingCardState shownState;
        bool rendered, shownChoiceAction;

        public void Show(Sprite artwork, int? cost, BuildingCardContext context,
            BuildingCardState state, string displayName = null, int requiredVictory = 0) =>
            Render(artwork,cost,context,state,displayName,requiredVictory,false);

        public void ShowChoiceAction(string displayName, BuildingCardState state) =>
            Render(null,null,BuildingCardContext.Choices,state,displayName,0,true);

        void Render(Sprite artwork, int? cost, BuildingCardContext context, BuildingCardState state,
            string displayName, int requiredVictory, bool choiceAction)
        {
            bool locked = (state & BuildingCardState.Locked) != 0;
            bool empty = (state & BuildingCardState.EmptySlot) != 0 ||
                (!cost.HasValue && !choiceAction && !(locked && !string.IsNullOrEmpty(displayName)));
            bool disabledCard = (state & BuildingCardState.Disabled) != 0;
            bool unaffordable = context == BuildingCardContext.HqShop &&
                (state & BuildingCardState.Unaffordable) != 0;
            bool focusVisible = (state & BuildingCardState.Focused) != 0;
            bool pressed = !empty && cost.HasValue && !disabledCard && !locked && !unaffordable &&
                (state & BuildingCardState.Pressed) != 0;
            if (!pressed) state &= ~BuildingCardState.Pressed;
            bool newCard = shownArtwork != artwork || shownCost != cost || shownName != displayName ||
                shownThreshold != requiredVictory || shownContext != context || shownChoiceAction != choiceAction;
            if (rendered && !newCard && state == shownState) return;
            if (newCard || !pressed) StopPress();
            if (pressed && (newCard || (shownState & BuildingCardState.Pressed) == 0) &&
                Application.isPlaying && isActiveAndEnabled)
                press = StartCoroutine(Press());

            shownArtwork = artwork;
            shownCost = cost;
            shownName = displayName;
            shownThreshold = requiredVictory;
            shownContext = context;
            shownState = state;
            shownChoiceAction = choiceAction;
            rendered = true;
            portrait.sprite = empty ? null : artwork;
            portrait.enabled = portrait.sprite != null;
            portraitShade.enabled = !empty && (locked || unaffordable);
            face.SetActive(!empty);
            emptySlot.SetActive(empty);
            disabled.enabled = disabledCard && !empty;
            focus.enabled = focusVisible || pressed;
            focus.color = pressed ? PressedGold : Gold;

            SetText(title, !empty && !compact && context != BuildingCardContext.HqShop ? displayName : null);
            bool showPrice = !empty && cost.HasValue && !locked && context != BuildingCardContext.Choices;
            bool fixedPrice = showPrice && !compact && context == BuildingCardContext.Selected &&
                (state & BuildingCardState.Fixed) != 0;
            SetText(price, showPrice ? fixedPrice ? $"{cost} G / FIXED" : $"{cost}" : null);
            price.rectTransform.anchorMin = new Vector2(fixedPrice ? 0 : .40f, 0);
            price.rectTransform.anchorMax = new Vector2(fixedPrice ? 1 : .82f, 1);
            price.color = unaffordable ? Insufficient : Cream;
            goldIcon.SetActive(showPrice && !fixedPrice);

            string badge = null;
            if (!empty && !compact && locked && requiredVictory > 0)
                badge = $"WIN L{requiredVictory}";
            else if (!empty && !compact && context == BuildingCardContext.Choices &&
                     (state & BuildingCardState.Equipped) != 0 && !locked)
                badge = "EQUIPPED";
            SetText(status, badge);
            statusPlate.SetActive(badge != null);
            lockIcon.enabled = !empty && locked;
        }

        static void SetText(TMP_Text label, string value)
        {
            if (!label) return;
            label.text = value ?? string.Empty;
            label.gameObject.SetActive(!string.IsNullOrEmpty(value));
        }

        IEnumerator Press()
        {
            float elapsed = 0;
            while (elapsed < PressDuration)
            {
                float shrink = 1f - .05f * Mathf.Sin(Mathf.PI * elapsed / PressDuration);
                visual.localScale = new Vector3(shrink, shrink, 1);
                yield return null;
                elapsed += Time.unscaledDeltaTime;
            }
            visual.localScale = Vector3.one;
            press = null;
        }

        void StopPress()
        {
            if (press != null) StopCoroutine(press);
            press = null;
            if (visual) visual.localScale = Vector3.one;
        }

        void OnDisable()
        {
            StopPress();
            shownState = BuildingCardState.Normal;
            rendered = false;
        }
    }
}
