
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;

namespace PirateGame.Gameplay.Buildings
{
    [RequireComponent(typeof(BuildingFootprint))]
    [RequireComponent(typeof(BuildingUpgrade))]
    public sealed class CannonTower : MonoBehaviour
    {
        private static readonly HashSet<CannonTower>
            activeTowers = new();

        public static IReadOnlyCollection<CannonTower>
            ActiveTowers => activeTowers;

        [Header("References")]
        [SerializeField] private Transform turretPivot;
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform dockPoint;

        [System.Serializable]
        private struct LevelOnePart
        {
            public SpriteRenderer renderer;
            public Sprite blue, red;
            public Sprite For(TerritoryOwner owner) => owner == TerritoryOwner.Red ? red : blue;
        }

        [Header("Level 1 R1 rig")]
        [SerializeField] private Transform levelOnePivot, levelOneMuzzle;
        [SerializeField] private SpriteRenderer[] legacyArt;
        [SerializeField] private LevelOnePart[] levelOneArt;

        private TerritoryOwner presentedOwner = (TerritoryOwner)(-1);

        [Header("Initial Aim")]
        [SerializeField] private float initialAngle = 38f;

        [SerializeField, Range(0f, 1f)]
        private float initialPower = 0.7f;

        [Header("Aim Feel")]

        [SerializeField, Min(0.01f)]
        private float fineAimSpeed = 0.25f;

        [SerializeField, Min(0.01f)]
        private float fastAimSpeed = 0.85f;

        [SerializeField, Min(0.01f)]
        private float accelerationTime = 0.45f;

        [SerializeField, Min(0.1f)]
        private float minimumProjectileSpeed = 1f;

        [Header("Fire Settings")]

        [SerializeField]
        private CannonProjectile projectilePrefab;

        [Header("Trajectory Preview")]

        [SerializeField] private bool showTrajectory = true;

        [SerializeField, Min(0.05f)]
        private float arrowSpacing = 0.55f;

        [SerializeField, Min(0.01f)]
        private float arrowSize = 0.23f;

        [SerializeField, Min(1)]
        private int maximumArrows = 80;

        [SerializeField]
        private int trajectorySortingOrder = 16;

        [SerializeField]
        private Color trajectoryColor =
            new Color(0.3f, 1f, 0.25f, 0.9f);

        [SerializeField, Min(0.01f)]
        private float previewRefreshInterval = 0.04f;

        [Header("Impact Preview")]

        [SerializeField]
        private bool showImpactPreview = false;

        [SerializeField]
        private Color impactPreviewColor =
            new Color(1f, 0.85f, 0.25f, 0.8f);

        [Header("Runtime State")]

        [SerializeField] private Vector2 normalizedAim;
        [SerializeField] private Vector2 launchVelocity;
        [SerializeField] private float aimAngle;
        [SerializeField] private float currentProjectileSpeed;
        [SerializeField] private bool isOccupied;
        [SerializeField] private float cooldownRemaining;

        private BuildingFootprint footprint;
        private BuildingUpgrade upgrade;

        private float horizontalHold;
        private float verticalHold;
        private float previousHorizontal;
        private float previousVertical;

        private float nextPreviewRefresh;

        private Texture2D arrowTexture;
        private Texture2D impactTexture;

        private Sprite arrowSprite;
        private Sprite impactSprite;

        private SpriteRenderer impactMarker;

        private readonly List<SpriteRenderer>
            trajectoryArrows = new();

        private readonly HashSet<ShieldLayer> previewBrokenLayers = new();

        private readonly CannonBallistics ballistics =
            new CannonBallistics();

        public TerritoryOwner Owner =>
            footprint != null
                ? footprint.Owner
                : TerritoryOwner.None;

        internal CannonProjectile ProjectilePrefab => projectilePrefab;
        internal void PresentReplica(float angle, float power, float cooldown, float duration, bool occupied)
        {
            // Reuse the same inverse aim mapping used by the authoring defaults.
            normalizedAim = Quaternion.Euler(0,0,angle) * Vector2.right * power;
            ApplyAim();
            if (cooldownRemaining > 0f && cooldown <= 0f) GameAudio.PlayTowerCooldownReady(transform.position);
            cooldownRemaining = cooldown;
            CooldownDuration = duration;
            isOccupied = occupied;
        }

        private bool UsesR1 => levelOnePivot && levelOneMuzzle;
        public Transform Muzzle => UsesR1 ? levelOneMuzzle : muzzle;
        internal Transform PreviewPivot => UsesR1 ? levelOnePivot : turretPivot;
        internal float InitialAim(TerritoryOwner team) => team == TerritoryOwner.Red ? 180f - initialAngle : initialAngle;

        internal Sprite CarrySprite(SpriteRenderer renderer, TerritoryOwner team)
        {
            if (levelOneArt != null)
                foreach (var part in levelOneArt)
                    if (part.renderer == renderer) return part.For(team);
            return renderer.sprite;
        }

        private void RefreshArt()
        {
            if (levelOneArt == null || levelOneArt.Length == 0 ||
                presentedOwner == Owner) return;
            presentedOwner = Owner;
            foreach (var renderer in legacyArt) renderer.enabled = !UsesR1;
            foreach (var part in levelOneArt)
            {
                part.renderer.enabled = UsesR1;
                part.renderer.sprite = part.For(Owner);
            }
        }
        public Transform DockPoint => dockPoint;

        public bool IsOccupied => isOccupied;
        public float AimAngle => aimAngle;

        public float CurrentProjectileSpeed =>
            currentProjectileSpeed;

        public float PowerNormalized =>
            normalizedAim.magnitude;

        public int CurrentLevel =>
            upgrade != null
                ? upgrade.CurrentLevel
                : 1;

        public float CooldownRemaining =>
            cooldownRemaining;
        public float CooldownDuration { get; private set; }

        private BuildingUpgradeData.LevelStats Stats =>
            upgrade != null
                ? upgrade.CurrentStats
                : null;

        public float MaxProjectileSpeed =>
            Stats != null
                ? Stats.maxProjectileSpeed
                : 0f;

        public int MaxHealth =>
            Stats != null ? Stats.maxHealth : 0;

        public int Damage =>
            Stats != null ? Stats.damage : 0;

        public float ExplosionRadius =>
            Stats != null ? Stats.explosionRadius : 0f;

        public bool CanFire =>
            BuildingConstruction.IsComplete(this) && BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) && isOccupied &&
            Stats != null &&
            cooldownRemaining <= 0f &&
            currentProjectileSpeed >= minimumProjectileSpeed;

        private void Awake()
        {
            footprint = GetComponent<BuildingFootprint>();
            upgrade = GetComponent<BuildingUpgrade>();
        }

        private void OnEnable()
        {
            if (!BattleSessionBootstrap.CanInitializeGameplay(gameObject.scene)) return;
            footprint = GetComponent<BuildingFootprint>();
            upgrade = GetComponent<BuildingUpgrade>();

            isOccupied = false;
            cooldownRemaining = 0f;

            ResetAimInput();

            float radians = InitialAim(Owner) * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians));

            normalizedAim =
                direction * Mathf.Clamp01(initialPower);

            if (upgrade != null)
                upgrade.LevelChanged += OnLevelChanged;

            if (Stats == null)
            {
                Debug.LogError(
                    "[Cannon] Upgrade Data is missing.",
                    this);
            }

            ApplyAim();

            activeTowers.Add(this);
            if (GetComponent<TowerInteractionView>() == null)
                gameObject.AddComponent<TowerInteractionView>();
        }

        private void OnDisable()
        {
            if (upgrade != null)
                upgrade.LevelChanged -= OnLevelChanged;

            activeTowers.Remove(this);

            isOccupied = false;

            ResetAimInput();
            HidePreview();
        }

        private void Update()
        {
            if (!BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) return;
            float previousCooldown = cooldownRemaining;
            cooldownRemaining = Mathf.Max(
                0f,
                cooldownRemaining - Time.deltaTime);
            if (previousCooldown > 0f && cooldownRemaining <= 0f)
                GameAudio.PlayTowerCooldownReady(transform.position);
        }

        private void LateUpdate()
        {
            var online = BattleSessionBootstrap.OnlineFor(gameObject.scene);
            if (online && !online.IsLocal(Owner) ||
                !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) && !BattleSessionBootstrap.IsReplica(gameObject.scene) ||
                !isOccupied || !showTrajectory)
            {
                HidePreview();
                return;
            }

            if (Time.time < nextPreviewRefresh)
                return;

            nextPreviewRefresh =
                Time.time + previewRefreshInterval;

            UpdateTrajectory();
        }

        public bool TryOccupy(TerritoryOwner playerOwner)
        {
            if (!BuildingConstruction.IsComplete(this) || !BattleSessionBootstrap.CanControl(gameObject.scene,playerOwner) || !isActiveAndEnabled ||
                isOccupied ||
                dockPoint == null ||
                Stats == null ||
                playerOwner == TerritoryOwner.None ||
                playerOwner != Owner)
            {
                return false;
            }

            isOccupied = true;

            ResetAimInput();

            nextPreviewRefresh = 0f;

            return true;
        }

        public void Release()
        {
            isOccupied = false;

            ResetAimInput();
            HidePreview();
        }

        public bool TryUpgrade(
            TerritoryOwner playerOwner,
            GoldEconomy economy)
        {
            if (!isOccupied ||
                playerOwner != Owner ||
                upgrade == null)
            {
                return false;
            }

            return upgrade.TryUpgrade(
                playerOwner,
                economy);
        }

        private void OnLevelChanged(
            int previousLevel,
            int newLevel)
        {
            ApplyAim();

            // Preserve the existing cooldown and aim.
            nextPreviewRefresh = 0f;
        }

        public void AdjustAim(
            Vector2 input,
            float deltaTime)
        {
            if (BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) ApplyAimInput(input,deltaTime);
        }

        internal void PreviewAim(Vector2 input,float deltaTime)
        {
            if (BattleSessionBootstrap.IsReplica(gameObject.scene)) ApplyAimInput(input,deltaTime);
        }

        void ApplyAimInput(Vector2 input,float deltaTime)
        {
            if (!isOccupied || deltaTime <= 0f) return;

            float x = Mathf.Clamp(input.x, -1f, 1f);
            float y = Mathf.Clamp(input.y, -1f, 1f);

            float horizontalRate = GetAxisRate(
                x,
                ref previousHorizontal,
                ref horizontalHold,
                deltaTime);

            float verticalRate = GetAxisRate(
                y,
                ref previousVertical,
                ref verticalHold,
                deltaTime);

            Vector2 adjustment = new Vector2(
                horizontalRate,
                verticalRate);

            if (Mathf.Abs(x) > 0.001f &&
                Mathf.Abs(y) > 0.001f)
            {
                adjustment *= 0.70710678f;
            }

            Vector2 previousAim = normalizedAim;
            normalizedAim += adjustment * deltaTime;

            normalizedAim = Vector2.ClampMagnitude(
                normalizedAim, 1f);

            if ((normalizedAim - previousAim).sqrMagnitude > 0.000001f)
                GameAudio.PlayAimAdjust(transform.position);

            ApplyAim();
        }

        private float GetAxisRate(
            float input,
            ref float previousInput,
            ref float holdTime,
            float deltaTime)
        {
            if (Mathf.Abs(input) < 0.001f)
            {
                previousInput = 0f;
                holdTime = 0f;

                return 0f;
            }

            if (previousInput == 0f ||
                Mathf.Sign(input) != Mathf.Sign(previousInput))
            {
                holdTime = 0f;
            }

            float ramp = Mathf.Clamp01(
                holdTime /
                Mathf.Max(0.01f, accelerationTime));

            float smoothRamp =
                ramp * ramp * (3f - 2f * ramp);

            float speed = Mathf.Lerp(
                fineAimSpeed,
                Mathf.Max(fineAimSpeed, fastAimSpeed),
                smoothRamp);

            holdTime += deltaTime;
            previousInput = input;

            return input * speed;
        }

        private void ResetAimInput()
        {
            horizontalHold = 0f;
            verticalHold = 0f;
            previousHorizontal = 0f;
            previousVertical = 0f;
        }

        private void ApplyAim()
        {
            RefreshArt();
            launchVelocity =
                normalizedAim * MaxProjectileSpeed;

            currentProjectileSpeed =
                launchVelocity.magnitude;

            if (normalizedAim.sqrMagnitude < 0.000001f)
                return;

            aimAngle = Mathf.Repeat(
                Mathf.Atan2(
                    normalizedAim.y,
                    normalizedAim.x) *
                Mathf.Rad2Deg,
                360f);

            RefreshWorldAim();
        }

        internal void RefreshWorldAim()
        {
            var rotation = Quaternion.Euler(0f, 0f, aimAngle);
            if (turretPivot) turretPivot.rotation = rotation;
            if (levelOnePivot) levelOnePivot.rotation = rotation;
        }

        public bool TryFire(Transform projectilesRoot)
        {
            var activeMuzzle = Muzzle;
            if (!isActiveAndEnabled ||
                !CanFire ||
                projectilePrefab == null ||
                activeMuzzle == null)
            {
                return false;
            }

            // Snapshot all level-specific projectile values.

            int shotLevel = CurrentLevel;
            int shotDamage = Damage;

            float shotRadius = ExplosionRadius;
            float shotCooldown = Stats.cooldown;

            CannonProjectile projectile = Instantiate(
                projectilePrefab,
                activeMuzzle.position,
                activeMuzzle.rotation,
                projectilesRoot);

            projectile.Launch(
                Owner,
                launchVelocity,
                shotLevel,
                shotDamage,
                shotRadius);

            BattleSessionBootstrap.OnlineFor(gameObject.scene)?.ShotCreated(projectile);
            cooldownRemaining = CooldownDuration = shotCooldown;
            GameAudio.PlayCannonFired(activeMuzzle.position, shotLevel);

            Debug.Log(
                $"[Cannon] {Owner} Lv.{shotLevel} fired. " +
                $"Angle: {aimAngle:F1} | " +
                $"Speed: {currentProjectileSpeed:F1}");

            return true;
        }

        private void UpdateTrajectory()
        {
            var activeMuzzle = Muzzle;
            if (activeMuzzle == null ||
                projectilePrefab == null ||
                currentProjectileSpeed <
                    minimumProjectileSpeed)
            {
                HidePreview();
                return;
            }

            Rigidbody2D body =
                projectilePrefab.GetComponent<Rigidbody2D>();

            if (body == null)
            {
                HidePreview();
                return;
            }

            EnsurePreviewSprites();
            Physics2D.SyncTransforms();

            Vector2 position = activeMuzzle.position;
            Vector2 velocity = launchVelocity;

            Vector2 gravity =
                Physics2D.gravity * body.gravityScale;

            float dt = Mathf.Max(
                0.001f, Time.fixedDeltaTime);

            int totalSteps = Mathf.CeilToInt(
                projectilePrefab.Lifetime / dt);

            float spacing = Mathf.Max(
                0.05f, arrowSpacing);

            float accumulatedDistance = 0f;

            int arrowIndex = 0;

            bool foundImpact = false;

            CannonBallistics.Impact predictedImpact =
                default;

            int predictedLevel = CurrentLevel;
            previewBrokenLayers.Clear();

            for (int step = 0;
                 step < totalSteps;
                 step++)
            {
                Vector2 previous = position;

                bool collided = ballistics.StepShielded(
                    gameObject.scene,
                    Owner,
                    ref position,
                    ref velocity,
                    gravity,
                    projectilePrefab.CollisionRadius,
                    dt,
                    ref predictedLevel,
                    previewBrokenLayers,
                    out var impact);

                DrawTrajectorySegment(
                    previous,
                    position,
                    velocity,
                    spacing,
                    ref accumulatedDistance,
                    ref arrowIndex);

                if (collided)
                {
                    foundImpact = true;
                    predictedImpact = impact;
                    break;
                }

                if (CannonProjectile.IsOutsideWorld(position))
                    break;
            }

            HideUnusedArrows(arrowIndex);

            if (foundImpact && showImpactPreview && predictedImpact.Terrain != null)
            {
                DrawImpactMarker(
                    predictedImpact.Point);
            }
            else
            {
                HideImpactMarker();
            }
        }

        private void DrawTrajectorySegment(
            Vector2 from,
            Vector2 to,
            Vector2 direction,
            float spacing,
            ref float accumulatedDistance,
            ref int arrowIndex)
        {
            if (arrowIndex >= maximumArrows)
                return;

            float length =
                Vector2.Distance(from, to);

            while (length > 0.0001f &&
                   accumulatedDistance + length >= spacing &&
                   arrowIndex < maximumArrows)
            {
                float distanceToArrow =
                    spacing - accumulatedDistance;

                float t = Mathf.Clamp01(
                    distanceToArrow / length);

                Vector2 arrowPosition =
                    Vector2.Lerp(from, to, t);

                DrawArrow(
                    arrowIndex++,
                    arrowPosition,
                    direction);

                from = arrowPosition;

                length = Vector2.Distance(from, to);

                accumulatedDistance = 0f;
            }

            accumulatedDistance += length;
        }

        private void DrawArrow(
            int index,
            Vector2 position,
            Vector2 direction)
        {
            if (index >= trajectoryArrows.Count)
            {
                GameObject obj =
                    new GameObject("TrajectoryArrow");

                obj.transform.SetParent(
                    transform, false);

                SpriteRenderer renderer =
                    obj.AddComponent<SpriteRenderer>();

                renderer.sprite = arrowSprite;

                renderer.sortingOrder =
                    trajectorySortingOrder;

                trajectoryArrows.Add(renderer);
            }

            SpriteRenderer arrow =
                trajectoryArrows[index];

            arrow.gameObject.SetActive(true);

            arrow.color = trajectoryColor;

            arrow.transform.position =
                new Vector3(position.x, position.y, 0f);

            float rotation = Mathf.Atan2(
                direction.y,
                direction.x) * Mathf.Rad2Deg;

            arrow.transform.rotation =
                Quaternion.Euler(0f, 0f, rotation);

            arrow.transform.localScale =
                Vector3.one * arrowSize;
        }

        private void DrawImpactMarker(Vector2 point)
        {
            if (impactMarker == null)
            {
                GameObject obj =
                    new GameObject("ImpactPreview");

                obj.transform.SetParent(transform, false);

                impactMarker =
                    obj.AddComponent<SpriteRenderer>();

                impactMarker.sprite = impactSprite;

                impactMarker.sortingOrder =
                    trajectorySortingOrder + 1;
            }

            impactMarker.gameObject.SetActive(true);

            impactMarker.color = impactPreviewColor;

            impactMarker.transform.position =
                new Vector3(point.x, point.y, 0f);

            impactMarker.transform.rotation =
                Quaternion.identity;

            float diameter = ExplosionRadius * 2f;

            impactMarker.transform.localScale =
                new Vector3(diameter, diameter, 1f);
        }

        private void HidePreview()
        {
            HideUnusedArrows(0);
            HideImpactMarker();
        }

        private void HideImpactMarker()
        {
            if (impactMarker != null)
                impactMarker.gameObject.SetActive(false);
        }

        private void HideUnusedArrows(int startIndex)
        {
            for (int i = startIndex;
                 i < trajectoryArrows.Count; i++)
            {
                if (trajectoryArrows[i] != null)
                {
                    trajectoryArrows[i]
                        .gameObject.SetActive(false);
                }
            }
        }

        private void EnsurePreviewSprites()
        {
            if (arrowSprite == null)
            {
                arrowSprite = CreatePreviewSprite(
                    false,
                    out arrowTexture);
            }

            if (impactSprite == null)
            {
                impactSprite = CreatePreviewSprite(
                    true,
                    out impactTexture);
            }
        }

        private Sprite CreatePreviewSprite(
            bool ring,
            out Texture2D texture)
        {
            int size = ring ? 128 : 32;

            texture = new Texture2D(
                size,
                size,
                TextureFormat.RGBA32,
                false);

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels =
                new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx =
                        (x + 0.5f) / size * 2f - 1f;

                    float ny =
                        (y + 0.5f) / size * 2f - 1f;

                    byte alpha = 0;

                    if (ring)
                    {
                        float d = Mathf.Sqrt(
                            nx * nx + ny * ny);

                        if (d >= 0.94f && d <= 1f)
                            alpha = 255;
                        else if (d < 0.94f)
                            alpha = 30;
                    }
                    else
                    {
                        float halfHeight =
                            (0.9f - nx) * 0.36f;

                        bool inside =
                            nx >= -0.85f &&
                            nx <= 0.9f &&
                            Mathf.Abs(ny) <= halfHeight;

                        if (inside)
                            alpha = 255;
                    }

                    pixels[y * size + x] =
                        new Color32(
                            255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size);
        }

        private void OnDestroy()
        {
            if (arrowSprite != null)
                Destroy(arrowSprite);

            if (impactSprite != null)
                Destroy(impactSprite);

            if (arrowTexture != null)
                Destroy(arrowTexture);

            if (impactTexture != null)
                Destroy(impactTexture);
        }
    }
}
