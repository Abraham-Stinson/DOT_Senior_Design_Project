using System.Collections.Generic;
using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;

namespace PirateGame.Gameplay.Buildings
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BuildingFootprint), typeof(BuildingUpgrade))]
    public sealed class ShieldTower : MonoBehaviour
    {
        private static readonly HashSet<ShieldTower> activeTowers = new();
        public static IReadOnlyCollection<ShieldTower> ActiveTowers => activeTowers;

        [Header("References")]
        [SerializeField] private Transform turretPivot;
        [SerializeField] private Transform shieldOrigin;
        [SerializeField] private Transform dockPoint;
        [System.Serializable]
        private struct TeamPart
        {
            public SpriteRenderer renderer;
            public Sprite blue, red;
            public Sprite For(TerritoryOwner owner) => owner == TerritoryOwner.Red ? red : blue;
        }

        [Header("Photoshop art")]
        [SerializeField] private Transform dishVisualPivot;
        [SerializeField] private Sprite blueArc, redArc;
        [SerializeField] private TeamPart[] teamArt;

        internal Sprite CarrySprite(SpriteRenderer renderer, TerritoryOwner team)
        {
            if (teamArt != null)
                foreach (var part in teamArt)
                    if (part.renderer == renderer) return part.For(team);
            return renderer.sprite;
        }

        [Header("Shield Geometry")]
        [SerializeField, Min(0.5f)] private float outerRadius = 2f;
        [SerializeField, Range(10f, 180f)] private float coverageAngle = 90f;
        [SerializeField, Min(0.03f)] private float layerSpacing = 0.10f;
        [SerializeField, Min(0.01f)] private float lineWidth = 0.045f;
        [SerializeField, Range(12, 96)] private int arcSegments = 48;
        [SerializeField] private int sortingOrder = 15;
        [Header("Aim Feel (degrees per second)")]
        [SerializeField, Min(1f)] private float fineAimSpeed = 35f;
        [SerializeField, Min(1f)] private float fastAimSpeed = 180f;
        [SerializeField, Min(0.01f)] private float accelerationTime = 0.45f;
        [SerializeField] private Material lineMaterial;
        [Header("Runtime State")]
        [SerializeField] private float aimAngle;
        [SerializeField] private float activeAngle;
        [SerializeField] private bool isOccupied;
        [SerializeField] private float cooldownRemaining;
        [SerializeField] private int remainingLayers;

        private BuildingFootprint footprint;
        private BuildingUpgrade upgrade;
        private readonly List<ShieldLayer> layers = new();
        private LineRenderer preview;
        private LineRenderer previewArrow;
        private Material runtimeMaterial;
        private Vector2 previousInput;
        private float holdTime;
        private bool registered;
        private bool hasActivatedShield;
        byte layerGeneration;
        internal byte LayerGeneration => layerGeneration;
        internal float ShieldAngle => activeAngle;
        internal byte LayerMask
        {
            get
            {
                byte result = 0;
                for (int i = 0; i < layers.Count; i++)
                    if (layers[i] && layers[i].IsIntact) result |= (byte)(1 << i);
                return result;
            }
        }

        internal void PresentReplica(float aim, float active, float cooldown, float duration, byte mask, byte generation, bool occupied)
        {
            aimAngle = aim;
            ApplyAim();
            if (cooldownRemaining > 0f && cooldown <= 0f) GameAudio.PlayTowerCooldownReady(transform.position);
            cooldownRemaining = cooldown;
            CooldownDuration = duration;
            isOccupied = occupied;
            bool deployedNow = false;
            int previousIntact = remainingLayers;
            if (layerGeneration != generation)
            {
                deployedNow = generation > layerGeneration && mask != 0;
                layerGeneration = generation;
                ClearLayers();
            }
            activeAngle = active;
            if (mask != 0 && EnsureMaterial())
                for (int i = 0; i < MaximumLayers; i++)
                {
                    if (i >= layers.Count) AddLayer(i);
                    layers[i].gameObject.SetActive((mask & (1 << i)) != 0);
                }
            else foreach (var layer in layers) if (layer) layer.gameObject.SetActive(false);
            RefreshRemainingLayers();
            if (deployedNow) GameAudio.PlayShieldDeployed(transform.position);
            else if (remainingLayers < previousIntact) GameAudio.PlayShieldLayerBroken(transform.position);
        }

        public TerritoryOwner Owner => footprint != null ? footprint.Owner : TerritoryOwner.None;
        public Transform DockPoint => dockPoint;
        internal Transform PreviewPivot => dishVisualPivot ? dishVisualPivot : turretPivot;
        public bool IsOccupied => isOccupied;
        public int CurrentLevel => upgrade != null ? upgrade.CurrentLevel : 1;
        public static int LayersForLevel(int level) => Mathf.Clamp(level, 1, 3) + 1;
        public int MaximumLayers => LayersForLevel(CurrentLevel);
        public int RemainingLayers => remainingLayers;
        public float CooldownRemaining => cooldownRemaining;
        public float CooldownDuration { get; private set; }
        public float AimAngle => aimAngle;
        public bool CanFire => BuildingConstruction.IsComplete(this) && BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene) && registered && isOccupied && cooldownRemaining <= 0f && upgrade.CurrentStats != null;

        private void Awake()
        {
            footprint = GetComponent<BuildingFootprint>();
            upgrade = GetComponent<BuildingUpgrade>();
        }

        private void OnEnable()
        {
            if (!BattleSessionBootstrap.CanInitializeGameplay(gameObject.scene)) return;
            if (turretPivot == null || shieldOrigin == null || dockPoint == null || upgrade.CurrentStats == null)
            {
                Debug.LogError("[Shield] Missing references or upgrade data.", this);
                return;
            }
            if (teamArt != null)
                foreach (var part in teamArt)
                    part.renderer.sprite = part.For(Owner);
            aimAngle = Owner == TerritoryOwner.Red ? 180f : 0f;
            ApplyAim();
            registered = true;
            upgrade.LevelChanged += OnLevelChanged;
            activeTowers.Add(this);
            if (GetComponent<TowerInteractionView>() == null)
                gameObject.AddComponent<TowerInteractionView>();
        }

        private void OnDisable()
        {
            activeTowers.Remove(this);
            if (upgrade != null) upgrade.LevelChanged -= OnLevelChanged;
            registered = false;
            Release();
            ClearLayers();
        }

        private void Update()
        {
            if (!registered || !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) return;
            float previousCooldown = cooldownRemaining;
            cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Time.deltaTime);
            if (previousCooldown > 0f && cooldownRemaining <= 0f)
                GameAudio.PlayTowerCooldownReady(transform.position);
            RefreshRemainingLayers();
        }

        public bool TryOccupy(TerritoryOwner playerOwner)
        {
            if (!BuildingConstruction.IsComplete(this) || !BattleSessionBootstrap.CanControl(gameObject.scene,playerOwner) || !registered || !isActiveAndEnabled || isOccupied || playerOwner == TerritoryOwner.None || playerOwner != Owner)
                return false;
            isOccupied = true;
            ResetInput();
            return true;
        }

        public void Release()
        {
            isOccupied = false;
            ResetInput();
            if (preview != null) preview.gameObject.SetActive(false);
        }

        private void ResetInput() { previousInput = Vector2.zero; holdTime = 0f; }

        public void AdjustAim(Vector2 input, float deltaTime)
        {
            if (BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene)) ApplyAimInput(input,deltaTime);
        }

        internal void PreviewAim(Vector2 input,float deltaTime)
        {
            if (BattleSessionBootstrap.IsReplica(gameObject.scene)) ApplyAimInput(input,deltaTime);
        }

        void ApplyAimInput(Vector2 input,float deltaTime)
        {
            if (!isOccupied || cooldownRemaining > 0f || deltaTime <= 0f || input.sqrMagnitude < 0.001f)
            {
                ResetInput();
                return;
            }
            input.Normalize();
            if (Vector2.Dot(previousInput, input) < 0.999f) holdTime = 0f;
            float t = Mathf.Clamp01(holdTime / Mathf.Max(0.01f, accelerationTime));
            float speed = Mathf.Lerp(fineAimSpeed, Mathf.Max(fineAimSpeed, fastAimSpeed), t*t*(3f-2f*t));
            float target = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;
            float previousAngle = aimAngle;
            aimAngle = Mathf.Repeat(Mathf.MoveTowardsAngle(aimAngle, target, speed * deltaTime), 360f);
            if (!Mathf.Approximately(previousAngle, aimAngle)) GameAudio.PlayAimAdjust(transform.position);
            previousInput = input;
            holdTime += deltaTime;
            ApplyAim();
        }

        private void ApplyAim() => RefreshWorldAim();

        internal void RefreshWorldAim()
        {
            var rotation = Quaternion.Euler(0f, 0f, aimAngle);
            if (turretPivot) turretPivot.rotation = rotation;
            if (dishVisualPivot) dishVisualPivot.rotation = rotation;
            var shieldRotation = Quaternion.Euler(0f, 0f, activeAngle);
            foreach (var layer in layers)
                if (layer) layer.transform.rotation = shieldRotation;
        }

        public bool TryUpgrade(TerritoryOwner playerOwner, GoldEconomy economy)
        {
            return registered && isOccupied && playerOwner == Owner && upgrade.TryUpgrade(playerOwner, economy);
        }

        public bool TryFire(Transform unusedProjectilesRoot)
        {
            if (!CanFire || !EnsureMaterial()) return false;
            ClearLayers();
            layerGeneration++;
            activeAngle = aimAngle;
            int count = MaximumLayers;
            for (int i = 0; i < count; i++) AddLayer(i);
            hasActivatedShield = true;
            RefreshRemainingLayers();
            cooldownRemaining = CooldownDuration = Mathf.Max(.1f, upgrade.CurrentStats.cooldown);
            ResetInput();
            if (preview != null) preview.gameObject.SetActive(false);
            BattleSessionBootstrap.OnlineFor(gameObject.scene)?.ShieldChanged(this);
            GameAudio.PlayShieldDeployed(transform.position);
            Debug.Log($"[Shield] {Owner} Lv.{CurrentLevel} activated: {count} layers, angle {activeAngle:F1}.");
            return true;
        }

        private void RefreshRemainingLayers()
        {
            remainingLayers = 0;
            foreach (var layer in layers)
                if (layer != null && layer.IsIntact) remainingLayers++;
        }

        private void OnLevelChanged(int previousLevel, int newLevel)
        {
            if (!registered || !hasActivatedShield) return;

            RefreshRemainingLayers();

            // A completely broken shield can gain a new layer during
            // its current cooldown, but a spent, ready tower stays idle.
            if (remainingLayers == 0 && cooldownRemaining <= 0f) return;

            int previousCapacity = Mathf.Clamp(previousLevel, 1, 3) + 1;
            int newCapacity = Mathf.Clamp(newLevel, 1, 3) + 1;
            if (newCapacity <= previousCapacity || !EnsureMaterial()) return;

            // Each new capacity slot has its own inner radius. Broken
            // slots are never recreated and the active angle stays locked.
            for (int i = previousCapacity; i < newCapacity; i++) AddLayer(i);
            RefreshRemainingLayers();
            Debug.Log($"[Shield] {Owner} upgraded: {remainingLayers}/{newCapacity} layers, cooldown {cooldownRemaining:F1}s.", this);
        }

        private void AddLayer(int index)
        {
            float radius = Mathf.Max(0.05f, outerRadius - index * SafeSpacing);
            Vector2[] points = CreateArc(radius);
            var obj = new GameObject($"ShieldLayer_{index+1}");
            obj.transform.SetParent(shieldOrigin, false);
            obj.transform.rotation = Quaternion.Euler(0f, 0f, activeAngle);
            var arcSprite = Owner == TerritoryOwner.Red ? redArc : blueArc;
            if (arcSprite && Mathf.Approximately(coverageAngle, 90f))
            {
                // Scale only the sprite. The collider remains at its original world radius.
                var visual = new GameObject("Energy Arc");
                visual.transform.SetParent(obj.transform, false);
                visual.transform.localScale = Vector3.one * (radius / 2f);
                var renderer = visual.AddComponent<SpriteRenderer>();
                renderer.sprite = arcSprite;
                renderer.sortingOrder = sortingOrder;
            }
            else
            {
                AddLine(obj, points, Owner == TerritoryOwner.Red
                    ? new Color(1f, .35f, .32f, 1f)
                    : new Color(.3f, .75f, 1f, 1f));
            }
            var layer = obj.AddComponent<ShieldLayer>();
            layer.Initialize(Owner, points);
            layers.Add(layer);
        }

        // Keep the outer radius identical at all levels and ensure four distinct radii.
        private float SafeSpacing => Mathf.Clamp(layerSpacing, .03f, Mathf.Max(.03f, (outerRadius - .05f) / 3f));

        private Vector2[] CreateArc(float radius)
        {
            int count = Mathf.Clamp(arcSegments, 12, 96);
            Vector2[] points = new Vector2[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float radians = Mathf.Lerp(-coverageAngle * .5f, coverageAngle * .5f, (float)i / count) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius;
            }
            return points;
        }

        private bool EnsureMaterial()
        {
            if (lineMaterial != null || runtimeMaterial != null) return true;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) { Debug.LogError("[Shield] Assign a sprite-compatible Line Material.", this); return false; }
            runtimeMaterial = new Material(shader);
            return true;
        }

        private LineRenderer AddLine(GameObject obj, Vector2[] points, Color color)
        {
            var line = obj.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = lineMaterial != null ? lineMaterial : runtimeMaterial;
            line.startWidth = line.endWidth = lineWidth;
            line.startColor = line.endColor = color;
            line.sortingOrder = sortingOrder;
            line.numCapVertices = 2;
            line.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) line.SetPosition(i, points[i]);
            return line;
        }

        private void LateUpdate()
        {
            var online = BattleSessionBootstrap.OnlineFor(gameObject.scene);
            if (online && !online.IsLocal(Owner) || !registered || !isOccupied || cooldownRemaining > 0f)
            {
                if (preview != null) preview.gameObject.SetActive(false);
                return;
            }
            if (!EnsureMaterial()) return;
            if (preview == null)
            {
                var obj = new GameObject("ShieldAimPreview");
                obj.transform.SetParent(shieldOrigin, false);
                preview = AddLine(obj, CreateArc(outerRadius), new Color(.35f, 1f, .3f, .8f));
                preview.sortingOrder = sortingOrder + 1;
                var arrow = new GameObject("DirectionArrow");
                arrow.transform.SetParent(preview.transform, false);
                float tip = outerRadius - .08f;
                previewArrow = AddLine(arrow, new Vector2[] {
                    new Vector2(.25f, 0f), new Vector2(tip, 0f),
                    new Vector2(tip - .22f, .14f), new Vector2(tip, 0f),
                    new Vector2(tip - .22f, -.14f)
                }, new Color(.35f, 1f, .3f, .8f));
                previewArrow.sortingOrder = sortingOrder + 1;
            }
            preview.transform.rotation = Quaternion.Euler(0f, 0f, aimAngle);
            preview.gameObject.SetActive(true);
        }

        private void ClearLayers()
        {
            foreach (var layer in layers)
            {
                if (layer == null) continue;
                layer.gameObject.SetActive(false);
                Destroy(layer.gameObject);
            }
            layers.Clear();
            remainingLayers = 0;
            hasActivatedShield = false;
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null) Destroy(runtimeMaterial);
        }
    }
}
