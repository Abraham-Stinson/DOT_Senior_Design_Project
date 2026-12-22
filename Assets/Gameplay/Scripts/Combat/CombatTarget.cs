using UnityEngine;
using TMPro;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using PirateGame.UI;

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

        private static Sprite segmentSprite, backgroundSprite;
        private static Texture2D backgroundMask;
        private static int barUsers;
        private Transform barRoot;
        private SpriteRenderer barBackground;
        private GameplayPresentationTheme barTheme;
        [SerializeField, Range(0f, 1f)] float criticalHealthFraction = .25f;
        [SerializeField] Vector2 criticalBurnAnchorOffset;
        [SerializeField, Min(.1f)] float hitDisplaySeconds = 1.5f;
        SpriteRenderer[] segments;
        TextMeshPro healthLabel;
        BuildingUpgrade upgrade;
        BuildingConstruction construction;
        WorldFeedback feedback;
        int previousHealth, shownHealth, shownMaximum;
        float revealUntil, damageTintUntil, damageTintStrength;
        bool focused, docked, crossedHalfHealth;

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
            var scene = gameObject.scene;
            if (BattleSessionBootstrap.IntroductionPending(scene))
            {
                if (barRoot) barRoot.gameObject.SetActive(false);
                feedback.Present(false, false, false, 0f, false, default);
                return;
            }
            bool building = construction && !construction.Completed;
            bool alive = !Health.IsDead;
            bool campaignEnded = BattleMatch.IsStopped(scene) && BattleSessionBootstrap.TryGetField(scene, out var field) &&
                field.CurrentMode == BattleMode.Campaign;
            bool visible = !campaignEnded && alive && (focused || building || Time.time < revealUntil);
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
            bool critical = !isShip && !campaignEnded && alive && !building &&
                Health.HealthNormalized <= criticalHealthFraction && Health.CurrentHealth < Health.MaxHealth;
            feedback.Present(!campaignEnded && focused && alive, docked, critical,
                Time.time < damageTintUntil ? damageTintStrength : 0f, construction && Time.time < construction.FeedbackUntil,
                hitboxOffset + Vector2.up * (hitboxSize.y * .23f) + criticalBurnAnchorOffset);
        }

        private void OnHealthChanged(int current, int maximum)
        {
            if (Hitbox && current == 0) Hitbox.enabled = false;
            if (current < previousHealth)
            {
                revealUntil = Time.time + hitDisplaySeconds;
                if (current > 0)
                {
                    bool contactEffect = !isShip && TryGetComponent<BuildingFootprint>(out _) &&
                        BattleEffects.HasCannonBuildingHit(gameObject.scene);
                    // Keep the red feedback short and dim on contact hits so it cannot cover the flash.
                    damageTintUntil = Time.time + (contactEffect ? .058f : .20f);
                    damageTintStrength = contactEffect ? .15f : .50f;
                    if (!contactEffect)
                        BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Hit, Hitbox ? Hitbox.bounds.center : transform.position);
                }
                else if (isShip)
                    BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Headquarters, transform.position);
            }
            previousHealth = current;
            RefreshBar();
        }

        internal float CannonHitSeverity(int before, int after, int maximum)
        {
            float severity = Mathf.Clamp01((before - after) / (float)Mathf.Max(1, maximum));
            if (after > 0 && after < before && !crossedHalfHealth && before * 2L >= maximum && after * 2L < maximum)
            {
                crossedHalfHealth = true;
                severity = Mathf.Max(severity, .72f);
            }
            return severity;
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
            BattleEffects.Play(gameObject.scene,
                TryGetComponent<BuildingFootprint>(out var footprint) && footprint.IsFloating
                    ? BattleEffects.Cue.BalloonBurst : BattleEffects.Cue.Demolition, transform.position);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void CreateBar()
        {
            if (!backgroundSprite) CreateBarSprites();
            barUsers++;
            barTheme = GameplayPresentationTheme.Shared;

            var root = new GameObject("CombatHealthBar");
            barRoot = root.transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(barOffset.x, barOffset.y, 0f);

            barBackground = CreateBarPart("Background", sortingOrder, backgroundSprite);
            barBackground.drawMode = SpriteDrawMode.Sliced;
            barBackground.color = barTheme.healthBarTrack;

            segments = new SpriteRenderer[6];
            for (int i = 0; i < segments.Length; i++)
                segments[i] = CreateBarPart("Health segment", sortingOrder + 1, segmentSprite);
            var label = new GameObject("Health and rank");
            label.transform.SetParent(barRoot, false);
            healthLabel = label.AddComponent<TextMeshPro>();
            healthLabel.font = barTheme.healthBarFont;
            healthLabel.fontSharedMaterial = barTheme.healthBarFont.material;
            healthLabel.color = barTheme.healthBarInk;
            healthLabel.fontSize = healthLabel.fontSizeMax = 1.65f;
            healthLabel.fontSizeMin = .4f;
            healthLabel.enableAutoSizing = true;
            healthLabel.textWrappingMode = TextWrappingModes.NoWrap;
            healthLabel.alignment = TextAlignmentOptions.Midline;
            healthLabel.rectTransform.sizeDelta = new(2f, .25f);
            // Keep Nunito's glyphs clear of the track without moving the label anchor.
            healthLabel.margin = new Vector4(0f, 0f, 0f, .05f);
            healthLabel.transform.localPosition = new(0f, .17f, 0f);
            healthLabel.GetComponent<MeshRenderer>().sortingOrder = sortingOrder + 2;
            RefreshBar();
        }

        private static void CreateBarSprites()
        {
            segmentSprite = Sprite.Create(Texture2D.whiteTexture,
                new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1f);
            segmentSprite.name = "Health bar segment";

            // A monochrome mask keeps the same corner radius on wide HQ and narrow building tracks.
            const int size = 16, radius = 6;
            backgroundMask = new Texture2D(size, size, TextureFormat.RGBA32, false)
                { name = "Health bar corner mask", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - size * .5f) - (size * .5f - radius));
                float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - size * .5f) - (size * .5f - radius));
                float coverage = Mathf.Clamp01(radius + .5f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(coverage * 255));
            }
            backgroundMask.SetPixels32(pixels);
            backgroundMask.Apply(false, true);
            backgroundSprite = Sprite.Create(backgroundMask, new Rect(0, 0, size, size), new Vector2(.5f, .5f),
                300f, 0, SpriteMeshType.FullRect, Vector4.one * radius);
            backgroundSprite.name = "Health bar rounded track";
        }

        private SpriteRenderer CreateBarPart(string partName, int order, Sprite sprite)
        {
            var obj = new GameObject(partName);
            obj.transform.SetParent(barRoot, false);
            var renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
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
            barBackground.size = new(width, height);
            healthLabel.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            float step = (width - .02f) / segments.Length;
            for (int i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                segment.transform.localScale = new(step * .87f, height * .72f, 1);
                segment.transform.localPosition = new(-width * .5f + .01f + step * (i + .5f), 0, 0);
                float amount = Mathf.Clamp01(Health.HealthNormalized * segments.Length - i);
                segment.color = Color.Lerp(barTheme.healthBarEmpty, barTheme.healthBarFilled, amount);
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
            if (segments == null || --barUsers != 0) return;
            Destroy(segmentSprite);
            Destroy(backgroundSprite);
            Destroy(backgroundMask);
            segmentSprite = null;
            backgroundSprite = null;
            backgroundMask = null;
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
