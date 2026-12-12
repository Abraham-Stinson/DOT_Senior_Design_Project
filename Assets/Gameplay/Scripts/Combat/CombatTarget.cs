using UnityEngine;
using TMPro;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;

namespace PirateGame.Gameplay.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatHealth))]
    public sealed class CombatTarget : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private bool isShip;
        [SerializeField] private bool allowInteraction = true;
        public bool AllowsInteraction => allowInteraction;
        [SerializeField] private Vector2 hitboxSize = new(0.6f, 0.9f);
        [SerializeField] private Vector2 hitboxOffset = Vector2.zero;

        [Header("World Health Bar")]
        [SerializeField] private bool showHealthBar = true;
        [SerializeField] private Vector2 barOffset = new(0f, 1.25f);
        [SerializeField, Min(0.01f)] private float barWidth = 0.8f;
        [SerializeField, Min(0.01f)] private float barHeight = 0.09f;
        [SerializeField] private int sortingOrder = 19;

        private Sprite barSprite;
        private Transform barRoot;
        private SpriteRenderer barBackground;
        [SerializeField, Min(0)] int criticalHealth = 5;
        [SerializeField, Min(.1f)] float hitDisplaySeconds = 1.5f;
        [SerializeField] BuildingUpgradeData criticalCannonData;
        SpriteRenderer[] segments;
        TextMeshPro healthLabel;
        BuildingUpgrade upgrade;
        BuildingConstruction construction;
        WorldFeedback feedback;
        int previousHealth, shownHealth, shownMaximum;
        float revealUntil;
        bool focused, docked;

        internal void SetInteraction(bool active, bool isDocked)
        {
            focused = allowInteraction && active;
            docked = isDocked;
        }

        public bool IsShip => isShip;
        public CombatHealth Health { get; private set; }
        public BoxCollider2D Hitbox { get; private set; }

        internal bool OverlapsPlacement(Vector2 center, Vector2 halfSize)
        {
            Vector2 hullCenter = transform.TransformPoint(hitboxOffset);
            Vector2 horizontal = transform.TransformVector(hitboxSize.x * .5f, 0f, 0f);
            Vector2 vertical = transform.TransformVector(0f, hitboxSize.y * .5f, 0f);
            return Mathf.Abs(center.x - hullCenter.x) < halfSize.x + Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x) &&
                Mathf.Abs(center.y - hullCenter.y) < halfSize.y + Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y);
        }

        private void Awake()
        {
            Health = GetComponent<CombatHealth>();
            upgrade = GetComponent<BuildingUpgrade>();
            construction = GetComponent<BuildingConstruction>();
        }

        private void OnEnable()
        {
            if (!BattleSessionBootstrap.CanInitializeGameplay(gameObject.scene)) return;

            // This child exists only on the actual runtime building,
            // not on the prefab preview carried by the zeppelin.
            if (Hitbox == null)
            {
                var obj = new GameObject("CombatHitbox");
                obj.transform.SetParent(transform, false);
                Hitbox = obj.AddComponent<BoxCollider2D>();
                Hitbox.isTrigger = true;
            }

            Hitbox.size = new Vector2(
                Mathf.Max(0.01f, hitboxSize.x),
                Mathf.Max(0.01f, hitboxSize.y));
            Hitbox.offset = hitboxOffset;
            // Replicas keep trigger geometry for the read-only trajectory preview.
            Hitbox.enabled = !Health.IsDead;

            previousHealth = Health.CurrentHealth;
            Health.HealthChanged += OnHealthChanged;
            Health.Died += OnDied;

            if (showHealthBar && barRoot == null) CreateBar();
            if (feedback == null) feedback = WorldFeedback.Create(transform, sortingOrder);
        }

        private void LateUpdate()
        {
            if (!Health || !feedback) return;
            if (BattleSessionBootstrap.IntroductionPending(gameObject.scene))
            {
                if (barRoot) barRoot.gameObject.SetActive(false);
                feedback.Present(false, false, false, false, false, false);
                return;
            }
            bool building = construction && !construction.Completed;
            bool alive = !Health.IsDead;
            bool visible = alive && (focused || building || Time.time < revealUntil);
            if (barRoot)
            {
                barRoot.rotation = Quaternion.identity;
                barRoot.gameObject.SetActive(showHealthBar && visible);
            }
            if (shownHealth != Health.CurrentHealth || shownMaximum != Health.MaxHealth)
            {
                previousHealth = Health.CurrentHealth;
                RefreshBar();
            }
            int threshold = criticalCannonData ? criticalCannonData.GetStats(1)?.damage ?? criticalHealth : criticalHealth;
            feedback.Present(focused && alive, docked, building,
                alive && !building && Health.CurrentHealth < Health.MaxHealth && Health.CurrentHealth <= threshold,
                revealUntil - Time.time > hitDisplaySeconds - .2f,
                construction && Time.time < construction.FeedbackUntil);
        }

        private void OnHealthChanged(int current, int maximum)
        {
            if (Hitbox && current == 0) Hitbox.enabled = false;
            if (current < previousHealth) revealUntil = Time.time + hitDisplaySeconds;
            previousHealth = current;
            RefreshBar();
        }

        private void OnDied(CombatHealth health)
        {
            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) return;
            if (Hitbox != null) Hitbox.enabled = false;
            RefreshBar();

            if (isShip)
            {
                // Preserve the defeated ship for the final battlefield view.
                Debug.Log($"[Combat] Ship defeated: {health.Owner}", this);
                return;
            }

            // Ground buildings share E3 for damage and terrain destruction.
            var actor = GetComponent<BuildingActor>();
            if (actor != null)
            {
                if (actor.TryDestroy(DestructionReason.HealthDepleted))
                    return;

                // Fail closed in the local prototype; never leave a dead
                // functional tower active if its lifecycle was misconfigured.
                Debug.LogError("[Combat] E3 rejected health destruction; local fallback.", this);
            }

            // Floating buildings have no terrain actor. Deactivation releases
            // territory, footprint, docking and mine claim immediately.
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void CreateBar()
        {
            barSprite = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            barSprite.name = "RuntimeHealthBar";

            var root = new GameObject("CombatHealthBar");
            barRoot = root.transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(barOffset.x, barOffset.y, 0f);

            barBackground = CreateBarPart("Background", sortingOrder);
            barBackground.color = new Color(.62f, .41f, .20f, 1f);

            segments = new SpriteRenderer[6];
            for (int i = 0; i < segments.Length; i++)
                segments[i] = CreateBarPart("Health segment", sortingOrder + 1);
            var label = new GameObject("Health and rank");
            label.transform.SetParent(barRoot, false);
            healthLabel = label.AddComponent<TextMeshPro>();
            healthLabel.fontSize = 1.65f;
            healthLabel.alignment = TextAlignmentOptions.Center;
            healthLabel.rectTransform.sizeDelta = new(2f, .25f);
            healthLabel.transform.localPosition = new(0f, .17f, 0f);
            healthLabel.GetComponent<MeshRenderer>().sortingOrder = sortingOrder + 2;
            RefreshBar();
        }

        private SpriteRenderer CreateBarPart(string partName, int order)
        {
            var obj = new GameObject(partName);
            obj.transform.SetParent(barRoot, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = barSprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void RefreshBar()
        {
            if (barRoot == null || Health == null) return;
            shownHealth = Health.CurrentHealth;
            shownMaximum = Health.MaxHealth;
            barRoot.localPosition = new Vector3(barOffset.x, barOffset.y, 0f);

            float width = Mathf.Max(.1f, barWidth);
            float height = Mathf.Max(.06f, barHeight);
            barBackground.transform.localScale = new(width, height, 1);
            float step = (width - .02f) / segments.Length;
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                segment.transform.localScale = new(step * .87f, height * .72f, 1);
                segment.transform.localPosition = new(-width * .5f + .01f + step * (i + .5f), 0, 0);
                float amount = Mathf.Clamp01(Health.HealthNormalized * segments.Length - i);
                segment.color = Color.Lerp(new(.39f,.17f,.18f), new(.53f,.84f,.48f), amount);
            }
            string rank = upgrade && upgrade.CurrentLevel > 1 ? (upgrade.CurrentLevel == 3 ? "<color=#F8CF86>^^</color>  " : "<color=#F8CF86>^</color>  ") : "";
            healthLabel.text = $"{rank}{Health.CurrentHealth}/{Health.MaxHealth}";
        }

        private void OnDisable()
        {
            if (Health != null)
            {
                Health.HealthChanged -= OnHealthChanged;
                Health.Died -= OnDied;
            }
            if (Hitbox != null) Hitbox.enabled = false;
            focused = false;
            if (barRoot != null) barRoot.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (barSprite != null) Destroy(barSprite);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(hitboxOffset, new Vector3(hitboxSize.x, hitboxSize.y, 0.01f));
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
