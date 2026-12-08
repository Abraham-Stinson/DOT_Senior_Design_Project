
using System;
using System.Collections.Generic;
using UnityEngine;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Buildings
{
    public sealed class BuildingPlacementController
        : MonoBehaviour
    {
        public enum PlacementMode
        {
            Floating,
            Ground,
            Deposit
        }

        [Serializable]
        public sealed class BuildingSlot
        {
            public string buildingName;
            public GameObject prefab;
            [HideInInspector] public Sprite icon;
            public int cost;
            public PlacementMode placementMode;
            public Vector2 halfSize =
                new Vector2(0.3f, 0.3f);
            public float territoryRadius;
            [Min(.01f)] public float constructionSeconds = 1.5f;
        }

        private struct PlacementNode
        {
            public Vector2 Position;
            public Vector2 VisualAnchor;
            public bool Contested;
            public BuildingGroundPose? GroundPose;
            public GoldDeposit Deposit;
            public Vector2 DepositPosition;

            public PlacementNode(
                Vector2 position,
                Vector2 visualAnchor,
                bool contested,
                BuildingGroundPose? groundPose, GoldDeposit deposit)
            {
                Position = position;
                VisualAnchor = visualAnchor;
                Contested = contested;
                GroundPose = groundPose;
                Deposit = deposit;
                DepositPosition = deposit ? deposit.Position : default;
            }
        }

        [Header("Player References")]
        [SerializeField]
        private TerritoryOwner owner = TerritoryOwner.Blue;

        [SerializeField] private Transform ship;
        [SerializeField] private Transform zeppelin;

        [Header("Systems")]
        [SerializeField] private TerritorySystem territorySystem;
        [SerializeField] private GoldEconomy goldEconomy;
        [SerializeField] private Transform buildingsRoot;

        [Header("Building Slots")]
        [SerializeField]
        private BuildingSlot[] slots =
        {
            new BuildingSlot
            {
                buildingName = "Territory Balloon",
                cost = 20,
                placementMode = PlacementMode.Floating,
                halfSize = new Vector2(0.28f, 0.28f),
                territoryRadius = 2.25f
            },
            new BuildingSlot
            {
                buildingName = "Mining Camp",
                cost = 15,
                placementMode = PlacementMode.Deposit,
                halfSize = new Vector2(0.4f, 0.3f)
            },
            new BuildingSlot
            {
                buildingName = "Cannon Tower",
                cost = 45,
                placementMode = PlacementMode.Ground,
                halfSize = new Vector2(0.3f, 0.45f)
            },
            new BuildingSlot
            {
                buildingName = "Shield Tower",
                cost = 45,
                placementMode = PlacementMode.Ground,
                halfSize = new Vector2(0.3f, 0.45f)
            },
            new BuildingSlot
            {
                buildingName = "Empty"
            }
        };

        [Header("Territory Expansion")]
        [SerializeField, Min(0.1f)] private float normalBuildingTerritoryRadius = 1.5f;
        public bool IsCarrying => isCarrying;
        private int suppressActionFrame = -1;
        public void SuppressActionThisFrame() => suppressActionFrame = Time.frameCount;

        [Header("Purchase")]
        [SerializeField] private float purchaseDistance = 2.3f;

        [Header("Carry and Capture")]
        [SerializeField] private float carryScale = 0.45f;
        [SerializeField] private float carryDistance = 0.45f;
        [SerializeField] private float horizontalCapture = 0.55f;
        [SerializeField] private float maximumReach = 2f;
        [SerializeField] private float animationSpeed = 12f;

        [Header("Node Display")]
        [SerializeField] private Sprite airNodeSprite;
        [SerializeField] private Sprite groundNodeSprite;
        [SerializeField] private Sprite goldNodeSprite;
        [SerializeField] private Sprite invalidNodeSprite;
        [SerializeField] private float goldNodeVisualOffset = .30f;
        [SerializeField] private float refreshInterval = 0.12f;

        [Header("Placement Bounds")]
        [SerializeField]
        private Vector2 minimum =
            new Vector2(-9.6f, -3.1f);

        [SerializeField]
        private Vector2 maximum =
            new Vector2(9.6f, 4.8f);

        [Header("Runtime State")]
        [SerializeField] private int selectedSlot;
        [SerializeField] private bool isCarrying;
        [SerializeField] private bool nodeCaptured;
        [SerializeField] private Vector2 capturedPosition;
        private BuildingGroundPose? capturedGroundPose;
        private GoldDeposit capturedDeposit;

        private BuildingSlot carriedSlot;
        private int paidCost;

        private GameObject preview;
        private SpriteRenderer rope;
        private ClassicPirateArt tenderArt;
        private Vector3 cargoSocket;
        private Transform previewAimPivot;
        private Quaternion previewRestAim, previewWorldAim;
        private SpriteRenderer previewBase;
        private BuildingFootprint previewFootprint;
        private Vector3 previewBasePosition, previewBaseScale;
        private bool previewGrounded;

        private Sprite ropeSprite;

        private struct NodeMarker
        {
            public Transform Anchor;
            public SpriteRenderer Visual;
            public float BaseScale;
            public bool Valid;
            public GoldDeposit Deposit;
            public Vector2 DepositPosition;
        }

        private readonly List<NodeMarker>
            markers = new();

        private readonly List<PlacementNode>
            nodes = new();

        private DestructibleTerrain[] terrains;

        private Transform stagingRoot;
        private CombatTarget shipTarget;
        private float nextRefresh;

        private const float Epsilon = 0.001f;

        private Color OwnerColor =>
            owner == TerritoryOwner.Blue
                ? new Color32(49, 117, 213, 255)
                : new Color32(213, 67, 67, 255);

        private void Start()
        {
            terrains =
                FindObjectsByType<DestructibleTerrain>(
                    FindObjectsSortMode.None);

            if (zeppelin) tenderArt = zeppelin.GetComponent<ClassicPirateArt>();
            if (ship != null) shipTarget = ship.GetComponent<CombatTarget>();

            ropeSprite = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f),
                1f);

            GameObject staging =
                new GameObject("InactiveBuildingStaging");

            staging.transform.SetParent(
                transform, false);

            staging.SetActive(false);
            stagingRoot = staging.transform;
        }

        [SerializeField, Range(0, 1)] float saleRefundRatio = .5f;
        [SerializeField] BuildingCardCatalog cardCatalog;
        internal Transform Ship => ship;
        internal bool NearShip => ship && (shipTarget == null || !shipTarget.Health.IsDead) &&
            Vector2.Distance(ship.position, zeppelin.position) <= purchaseDistance;
        internal bool ShopOpen { get; private set; }
        [SerializeField, Min(1f)] float capturedNodeVisualScale = 1.27f;
        [SerializeField] Color capturedNodeTint = new(.55f, 1f, .68f);
        readonly System.Collections.Generic.List<SpriteRenderer> carriedRenderers = new();

        internal Bounds CarryBounds()
        {
            var bounds = new Bounds(zeppelin.position, new Vector3(1.1f, .5f, 0));
            foreach (var visual in carriedRenderers)
                if (visual) bounds.Encapsulate(visual.bounds);
            if (rope) bounds.Encapsulate(rope.bounds);
            if (tenderArt) bounds.Encapsulate(tenderArt.CargoPoint);
            if (Captured)
            {
                bounds.Encapsulate(new Bounds(capturedPosition, new Vector3(.86f, .86f, 0)));
                foreach (var marker in markers)
                    if (marker.Anchor.gameObject.activeSelf && IsCapturedMarker(marker))
                        bounds.Encapsulate(marker.Visual.bounds);
            }
            return bounds;
        }

        internal bool Captured => isCarrying && nodeCaptured;
        internal int SelectedSlot => selectedSlot;
        internal BuildingSlot GetSlot(int index) => ActiveSlots[index];
        internal BuildingSlot SelectedCard => GetSlot(selectedSlot);
        internal bool CanBuy => SelectedCard?.prefab &&
            (online && !online.Host ? ShopOpen && goldEconomy.GetGold(owner) >= SelectedCard.cost :
                NearShip && goldEconomy.CanAfford(owner, SelectedCard.cost));
        OnlineBattle online;
        internal void BindPilot(OnlineBattle battle, Transform pilot)
        {
            online = battle;
            zeppelin = pilot;
            tenderArt = pilot.GetComponent<ClassicPirateArt>();
        }

        internal void PresentReplica(bool carrying, int slot, bool shop)
        {
            if (!online || online.Host || slot < 0 || slot >= ActiveSlots.Length) return;
            bool changed = shop != ShopOpen || slot != selectedSlot || carrying != isCarrying;
            if (isCarrying && !carrying) ClearCarry();
            selectedSlot = slot;
            if (carrying && !isCarrying && SelectedCard?.prefab)
            {
                carriedSlot = SelectedCard;
                isCarrying = true;
                CreatePreview(carriedSlot.prefab.GetComponentsInChildren<SpriteRenderer>(true));
            }
            ShopOpen = shop;
            if (changed) RefreshNodes();
        }

        internal CannonProjectile FindShotPrefab()
        {
            foreach (var slot in ActiveSlots)
                if (slot?.prefab && slot.prefab.TryGetComponent<CannonTower>(out var tower))
                    return tower.ProjectilePrefab;
            foreach (var slot in slots)
                if (slot?.prefab && slot.prefab.TryGetComponent<CannonTower>(out var tower))
                    return tower.ProjectilePrefab;
            return null;
        }
        internal TerritoryOwner Owner => owner;
        internal void OpenShop(bool open)
        {
            ShopOpen = open;
            RefreshNodes();
        }

        private BuildingSlot[] matchSlots;
        private BuildingSlot[] ActiveSlots => matchSlots ?? slots;

        internal void BindLoadout(BattleLaunchContext context)
        {
            ushort hand = owner == TerritoryOwner.Blue ? context.BlueLoadout : context.RedLoadout;
            matchSlots = new BuildingSlot[BattleCards.SlotCount];
            for (int i = 0; i < matchSlots.Length; i++)
            {
                int card = BattleCards.Card(hand,i);
                if (card >= 0 && card < slots.Length)
                {
                    var definition = cardCatalog ? cardCatalog.Get(card) : null;
                    var authored = slots[card];
                    matchSlots[i] = definition == null ? authored : new BuildingSlot
                    {
                        buildingName = authored.buildingName, prefab = definition.prefab, cost = definition.cost, icon = definition.icon,
                        placementMode = authored.placementMode, halfSize = authored.halfSize,
                        territoryRadius = authored.territoryRadius, constructionSeconds = authored.constructionSeconds
                    };
                }
            }
            selectedSlot = 0;
        }

        private bool shipTransit;

        private bool CanOperate() =>
            !shipTransit && isActiveAndEnabled && BattleSessionBootstrap.CanControl(gameObject.scene,owner) &&
            ship != null && zeppelin != null && territorySystem != null &&
            goldEconomy != null && buildingsRoot != null;

        private void Update()
        {
            if (online && !online.Host)
            {
                if (!zeppelin) return;
                if (Time.time >= nextRefresh) RefreshNodes();
                if (isCarrying) { FindCapturedNode(); AnimateCarry(); }
                PulseMarkers();
                return;
            }
            if (!CanOperate())
                return;

            bool contextInput = matchSlots != null;
            if (!contextInput && !isCarrying) ReadSlotSelection();

            if (Time.time >= nextRefresh)
                RefreshNodes();

            if (isCarrying)
            {
                FindCapturedNode();
                AnimateCarry();

                if (!contextInput && CancelPressed())
                {
                    CancelPurchase();
                    return;
                }
            }

            PulseMarkers();
            if (contextInput || suppressActionFrame == Time.frameCount || !ActionPressed())
                return;

            if (isCarrying)
                TryPlaceBuilding();
            else
                TryPurchaseBuilding();
        }

        public void SelectSlot(int index)
        {
            if (isCarrying ||
                index < 0 ||
                index >= ActiveSlots.Length)
            {
                return;
            }

            selectedSlot = index;

            if (ShopOpen) RefreshNodes();
        }

        public bool TryPurchaseBuilding()
        {
            if (!CanOperate() || isCarrying || online && !ShopOpen)
                return false;

            if (selectedSlot < 0 ||
                selectedSlot >= ActiveSlots.Length)
            {
                return false;
            }

            BuildingSlot slot = ActiveSlots[selectedSlot];

            if (slot == null || slot.prefab == null)
                return false;

            if (Vector2.Distance(
                ship.position,
                zeppelin.position) > purchaseDistance)
            {
                return false;
            }

            if (slot.territoryRadius > 0f &&
                slot.prefab.GetComponent<TerritorySource>()
                    == null)
            {
                return false;
            }

            var visuals =
                slot.prefab.GetComponentsInChildren
                    <SpriteRenderer>(true);

            bool hasVisual = false;

            foreach (var visual in visuals)
            {
                if (visual.sprite != null)
                    hasVisual = true;
            }

            if (!hasVisual)
                return false;

            if (!goldEconomy.TrySpendGold(
                owner, slot.cost))
            {
                Debug.Log("[Building] Not enough gold.");
                return false;
            }

            carriedSlot = slot;
            paidCost = slot.cost;
            isCarrying = true;

            CreatePreview(visuals);

            RefreshNodes();
            FindCapturedNode();

            return true;
        }

        private void CreatePreview(
            SpriteRenderer[] visuals)
        {
            preview = new GameObject(
                owner + "_Carried_" +
                carriedSlot.buildingName);

            preview.transform.SetParent(
                transform, false);

            Transform prefabRoot =
                carriedSlot.prefab.transform;

            var teamArt = prefabRoot.GetComponent<TeamBuildingArt>();
            var cannon = prefabRoot.GetComponent<CannonTower>();
            var shield = prefabRoot.GetComponent<ShieldTower>();
            var aiming = cannon ? cannon.PreviewPivot : shield ? shield.PreviewPivot : null;
            if (aiming)
            {
                previewAimPivot = new GameObject("Preview tower pivot").transform;
                previewAimPivot.SetParent(preview.transform, false);
                previewAimPivot.localPosition = prefabRoot.InverseTransformPoint(aiming.position);
                previewAimPivot.localRotation = previewRestAim = Quaternion.Inverse(prefabRoot.rotation) * aiming.rotation;
                previewWorldAim = Quaternion.Euler(0f, 0f, cannon ? cannon.InitialAim(owner) :
                    owner == TerritoryOwner.Red ? 180f : 0f);
            }
            previewFootprint = prefabRoot.GetComponent<BuildingFootprint>();
            var socket = prefabRoot.Find("CargoSocket");
            cargoSocket = socket ? socket.localPosition : Vector3.up * carriedSlot.halfSize.y;
            int lowestSortingOrder = int.MaxValue;
            foreach (var original in visuals)
            {
                if (original.enabled && original.sprite != null)
                    lowestSortingOrder = Mathf.Min(lowestSortingOrder, original.sortingOrder);
            }

            foreach (var original in visuals)
            {
                if (!original.enabled || original.sprite == null)
                    continue;

                GameObject child =
                    new GameObject("Visual");

                bool aimed = aiming && original.transform.IsChildOf(aiming);
                Transform sourceParent = aimed ? aiming : prefabRoot;
                child.transform.SetParent(aimed ? previewAimPivot : preview.transform, false);
                child.transform.localPosition = sourceParent.InverseTransformPoint(original.transform.position);
                child.transform.localRotation = Quaternion.Inverse(sourceParent.rotation) * original.transform.rotation;

                child.transform.localScale =
                    original.transform.lossyScale;

                SpriteRenderer visual =
                    child.AddComponent<SpriteRenderer>();

                carriedRenderers.Add(visual);
                visual.sprite = teamArt ? teamArt.CarrySprite(original, owner) :
                    cannon ? cannon.CarrySprite(original, owner) :
                    shield ? shield.CarrySprite(original, owner) : original.sprite;
                visual.color = TeamColorVisual.Resolve(original, OwnerColor);
                visual.sharedMaterial = original.sharedMaterial;
                visual.flipX = original.flipX;
                visual.flipY = original.flipY;
                visual.sortingLayerID = original.sortingLayerID;
                visual.sortingOrder = 14 + (original.sortingOrder - lowestSortingOrder);
                if (previewFootprint && original == previewFootprint.GroundBaseVisual)
                {
                    previewBase = visual;
                    previewBaseScale = child.transform.localScale;
                    previewBasePosition = child.transform.localPosition;
                }
            }

            preview.transform.position = SuspendedPosition(carryScale);
            preview.transform.localScale = Vector3.one * carryScale;

            GameObject ropeObject =
                new GameObject("CarryRope");

            ropeObject.transform.SetParent(
                transform, false);

            rope =
                ropeObject.AddComponent<SpriteRenderer>();

            rope.sprite = ropeSprite;
            rope.color = new Color32(105, 83, 53, 255);
            rope.sortingOrder = 13;
            UpdateRope();
        }

        private void RefreshNodes()
        {
            if (shipTransit) return;

            nextRefresh =
                Time.time + refreshInterval;

            nodes.Clear();

            BuildingSlot slot = carriedSlot;

            // Available gold deposits can also be
            // displayed when the zeppelin is empty.
            if (ShopOpen && !isCarrying) slot = SelectedCard;
            else if (!isCarrying)
            {
                slot = null;

                foreach (var item in ActiveSlots)
                {
                    if (item != null &&
                        item.placementMode ==
                            PlacementMode.Deposit)
                    {
                        slot = item;
                        break;
                    }
                }
            }

            if (slot == null)
            {
                RenderNodes(null);
                return;
            }

            switch (slot.placementMode)
            {
                case PlacementMode.Floating:
                    CollectFloatingNodes(slot);
                    break;

                case PlacementMode.Ground:
                    CollectGroundNodes(slot);
                    break;

                case PlacementMode.Deposit:
                    CollectDepositNodes(slot);
                    break;
            }

            RenderNodes(slot);
        }

        private void CollectFloatingNodes(
            BuildingSlot slot)
        {
            float spacing = territorySystem.GridSpacing;
            Vector2 origin = territorySystem.GridOrigin;

            int minX = Mathf.CeilToInt(
                (minimum.x - origin.x) / spacing);

            int maxX = Mathf.FloorToInt(
                (maximum.x - origin.x) / spacing);

            int minY = Mathf.CeilToInt(
                (minimum.y - origin.y) / spacing);

            int maxY = Mathf.FloorToInt(
                (maximum.y - origin.y) / spacing);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 point = origin +
                        new Vector2(
                            x * spacing,
                            y * spacing);

                    TryAddNode(slot, point);
                }
            }
        }

        private void CollectGroundNodes(
            BuildingSlot slot)
        {
            float spacing = territorySystem.GridSpacing;
            float originX = territorySystem.GridOrigin.x;

            int minX = Mathf.CeilToInt(
                (minimum.x - originX) / spacing);

            int maxX = Mathf.FloorToInt(
                (maximum.x - originX) / spacing);

            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain))
                    continue;

                float ppu = terrain.Mask.Resolution;
                Vector3 origin = terrain.transform.position;

                for (int i = minX; i <= maxX; i++)
                {
                    float x = originX + i * spacing;

                    int firstX = Mathf.Max(
                        0,
                        Mathf.FloorToInt(
                            (x - slot.halfSize.x -
                            origin.x) * ppu + Epsilon));

                    int lastX = Mathf.Min(
                        terrain.Mask.PixelWidth - 1,
                        Mathf.CeilToInt(
                            (x + slot.halfSize.x -
                            origin.x) * ppu - Epsilon) - 1);

                    if (firstX > lastX)
                        continue;

                    bool aboveSolid = false;

                    for (int row = terrain.Mask.PixelHeight - 1;
                         row >= 0;
                         row--)
                    {
                        bool solid = false;

                        for (int px = firstX;
                             px <= lastX;
                             px++)
                        {
                            if (terrain.Mask.IsSolid(px, row))
                            {
                                solid = true;
                                break;
                            }
                        }

                        if (solid && !aboveSolid)
                        {
                            float surfaceY =
                                origin.y + (row + 1) / ppu;

                            AddGroundNode(slot, terrain, x, surfaceY);
                        }

                        aboveSolid = solid;
                    }
                }
            }
        }

        private void CollectDepositNodes(
            BuildingSlot slot)
        {
            foreach (var deposit in
                     GoldDeposit.ActiveDeposits)
            {
                if (deposit == null || !deposit.IsAvailable ||
                    deposit.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                Vector2 p = deposit.Position;
                if (matchSlots != null && !territorySystem.CanBuildInTerritory(owner, p)) continue;

                SurfaceResult best = default;
                var query = new SurfaceQuery(p + Vector2.up * .15f, 0f, .65f);
                foreach (var terrain in terrains)
                {
                    if (!ValidTerrain(terrain)) continue;
                    var surface = DynamicSurfaceSolver.FindBelow(terrain, query);
                    if (surface.Found && (!best.Found || surface.Contact.y > best.Contact.y ||
                        (surface.Contact.y == best.Contact.y && surface.TerrainId < best.TerrainId)))
                        best = surface;
                }

                if (best.Found) AddGroundNode(slot, best.Terrain, p.x, best.Contact.y, best, deposit);
                else TryAddNode(slot, p + Vector2.up * slot.halfSize.y, p, invalidGround: true, resource: deposit);
            }
        }

        private void AddGroundNode(BuildingSlot slot, DestructibleTerrain terrain, float x, float surfaceY,
            SurfaceResult deposit = default, GoldDeposit resource = null)
        {
            var visual = new Vector2(x, surfaceY);
            var position = visual + Vector2.up * slot.halfSize.y;
            var settings = slot.prefab.GetComponent<BuildingFootprint>();
            float top = surfaceY + (deposit.Found ? slot.halfSize.x + .002f : .002f);
            if (settings && BuildingGroundPose.TrySolve(terrain, x, top, surfaceY - 1f,
                    slot.halfSize, settings, out var pose) &&
                (!deposit.Found || pose.Surface.ComponentId == deposit.ComponentId) &&
                FitsOtherTerrain(pose, slot.halfSize, settings.GroundContactTolerance))
                TryAddNode(slot, pose.Position, pose.Anchor, pose, resource: resource);
            else
                TryAddNode(slot, position, visual, invalidGround: true, resource: resource);
        }

        private bool FitsOtherTerrain(BuildingGroundPose pose, Vector2 halfSize, float tolerance)
        {
            foreach (var terrain in terrains)
                if (ValidTerrain(terrain) && terrain != pose.Surface.Terrain &&
                    !pose.HasClearance(terrain, halfSize, tolerance))
                    return false;
            return true;
        }

        private void TryAddNode(
            BuildingSlot slot,
            Vector2 point,
            Vector2? visualAnchor = null,
            BuildingGroundPose? pose = null,
            bool invalidGround = false, GoldDeposit resource = null)
        {
            if (point.x < minimum.x ||
                point.x > maximum.x ||
                point.y < minimum.y ||
                point.y > maximum.y)
            {
                return;
            }

            TerritoryCoverage coverage =
                territorySystem.GetCoverage(point);

            bool contested =
                coverage == TerritoryCoverage.Contested;

            if (contested && !isCarrying)
                return;

            if (!contested &&
                !territorySystem.CanBuildInTerritory(
                    owner, point))
            {
                return;
            }

            if (slot.placementMode == PlacementMode.Floating && OverlapsTerrain(point, slot.halfSize))
                return;

            foreach (var building in
                     BuildingFootprint.ActiveBuildings)
            {
                if (building == null ||
                    building.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                if (building.Overlaps(point, slot.halfSize, pose?.Rotation ?? Quaternion.identity))
                {
                    return;
                }
            }

            // Floating buildings cannot occupy
            // an existing territory source.
            if (slot.placementMode ==
                PlacementMode.Floating)
            {
                foreach (var source in
                         TerritorySource.ActiveSources)
                {
                    if (!territorySystem
                        .IsRelevantSource(source))
                    {
                        continue;
                    }

                    // Ground structures already have footprint collision checks.
                    if (source.GetComponent<BuildingActor>() != null)
                        continue;

                    if (Vector2.Distance(
                        source.Center, point) < 0.6f)
                    {
                        return;
                    }
                }
            }

            // The sail, mast and HP bar are presentation. Only the hull blocks placement.
            if (shipTarget != null && shipTarget.OverlapsPlacement(point, slot.halfSize))
                return;

            nodes.Add(
                new PlacementNode(point, visualAnchor ?? point, contested || invalidGround, pose, resource));
        }

        private bool ValidTerrain(
            DestructibleTerrain terrain)
        {
            return terrain != null &&
                terrain.isActiveAndEnabled &&
                terrain.Mask != null &&
                terrain.gameObject.scene ==
                    gameObject.scene;
        }

        private bool OverlapsTerrain(
            Vector2 point,
            Vector2 halfSize)
        {
            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain))
                    continue;

                float ppu = terrain.Mask.Resolution;
                Vector2 p =
                    terrain.transform.InverseTransformPoint(
                        point);

                int minX = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (p.x - halfSize.x + Epsilon) * ppu));

                int maxX = Mathf.Min(
                    terrain.Mask.PixelWidth - 1,
                    Mathf.CeilToInt(
                        (p.x + halfSize.x - Epsilon) * ppu) - 1);

                int minY = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (p.y - halfSize.y + Epsilon) * ppu));

                int maxY = Mathf.Min(
                    terrain.Mask.PixelHeight - 1,
                    Mathf.CeilToInt(
                        (p.y + halfSize.y - Epsilon) * ppu) - 1);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (terrain.Mask.IsSolid(x, y))
                            return true;
                    }
                }
            }

            return false;
        }

        private void FindCapturedNode()
        {
            nodeCaptured = false;
            capturedGroundPose = null;
            capturedDeposit = null;

            if (!isCarrying || carriedSlot == null)
                return;

            Vector2 z = zeppelin.position;

            Vector2 carryPosition =
                z + Vector2.down * carryDistance;

            float bestScore = float.PositiveInfinity;

            foreach (var node in nodes)
            {
                if (node.Contested || node.Deposit && !SameAvailableDeposit(node.Deposit, node.DepositPosition))
                    continue;

                Vector2 p = node.Position;

                float horizontal =
                    Mathf.Abs(p.x - z.x);

                float vertical =
                    z.y - (p.y + carriedSlot.halfSize.y);

                if (horizontal > horizontalCapture ||
                    vertical < 0.1f ||
                    vertical > maximumReach)
                {
                    continue;
                }

                float score =
                    (p - carryPosition).sqrMagnitude;

                if (score >= bestScore)
                    continue;

                bestScore = score;
                capturedPosition = p;
                capturedGroundPose = node.GroundPose;
                capturedDeposit = node.Deposit;
                nodeCaptured = true;
            }
        }

        private void AnimateCarry()
        {
            if (preview == null)
                return;

            if (nodeCaptured && capturedGroundPose.HasValue)
            {
                var pose = capturedGroundPose.Value;
                preview.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
                preview.transform.localScale = Vector3.one;
                ShowGroundedPreview(true);
                UpdateRope();
                return;
            }

            preview.transform.rotation = Quaternion.identity;
            ShowGroundedPreview(false);
            Vector3 target = nodeCaptured
                ? new Vector3(
                    capturedPosition.x,
                    capturedPosition.y, 0f)
                : SuspendedPosition(carryScale);

            float scale = nodeCaptured
                ? 1f
                : carryScale;

            float t = 1f -
                Mathf.Exp(
                    -animationSpeed * Time.deltaTime);

            preview.transform.position =
                Vector3.Lerp(
                    preview.transform.position,
                    target, t);

            preview.transform.localScale =
                Vector3.Lerp(
                    preview.transform.localScale,
                    Vector3.one * scale, t);

            UpdateRope();
        }

        private void ShowGroundedPreview(bool grounded)
        {
            if (previewAimPivot)
            {
                if (grounded) previewAimPivot.rotation = previewWorldAim;
                else previewAimPivot.localRotation = previewRestAim;
            }
            if (previewGrounded == grounded) return;
            previewGrounded = grounded;
            if (!previewBase) return;
            if (grounded) previewFootprint.EmbedBase(previewBase);
            else
            {
                previewBase.transform.localPosition = previewBasePosition;
                previewBase.transform.localScale = previewBaseScale;
            }
        }

        internal void SetShipTransit(bool active)
        {
            if (shipTransit == active) return;
            shipTransit = active;
            if (active)
            {
                nodeCaptured = false;
                foreach (var marker in markers) marker.Anchor.gameObject.SetActive(false);
            }
            if (preview)
            {
                if (!active)
                {
                    preview.transform.position = SuspendedPosition(carryScale);
                    preview.transform.rotation = Quaternion.identity;
                    preview.transform.localScale = Vector3.one * carryScale;
                    ShowGroundedPreview(false);
                    UpdateRope();
                }
                preview.SetActive(!active);
                rope.gameObject.SetActive(!active);
            }
            if (!active && CanOperate()) RefreshNodes();
        }

        private Vector3 CargoPoint =>
            tenderArt ? tenderArt.CargoPoint : zeppelin.position + Vector3.down * .12f;

        private Vector3 SuspendedPosition(float scale)
        {
            if (!tenderArt) return zeppelin.position + Vector3.down * carryDistance;
            return CargoPoint + Vector3.down * Mathf.Lerp(.09f,.135f,Mathf.InverseLerp(carryScale,1f,scale)) -
                cargoSocket * scale;
        }

        private void UpdateRope()
        {
            if (rope == null || preview == null)
                return;

            Vector2 start = CargoPoint;
            Vector2 end = preview.transform.TransformPoint(cargoSocket);

            Vector2 delta = end - start;
            Vector2 center = (start + end) * 0.5f;

            rope.transform.position =
                new Vector3(center.x, center.y, 0f);

            rope.transform.rotation =
                Quaternion.Euler(
                    0f, 0f,
                    Mathf.Atan2(delta.y, delta.x) *
                    Mathf.Rad2Deg - 90f);

            rope.transform.localScale =
                new Vector3(
                    0.035f, delta.magnitude, 1f);
        }

        public bool TryPlaceBuilding()
        {
            if (!CanOperate() || !isCarrying)
                return false;

            // Validate against the current terrain,
            // not an old cached node.
            RefreshNodes();
            FindCapturedNode();

            if (!nodeCaptured)
                return false;

            Vector3 position = new Vector3(
                capturedPosition.x,
                capturedPosition.y, 0f);

            var pose = capturedGroundPose;
            if (carriedSlot.placementMode != PlacementMode.Floating && !pose.HasValue)
                return false;

            int id = online ? online.NextBuildingId() : 0;
            var building = CreateBuilding(carriedSlot, position, pose?.Rotation ?? Quaternion.identity,
                pose, paidCost, id, capturedDeposit);
            if (!building) return false;
            if (online) online.BuildingCreated(this,building,selectedSlot,id);
            Debug.Log($"[Building] {owner} placed {carriedSlot.buildingName}");
            ClearCarry();
            RefreshNodes();
            return true;
        }

        internal GameObject SpawnReplica(int slot, Vector3 position, Quaternion rotation, int id, GoldDeposit deposit)
        {
            if (!online || online.Host || slot < 0 || slot >= ActiveSlots.Length || !ActiveSlots[slot]?.prefab)
                return null;
            return CreateBuilding(ActiveSlots[slot], position, rotation, null, 0, id, deposit);
        }

        GameObject CreateBuilding(BuildingSlot slot, Vector3 position, Quaternion rotation,
            BuildingGroundPose? pose, int paid, int id, GoldDeposit deposit)
        {
            var building = Instantiate(slot.prefab, position, rotation, stagingRoot);
            var supportTerrain = pose?.Surface.Terrain;
            building.name = owner + "_" + slot.buildingName;
            float radius = slot.placementMode == PlacementMode.Floating ? slot.territoryRadius :
                slot.territoryRadius > 0f ? slot.territoryRadius : normalBuildingTerritoryRadius;
            if (!building.TryGetComponent<TerritorySource>(out var source) && radius > 0f)
                source = building.AddComponent<TerritorySource>();
            if (source)
            {
                source.Configure(owner,radius);
                source.enabled = radius > 0f;
            }
            if (!building.TryGetComponent<BuildingFootprint>(out var footprint)) footprint = building.AddComponent<BuildingFootprint>();
            footprint.Configure(owner,slot.halfSize);
            foreach (var visual in building.GetComponentsInChildren<SpriteRenderer>(true))
                visual.color = TeamColorVisual.Resolve(visual, OwnerColor);

            building.SetActive(false);
            building.transform.SetParent(buildingsRoot,true);
            if (online || supportTerrain || matchSlots != null)
            {
                var actor = building.GetComponent<BuildingActor>() ?? building.AddComponent<BuildingActor>();
                bool valid = online
                    ? actor.InitializeOnlinePlacement(id, supportTerrain, terrains, online.Launch, pose)
                    : supportTerrain ? actor.InitializeGroundPlacement(supportTerrain, terrains, pose) : actor.InitializeFloatingPlacement();
                if (!valid)
                {
                    Destroy(building);
                    return null;
                }
            }
            if (slot.placementMode != PlacementMode.Floating && building.TryGetComponent<BuildingFootprint>(out var groundArt))
                groundArt.EmbedBase(groundArt.GroundBaseVisual);
            if (slot.placementMode == PlacementMode.Deposit &&
                (!building.TryGetComponent<MiningCamp>(out var camp) || !camp.BindDeposit(deposit, online && !online.Host)))
            {
                Destroy(building);
                return null;
            }
            if (matchSlots != null)
                building.AddComponent<BuildingConstruction>().Initialize(slot,paid,radius,saleRefundRatio);
            building.SetActive(true);
            return building;
        }

        internal void EndMatch()
        {
            ClearCarry();
            foreach (var marker in markers) marker.Anchor.gameObject.SetActive(false);
            enabled = false;
        }

        public void CancelPurchase()
        {
            if (!isCarrying || !CanOperate())
                return;

            goldEconomy.AddGold(
                owner, paidCost);

            ClearCarry();
            RefreshNodes();
        }

        private void ClearCarry()
        {
            carriedRenderers.Clear();
            if (preview != null)
                Destroy(preview);

            if (rope != null)
                Destroy(rope.gameObject);

            preview = null;
            previewAimPivot = null;
            previewBase = null;
            previewFootprint = null;
            previewGrounded = false;
            rope = null;
            carriedSlot = null;

            paidCost = 0;
            isCarrying = false;
            nodeCaptured = false;
        }

        private bool IsCapturedMarker(NodeMarker marker) =>
            marker.Valid && Captured &&
            Mathf.Abs(marker.Anchor.position.x - capturedPosition.x) < .01f &&
            Mathf.Abs(marker.Anchor.position.y - capturedPosition.y) < .01f;

        private static bool SameAvailableDeposit(GoldDeposit deposit, Vector2 position) =>
            deposit.IsAvailable && deposit.Position.Equals(position);

        private void PulseMarkers()
        {
            if (matchSlots == null) return;

            float pulse = .95f + .07f * Mathf.Sin(Time.time * 4f);
            foreach (var marker in markers)
            {
                if (!marker.Anchor.gameObject.activeSelf) break;
                marker.Visual.enabled = !marker.Deposit || SameAvailableDeposit(marker.Deposit, marker.DepositPosition);

                bool captured = IsCapturedMarker(marker);
                marker.Visual.transform.localScale = Vector3.one *
                    (marker.BaseScale * (captured ? capturedNodeVisualScale : pulse));
                marker.Visual.color = captured ? capturedNodeTint : new Color(1f, 1f, 1f, .84f);
            }
        }

        private void RenderNodes(BuildingSlot slot)
        {
            if (online && !online.IsLocal(owner)) return;

            int index = 0;
            foreach (var node in nodes)
            {
                if (index >= markers.Count)
                {
                    var anchor = new GameObject("PlacementNode").transform;
                    anchor.SetParent(transform, false);

                    var visual = new GameObject("Visual").AddComponent<SpriteRenderer>();
                    visual.transform.SetParent(anchor, false);
                    visual.sortingOrder = 12;
                    markers.Add(new NodeMarker { Anchor = anchor, Visual = visual });
                }

                bool air = slot.placementMode == PlacementMode.Floating;
                bool gold = slot.placementMode == PlacementMode.Deposit;
                var marker = markers[index];
                marker.Valid = !node.Contested;
                marker.Deposit = node.Deposit;
                marker.DepositPosition = node.DepositPosition;
                marker.BaseScale = air ? (marker.Valid ? .476f / .475f : .85f) : 1f;
                markers[index++] = marker;

                marker.Anchor.position = node.Position;
                marker.Anchor.rotation = node.GroundPose?.Rotation ?? Quaternion.identity;
                marker.Visual.sprite = marker.Valid
                    ? (air ? airNodeSprite : gold ? goldNodeSprite : groundNodeSprite)
                    : invalidNodeSprite;
                float offsetY = (gold ? goldNodeVisualOffset : 0f) + (!marker.Valid && !air ? .25f : 0f);
                marker.Visual.transform.position = (Vector3)node.VisualAnchor + Vector3.up * offsetY;
                marker.Visual.transform.localScale = Vector3.one * marker.BaseScale;
                marker.Visual.color = Color.white;
                marker.Visual.enabled = true;
                marker.Anchor.gameObject.SetActive(true);
            }

            for (int i = index; i < markers.Count; i++)
                markers[i].Anchor.gameObject.SetActive(false);
        }

        private void ReadSlotSelection()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            if (k == null)
                return;

            if (owner == TerritoryOwner.Blue)
            {
                if (k.digit1Key.wasPressedThisFrame)
                    SelectSlot(0);
                else if (k.digit2Key.wasPressedThisFrame)
                    SelectSlot(1);
                else if (k.digit3Key.wasPressedThisFrame)
                    SelectSlot(2);
                else if (k.digit4Key.wasPressedThisFrame)
                    SelectSlot(3);
                else if (k.digit5Key.wasPressedThisFrame)
                    SelectSlot(4);
            }
            else
            {
                if (k.numpad1Key.wasPressedThisFrame)
                    SelectSlot(0);
                else if (k.numpad2Key.wasPressedThisFrame)
                    SelectSlot(1);
                else if (k.numpad3Key.wasPressedThisFrame)
                    SelectSlot(2);
                else if (k.numpad4Key.wasPressedThisFrame)
                    SelectSlot(3);
                else if (k.numpad5Key.wasPressedThisFrame)
                    SelectSlot(4);
            }

#elif ENABLE_LEGACY_INPUT_MANAGER
            KeyCode first =
                owner == TerritoryOwner.Blue
                ? KeyCode.Alpha1
                : KeyCode.Keypad1;

            for (int i = 0; i < 5; i++)
            {
                if (Input.GetKeyDown(
                    (KeyCode)((int)first + i)))
                {
                    SelectSlot(i);
                }
            }
#endif
        }

        private bool ActionPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            if (k == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? k.spaceKey.wasPressedThisFrame
                : k.enterKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
            return owner == TerritoryOwner.Blue
                ? Input.GetKeyDown(KeyCode.Space)
                : Input.GetKeyDown(KeyCode.Return);
#else
            return false;
#endif
        }

        private bool CancelPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard k = Keyboard.current;

            if (k == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? k.xKey.wasPressedThisFrame
                : k.backspaceKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER
            return owner == TerritoryOwner.Blue
                ? Input.GetKeyDown(KeyCode.X)
                : Input.GetKeyDown(KeyCode.Backspace);
#else
            return false;
#endif
        }

        private void OnDestroy() => Destroy(ropeSprite);
    }
}
