using TMPro;
using UnityEngine;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    // Local world-space presentation only. Gameplay stays in the controllers.
    [DisallowMultipleComponent]
    public sealed class TowerInteractionView : MonoBehaviour
    {
        [Header("Highlight (world units)")]
        [SerializeField, Min(.1f)] private float nearbyDiameter = 1.25f;
        [SerializeField, Min(.1f)] private float dockedDiameter = 1.65f;
        [SerializeField] private Vector2 highlightOffset = new(0f, .18f);
        [SerializeField] private int highlightSortingOrder = 11;
        [Header("World prompts")]
        [SerializeField] private float cooldownY = -.65f;
        [SerializeField] private float promptY = -.88f;
        [SerializeField] private float promptWithCooldownY = -1.13f;
        [SerializeField] private float promptFontSize = 2.3f;
        [SerializeField] private int textSortingOrder = 23;

        private CannonTower cannon;
        private ShieldTower shield;
        private BuildingUpgrade upgrade;
        private GoldEconomy economy;
        private TerritoryOwner owner;
        private bool focused, docked;
        private SpriteRenderer highlight, counterDisc;
        private TextMeshPro prompts, counter;
        private Transform worldUi;
        private Texture2D discTexture;
        private Sprite discSprite;
        LineRenderer cooldownRing;
        int displayedSeconds = -1, displayedSteps = -1;
        float readyUntil;
        bool wasCooling;

        private float Cooldown => cannon != null ? cannon.CooldownRemaining : shield != null ? shield.CooldownRemaining : 0f;
        private bool TowerEnabled => cannon != null ? cannon.isActiveAndEnabled : shield != null && shield.isActiveAndEnabled;

        private void Awake()
        {
            cannon = GetComponent<CannonTower>();
            shield = GetComponent<ShieldTower>();
            upgrade = GetComponent<BuildingUpgrade>();
        }

        public void SetFocus(bool isDocked, TerritoryOwner playerOwner, GoldEconomy gold)
        {
            focused = true;
            docked = isDocked;
            owner = playerOwner;
            economy = gold;
        }

        public void ClearFocus()
        {
            focused = false;
            docked = false;
            if (highlight != null) highlight.gameObject.SetActive(false);
            if (prompts != null) prompts.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!TowerEnabled)
            {
                HideAll();
                return;
            }
            bool cooling = Cooldown > 0f;
            if (wasCooling && !cooling) readyUntil = Time.time + .35f;
            wasCooling = cooling;
            bool completed = Time.time < readyUntil;
            if (!focused && !cooling && !completed) { HideAll(); return; }
            EnsureView();
            worldUi.rotation = Quaternion.identity;

            highlight.gameObject.SetActive(focused);
            if (focused)
            {
                highlight.transform.localPosition = highlightOffset;
                float diameter = docked ? dockedDiameter : nearbyDiameter;
                highlight.transform.localScale = new Vector3(diameter, diameter, 1f);
                highlight.color = docked ? new Color(.2f, 1f, .25f, .48f) : new Color(.2f, 1f, .25f, .32f);
            }

            counter.gameObject.SetActive(cooling || completed);
            counterDisc.gameObject.SetActive(cooling || completed);
            cooldownRing.enabled = cooling;
            if (cooling || completed)
            {
                int seconds = Mathf.CeilToInt(Cooldown);
                if (displayedSeconds != seconds)
                {
                    counter.text = cooling ? seconds.ToString() : "+";
                    displayedSeconds = seconds;
                }
                counter.transform.localPosition = new Vector3(0f, cooldownY, 0f);
                counterDisc.transform.localPosition = counter.transform.localPosition;
                if (cooling) UpdateRing();
            }

            string commands = focused ? BuildCommands(cooling) : "";
            prompts.gameObject.SetActive(!string.IsNullOrEmpty(commands));
            if (!string.IsNullOrEmpty(commands))
            {
                prompts.text = commands;
                // Top-aligned: additional rows extend downward.
                prompts.transform.localPosition = new Vector3(0f, cooling ? promptWithCooldownY : promptY, 0f);
            }
        }

        void UpdateRing()
        {
            float duration = cannon ? cannon.CooldownDuration : shield.CooldownDuration;
            const int full = 40;
            int steps = Mathf.CeilToInt(Mathf.Clamp01(Cooldown / Mathf.Max(.1f,duration)) * full);
            if (steps == displayedSteps) return;
            displayedSteps = steps;
            cooldownRing.positionCount = steps + 1;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.PI * .5f - 2 * Mathf.PI * i / full;
                cooldownRing.SetPosition(i, new Vector3(Mathf.Cos(angle)*.23f, cooldownY + Mathf.Sin(angle)*.23f, 0));
            }
        }

        private string BuildCommands(bool cooling)
        {
            bool blue = owner == TerritoryOwner.Blue;
            string dockKey = blue ? "E" : "RCTRL";
            string fireKey = blue ? "SPACE" : "ENTER";
            string upgradeKey = blue ? "LSHIFT" : "RSHIFT";
            string result = "";
            if (docked)
            {
                bool canUse = cannon != null ? cannon.CanFire : shield != null && shield.CanFire;
                string action = shield != null ? "USE" : "FIRE";
                result = $"<color={(canUse ? "#FFFFFF" : "#B0B0B0")}>{fireKey}  {action}</color>";
            }
            else if (!cooling) result = $"{dockKey}  DOCK";

            if (upgrade != null && !upgrade.IsMaxLevel && upgrade.NextStats != null)
            {
                int cost = upgrade.NextUpgradeCost;
                bool affordable = economy != null && economy.CanAfford(owner, cost);
                if (result.Length > 0) result += "\n";
                result += $"<color={(affordable ? "#FFFFFF" : "#FF7777")}>{upgradeKey}  UPGRADE  {cost}G</color>";
            }
            if (docked)
            {
                if (result.Length > 0) result += "\n";
                result += $"{dockKey}  LEAVE";
            }
            return result;
        }

        private void EnsureView()
        {
            if (highlight != null) return;
            const int size = 64;
            discTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            discTexture.filterMode = FilterMode.Bilinear;
            discTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2((x + .5f) / size * 2f - 1f, (y + .5f) / size * 2f - 1f).magnitude;
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.73f, 1f, r));
                pixels[y * size + x] = new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha * 255f));
            }
            discTexture.SetPixels32(pixels);
            discTexture.Apply();
            discSprite = Sprite.Create(discTexture, new Rect(0,0,size,size), new Vector2(.5f,.5f), size);
            worldUi = new GameObject("Upright tower feedback").transform;
            worldUi.SetParent(transform, false);
            highlight = MakeDisc("InteractionHighlight", highlightSortingOrder, transform);
            counterDisc = MakeDisc("CooldownDisc", textSortingOrder - 1, worldUi);
            counterDisc.transform.localScale = new Vector3(.48f,.48f,1f);
            counterDisc.color = new Color(.30f,.19f,.12f,.98f);
            var ringRoot = new GameObject("Cooldown progress");
            ringRoot.transform.SetParent(worldUi, false);
            cooldownRing = ringRoot.AddComponent<LineRenderer>();
            cooldownRing.sharedMaterial = counterDisc.sharedMaterial;
            cooldownRing.useWorldSpace = false;
            cooldownRing.startWidth = cooldownRing.endWidth = .027f;
            cooldownRing.startColor = cooldownRing.endColor = new Color(1f,.75f,.33f);
            cooldownRing.sortingOrder = textSortingOrder;
            counter = MakeText("CooldownNumber", 3.1f, TextAlignmentOptions.Center, new Vector2(1f, .5f));
            counter.color = new Color(1f,.93f,.75f);
            prompts = MakeText("InteractionPrompts", promptFontSize, TextAlignmentOptions.Top, new Vector2(4.3f, 1.4f));
            // Top anchor/pivot keeps prompts below the building.
            prompts.rectTransform.pivot = new Vector2(.5f, 1f);
        }

        private SpriteRenderer MakeDisc(string label, int order, Transform parent)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = discSprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private TextMeshPro MakeText(string label, float size, TextAlignmentOptions alignment, Vector2 dimensions)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(worldUi, false);
            var tmp = obj.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = alignment;
            tmp.richText = true;
            tmp.rectTransform.sizeDelta = dimensions;
            var renderer = tmp.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.sortingOrder = textSortingOrder;
            return tmp;
        }

        private void HideAll()
        {
            if (highlight != null) highlight.gameObject.SetActive(false);
            if (prompts != null) prompts.gameObject.SetActive(false);
            if (counter != null) counter.gameObject.SetActive(false);
            if (counterDisc != null) counterDisc.gameObject.SetActive(false);
            if (cooldownRing != null) cooldownRing.enabled = false;
        }
        private void OnDisable() { ClearFocus(); HideAll(); }
        private void OnDestroy()
        {
            if (discSprite != null) Destroy(discSprite);
            if (discTexture != null) Destroy(discTexture);
        }
    }
}
