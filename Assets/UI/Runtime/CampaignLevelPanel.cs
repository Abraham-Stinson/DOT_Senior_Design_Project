using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    public sealed class CampaignLevelPanel : MonoBehaviour
    {
        [SerializeField] private TMP_Text index, title;
        [SerializeField] private Image thumbnail;
        [SerializeField] private CampaignBadges badges;
        [SerializeField] private Button fight;
        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 shownPosition;
        private float hiddenOffset;

        public string LevelId { get; private set; }
        public bool CanFight => isActiveAndEnabled && fight.IsInteractable();

        public void Present(CampaignMapGeometry.Level level, Sprite preview, int earnedMask)
        {
            LevelId = level.id;
            index.text = $"LEVEL {level.sequence:00}";
            title.text = level.name?.ToUpperInvariant() ?? string.Empty;
            thumbnail.sprite = preview;
            thumbnail.enabled = preview != null;
            badges.Present(earnedMask);
        }

        public void SetPresentation(float visibility, bool canFight)
        {
            if (!rect)
            {
                rect = (RectTransform)transform;
                group = GetComponent<CanvasGroup>();
                if (!group) group = gameObject.AddComponent<CanvasGroup>();
                shownPosition = rect.anchoredPosition;
                var parent = (RectTransform)rect.parent;
                hiddenOffset = rect.localPosition.y + rect.rect.yMax - parent.rect.yMin + 1f;
                group.blocksRaycasts = false;
            }
            float eased = Mathf.SmoothStep(0f, 1f, visibility);
            rect.anchoredPosition = shownPosition - Vector2.up * (hiddenOffset * (1f - eased));
            group.alpha = eased;
            fight.interactable = canFight;
            gameObject.SetActive(canFight || visibility > 0f);
        }
    }
}
