using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateGame.UI
{
    internal sealed class CampaignCardReward : MonoBehaviour
    {
        const float Duration = 3.4f;
        static readonly Color Cream = new Color32(255, 244, 222, 255);
        static readonly Color Gold = new Color32(244, 202, 112, 255);

        CanvasGroup content;
        RectTransform card;
        Image gleam;
        RectTransform gleamRect;
        float elapsed;
        bool enterReleased;

        internal static CampaignCardReward Create(Transform canvas, BattlePreparationView.Artwork art,
            PreviewCatalog catalog, TerritoryOwner team)
        {
            var root = new GameObject("Campaign Card Reward", typeof(RectTransform), typeof(Image),
                typeof(CampaignCardReward));
            root.transform.SetParent(canvas, false);
            Stretch((RectTransform)root.transform);
            root.GetComponent<Image>().color = new Color(.055f, .105f, .145f, .86f);
            var reward = root.GetComponent<CampaignCardReward>();
            var body = Box("Reward content", root.transform, Vector2.zero, Vector2.zero);
            Stretch(body);
            reward.content = body.gameObject.AddComponent<CanvasGroup>();
            reward.content.blocksRaycasts = false;
            reward.content.interactable = false;

            AddText(body, "New card unlocked", "NEW CARD UNLOCKED", art.title, 76, 280, Gold);
            AddText(body, "Building name", catalog.cards[BattleCards.Shield].title, art.extra, 43, -235, Cream);
            AddText(body, "Skip", "ENTER — SKIP", art.bold, 24, -355, Cream);

            var frame = Box("Reward card", body, new Vector2(248, 310), Vector2.zero);
            reward.card = frame;
            var view = Instantiate(art.card, frame, false);
            var viewRect = (RectTransform)view.transform;
            viewRect.sizeDelta = new Vector2(160, 200);
            viewRect.anchoredPosition = Vector2.zero;
            viewRect.localScale = Vector3.one * 1.55f;
            view.Show(catalog, BattleCards.Shield, team, BuildingCardContext.Choices, BuildingCardState.Focused);

            var reveal = Box("Gold reveal", frame, new Vector2(198, 192), new Vector2(0, 25));
            reveal.gameObject.AddComponent<RectMask2D>();
            reward.gleamRect = Box("Moving glint", reveal, new Vector2(36, 290), Vector2.zero);
            reward.gleamRect.localRotation = Quaternion.Euler(0, 0, -24);
            reward.gleam = reward.gleamRect.gameObject.AddComponent<Image>();
            reward.gleam.raycastTarget = false;
            reward.Paint();
            return reward;
        }

        internal bool Tick(float deltaTime, Keyboard keyboard)
        {
            if (keyboard == null || !keyboard.enterKey.isPressed) enterReleased = true;
            if (enterReleased && keyboard?.enterKey.wasPressedThisFrame == true) return true;
            elapsed += deltaTime;
            Paint();
            return elapsed >= Duration;
        }

        void Paint()
        {
            float arrive = Mathf.SmoothStep(0, 1, elapsed / .57f);
            float open = Mathf.SmoothStep(0, 1, (elapsed - .14f) / .42f);
            card.anchoredPosition = new Vector2(0, Mathf.Lerp(-95, 10, arrive));
            card.localScale = new Vector3(Mathf.Lerp(.32f, 1f, open), Mathf.Lerp(.86f, 1f, arrive), 1);
            content.alpha = Mathf.Min(Mathf.SmoothStep(0, 1, elapsed / .2f),
                Mathf.SmoothStep(0, 1, (Duration - elapsed) / .23f));
            float flash = Mathf.Clamp01((elapsed - .47f) / .46f);
            gleamRect.anchoredPosition = new Vector2(Mathf.Lerp(-148, 148, flash), 0);
            gleam.color = new Color(Gold.r, Gold.g, Gold.b, .75f * Mathf.Sin(flash * Mathf.PI));
        }

        static void AddText(RectTransform parent, string name, string value, TMP_FontAsset font, float size, float y,
            Color color)
        {
            var rect = Box(name, parent, new Vector2(1200, 108), new Vector2(0, y));
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        static RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
