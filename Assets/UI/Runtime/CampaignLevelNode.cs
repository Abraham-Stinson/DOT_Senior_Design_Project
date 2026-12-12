using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI
{
    [System.Serializable]
    public sealed class CampaignBadges
    {
        [SerializeField] private Image[] icons;
        [SerializeField] private Sprite earned, unearned;

        public void Present(int mask)
        {
            for (int i = 0; i < icons.Length; i++)
                icons[i].sprite = (mask & (1 << i)) != 0 ? earned : unearned;
        }
    }

    public sealed class CampaignLevelNode : MonoBehaviour
    {
        [SerializeField] private Image disk, halo;
        [SerializeField] private TMP_Text number;
        [SerializeField] private Sprite availableDisk, selectedDisk, lockedDisk, completedDisk;
        [SerializeField] private GameObject badgeRow;
        [SerializeField] private CampaignBadges badges;
        [SerializeField] private MenuKitStyle style;

        public string LevelId { get; private set; }
        public bool Locked { get; private set; }
        public bool Completed { get; private set; }
        private Vector3 haloBaseScale;
        private float haloVisibility;
        private bool haloInitialized;

        public void Present(CampaignMapGeometry.Level level, bool available, bool nearby, bool completed, int earnedMask)
        {
            LevelId = level.id;
            Locked = !available;
            Completed = completed;
            bool selected = nearby && !Locked;
            disk.sprite = Locked ? lockedDisk : selected ? selectedDisk : Completed ? completedDisk : availableDisk;
            number.text = level.sequence.ToString();
            number.color = Locked || selected ? style.darkText : style.lightText;
            badgeRow.SetActive(!Locked && Completed);
            badges.Present(earnedMask);
        }

        public void ResetHalo()
        {
            if (!haloInitialized)
            {
                haloBaseScale = halo.rectTransform.localScale;
                haloInitialized = true;
            }
            haloVisibility = 0f;
            halo.enabled = false;
            halo.rectTransform.localScale = haloBaseScale;
        }

        public void AnimateHalo(bool selected, float alpha, float scale, float deltaTime)
        {
            if (!selected && haloVisibility <= 0f) return;
            haloVisibility = Mathf.MoveTowards(haloVisibility, selected ? 1f : 0f, deltaTime / .16f);
            halo.enabled = haloVisibility > 0f;
            var color = halo.color;
            color.a = alpha * Mathf.SmoothStep(0f, 1f, haloVisibility);
            halo.color = color;
            halo.rectTransform.localScale = haloBaseScale * scale;
        }
    }
}
