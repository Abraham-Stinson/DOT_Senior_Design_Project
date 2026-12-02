using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Terrain;

namespace PirateGame.Gameplay.Combat
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatHealth))]
    public sealed class CombatTarget : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private bool isShip;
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
        private SpriteRenderer barFill;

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

        private bool IsLocalPrototype =>
            Application.isEditor &&
            SceneManager.sceneCount == 1 &&
            gameObject.scene == SceneManager.GetActiveScene() &&
            gameObject.scene.name == "Level_01";

        private void Awake()
        {
            Health = GetComponent<CombatHealth>();
        }

        private void OnEnable()
        {
            if (!IsLocalPrototype) return;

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
            Hitbox.enabled = !Health.IsDead;

            Health.HealthChanged += OnHealthChanged;
            Health.Died += OnDied;

            if (showHealthBar && barRoot == null)
                CreateBar();
        }

        private void LateUpdate()
        {
            if (barRoot == null) return;
            barRoot.gameObject.SetActive(showHealthBar);
            RefreshBar();
        }

        private void OnHealthChanged(int current, int maximum)
        {
            RefreshBar();
        }

        private void OnDied(CombatHealth health)
        {
            if (!IsLocalPrototype) return;
            if (Hitbox != null) Hitbox.enabled = false;
            RefreshBar();

            if (isShip)
            {
                // Keep the ship in the scene at 0 HP until
                // the match-end controller is implemented.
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
            barBackground.color = new Color(0.25f, 0.10f, 0.10f, 1f);

            barFill = CreateBarPart("Fill", sortingOrder + 1);
            barFill.color = new Color(0.25f, 0.9f, 0.25f, 1f);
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
            barRoot.localPosition = new Vector3(barOffset.x, barOffset.y, 0f);

            float ratio = Mathf.Clamp01(Health.HealthNormalized);
            float width = Mathf.Max(0.01f, barWidth);
            float height = Mathf.Max(0.01f, barHeight);
            float fillWidth = Mathf.Max(0f, width - 0.02f) * ratio;

            barBackground.transform.localScale = new Vector3(width, height, 1f);
            barFill.transform.localScale =
                new Vector3(fillWidth, Mathf.Max(0.001f, height - 0.02f), 1f);
            barFill.transform.localPosition =
                new Vector3((-width + 0.02f + fillWidth) * 0.5f, 0f, 0f);
            barFill.enabled = ratio > 0f;
        }

        private void OnDisable()
        {
            if (Health != null)
            {
                Health.HealthChanged -= OnHealthChanged;
                Health.Died -= OnDied;
            }
            if (Hitbox != null) Hitbox.enabled = false;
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
