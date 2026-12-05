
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
            public bool Contested;

            public PlacementNode(
                Vector2 position,
                bool contested)
            {
                Position = position;
                Contested = contested;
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
        [SerializeField] private float markerSize = 0.28f;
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

        private BuildingSlot carriedSlot;
        private int paidCost;

        private GameObject preview;
        private SpriteRenderer rope;

        private Sprite circleSprite;
        private Sprite crossSprite;
        private Sprite groundSprite;
        private Sprite depositSprite;
        private Sprite ropeSprite;

        private readonly List<Texture2D>
            runtimeTextures = new();

        private readonly List<SpriteRenderer>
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

            if (ship != null) shipTarget = ship.GetComponent<CombatTarget>();

            circleSprite = CreateMarker(0);
            crossSprite = CreateMarker(1);
            groundSprite = CreateMarker(2);
            depositSprite = CreateMarker(3);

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
        [SerializeField, Min(.1f)] float groundNodeVisualScale = 2f;
        [SerializeField, Min(.1f)] float balloonNodeVisualScale = 1.7f;
        [SerializeField, Min(1f)] float capturedNodeVisualScale = 1.27f;
        [SerializeField] Color capturedNodeTint = new(.55f, 1f, .68f);
        readonly System.Collections.Generic.List<SpriteRenderer> carriedRenderers = new();
        PlacementMode renderedNodeType;

        internal Bounds CarryBounds()
        {
            var bounds = new Bounds(zeppelin.position, new Vector3(1.1f, .5f, 0));
            foreach (var visual in carriedRenderers)
                if (visual) bounds.Encapsulate(visual.bounds);
            if (Captured) bounds.Encapsulate(new Bounds(capturedPosition, new Vector3(.86f, .86f, 0)));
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

        private bool CanOperate() =>
            isActiveAndEnabled && BattleSessionBootstrap.CanControl(gameObject.scene,owner) &&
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

            var balloon = prefabRoot.GetComponent<TerritoryBalloonArt>();
            var cannon = prefabRoot.GetComponent<CannonTower>();
            var shield = prefabRoot.GetComponent<ShieldTower>();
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

                child.transform.SetParent(
                    preview.transform, false);

                child.transform.localPosition =
                    prefabRoot.InverseTransformPoint(
                        original.transform.position);

                child.transform.localRotation =
                    Quaternion.Inverse(prefabRoot.rotation) *
                    original.transform.rotation;

                child.transform.localScale =
                    original.transform.lossyScale;

                SpriteRenderer visual =
                    child.AddComponent<SpriteRenderer>();

                carriedRenderers.Add(visual);
                visual.sprite = balloon ? balloon.CarrySprite(original, owner) :
                    cannon ? cannon.CarrySprite(original, owner) :
                    shield ? shield.CarrySprite(original, owner) : original.sprite;
                visual.color = TeamColorVisual.Resolve(original, OwnerColor);
                visual.sharedMaterial = original.sharedMaterial;
                visual.flipX = original.flipX;
                visual.flipY = original.flipY;
                visual.sortingLayerID = original.sortingLayerID;
                visual.sortingOrder = 14 + (original.sortingOrder - lowestSortingOrder);
            }

            preview.transform.position =
                zeppelin.position +
                Vector3.down * carryDistance;

            preview.transform.localScale =
                Vector3.one * carryScale;

            GameObject ropeObject =
                new GameObject("CarryRope");

            ropeObject.transform.SetParent(
                transform, false);

            rope =
                ropeObject.AddComponent<SpriteRenderer>();

            rope.sprite = ropeSprite;
            rope.color = new Color32(105, 83, 53, 255);
            rope.sortingOrder = 13;
        }

        private void RefreshNodes()
        {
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

            float ppu = TerrainMask.PixelsPerUnit;

            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain))
                    continue;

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
                        TerrainMask.Width - 1,
                        Mathf.CeilToInt(
                            (x + slot.halfSize.x -
                            origin.x) * ppu - Epsilon) - 1);

                    if (firstX > lastX)
                        continue;

                    bool aboveSolid = false;

                    for (int row = TerrainMask.Height - 1;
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

                            Vector2 point = new Vector2(
                                x,
                                surfaceY + slot.halfSize.y);

                            TryAddNode(slot, point);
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
                if (deposit == null ||
                    deposit.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                Vector2 p = deposit.Position;
                if (matchSlots != null && !territorySystem.CanBuildInTerritory(owner, p)) continue;

                bool found = false;
                float bestY = float.NegativeInfinity;

                foreach (var terrain in terrains)
                {
                    if (!ValidTerrain(terrain))
                        continue;

                    if (!TerrainLandingUtility.TryFindFloor(
                        terrain,
                        p.x - slot.halfSize.x,
                        p.x + slot.halfSize.x,
                        p.y + 0.15f,
                        p.y - 0.5f,
                        out var hit))
                    {
                        continue;
                    }

                    if (!found || hit.WorldY > bestY)
                    {
                        found = true;
                        bestY = hit.WorldY;
                    }
                }

                if (found)
                {
                    TryAddNode(
                        slot,
                        new Vector2(
                            p.x,
                            bestY + slot.halfSize.y));
                }
            }
        }

        private void TryAddNode(
            BuildingSlot slot,
            Vector2 point)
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

            if (OverlapsTerrain(point, slot.halfSize))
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

                if (building.Overlaps(
                    point, slot.halfSize))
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
                new PlacementNode(point, contested));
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
            float ppu = TerrainMask.PixelsPerUnit;

            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain))
                    continue;

                Vector2 p =
                    terrain.transform.InverseTransformPoint(
                        point);

                int minX = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (p.x - halfSize.x + Epsilon) * ppu));

                int maxX = Mathf.Min(
                    TerrainMask.Width - 1,
                    Mathf.CeilToInt(
                        (p.x + halfSize.x - Epsilon) * ppu) - 1);

                int minY = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (p.y - halfSize.y + Epsilon) * ppu));

                int maxY = Mathf.Min(
                    TerrainMask.Height - 1,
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

            if (!isCarrying || carriedSlot == null)
                return;

            Vector2 z = zeppelin.position;

            Vector2 carryPosition =
                z + Vector2.down * carryDistance;

            float bestScore = float.PositiveInfinity;

            foreach (var node in nodes)
            {
                if (node.Contested)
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
                nodeCaptured = true;
            }
        }

        private void AnimateCarry()
        {
            if (preview == null)
                return;

            Vector3 compactPosition =
                zeppelin.position +
                Vector3.down * carryDistance;

            compactPosition.z = 0f;

            Vector3 target = nodeCaptured
                ? new Vector3(
                    capturedPosition.x,
                    capturedPosition.y, 0f)
                : compactPosition;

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

        private void UpdateRope()
        {
            if (rope == null || preview == null)
                return;

            Vector2 start =
                (Vector2)zeppelin.position +
                Vector2.down * 0.12f;

            Vector2 end =
                (Vector2)preview.transform.position +
                Vector2.up *
                carriedSlot.halfSize.y *
                preview.transform.localScale.y;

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

            // Resolve the actual supporting terrain before committing a
            // ground/deposit placement. Floating balloons need no support.
            DestructibleTerrain supportTerrain = null;
            if (carriedSlot.placementMode != PlacementMode.Floating)
            {
                float footY = position.y - carriedSlot.halfSize.y;
                float bestY = float.NegativeInfinity;

                foreach (var terrain in terrains)
                {
                    if (!ValidTerrain(terrain) || terrain.Topology == null)
                        continue;

                    if (!TerrainLandingUtility.TryFindFloor(
                        terrain,
                        position.x - carriedSlot.halfSize.x,
                        position.x + carriedSlot.halfSize.x,
                        footY + 0.002f, footY - 0.002f,
                        out var hit) ||
                        Mathf.Abs(hit.WorldY - footY) > 0.002f)
                        continue;

                    if (supportTerrain == null || hit.WorldY > bestY)
                    {
                        supportTerrain = terrain;
                        bestY = hit.WorldY;
                    }
                }

                if (supportTerrain == null)
                    return false;

                position.y = bestY + carriedSlot.halfSize.y;
            }

            int id = online ? online.NextBuildingId() : 0;
            var building=CreateBuilding(carriedSlot,position,supportTerrain,paidCost,id);
            if (!building) return false;
            if (online) online.BuildingCreated(this,building,selectedSlot,id);
            Debug.Log($"[Building] {owner} placed {carriedSlot.buildingName}");
            ClearCarry();
            RefreshNodes();
            return true;
        }

        internal GameObject SpawnReplica(int slot, Vector3 position, int id)
        {
            if (!online || online.Host || slot < 0 || slot >= ActiveSlots.Length || !ActiveSlots[slot]?.prefab)
                return null;
            return CreateBuilding(ActiveSlots[slot],position,null,0,id);
        }

        GameObject CreateBuilding(BuildingSlot slot, Vector3 position, DestructibleTerrain supportTerrain, int paid, int id)
        {
            var building = Instantiate(slot.prefab, position, Quaternion.identity, stagingRoot);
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
                    ? actor.InitializeOnlinePlacement(id,supportTerrain,terrains,online.Launch)
                    : supportTerrain ? actor.InitializeLocalPlacement(supportTerrain,terrains) : actor.InitializeFloatingPlacement();
                if (!valid)
                {
                    Destroy(building);
                    return null;
                }
            }
            if (matchSlots != null)
                building.AddComponent<BuildingConstruction>().Initialize(slot,paid,radius,saleRefundRatio);
            building.SetActive(true);
            return building;
        }

        internal void EndMatch()
        {
            ClearCarry();
            foreach (var marker in markers) marker.gameObject.SetActive(false);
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
            rope = null;
            carriedSlot = null;

            paidCost = 0;
            isCarrying = false;
            nodeCaptured = false;
        }

        private void PulseMarkers()
        {
            if (matchSlots == null) return;
            float pulse = .95f + .07f * Mathf.Sin(Time.time * 4f);
            float size = markerSize * (renderedNodeType == PlacementMode.Floating ? balloonNodeVisualScale : groundNodeVisualScale);
            float offset = carriedSlot?.placementMode == PlacementMode.Deposit ? carriedSlot.halfSize.y + .2f : 0;
            foreach (var marker in markers)
            {
                if (!marker.gameObject.activeSelf) break;
                bool captured = Captured && Mathf.Abs(marker.transform.position.x - capturedPosition.x) < .01f &&
                    Mathf.Abs(marker.transform.position.y - capturedPosition.y - offset) < .01f;
                marker.transform.localScale = Vector3.one * size * (captured ? capturedNodeVisualScale : pulse);
                var color = captured ? capturedNodeTint : renderedNodeType == PlacementMode.Deposit ? new Color(1f,.86f,.48f) : new Color(.93f,.98f,1f);
                color.a = captured ? 1f : .84f;
                marker.color = color;
            }
        }

        private void RenderNodes(BuildingSlot slot)
        {
            if (online && !online.IsLocal(owner)) return;
            if (slot != null) renderedNodeType = slot.placementMode;
            int index = 0;

            foreach (var node in nodes)
            {
                if (node.Contested && matchSlots != null) continue;
                if (index >= markers.Count)
                {
                    GameObject obj =
                        new GameObject("PlacementNode");

                    obj.transform.SetParent(
                        transform, false);

                    markers.Add(
                        obj.AddComponent<SpriteRenderer>());
                }

                SpriteRenderer marker = markers[index++];

                marker.gameObject.SetActive(true);

                marker.sprite = node.Contested
                    ? crossSprite
                    : slot.placementMode ==
                        PlacementMode.Floating
                        ? circleSprite
                        : slot.placementMode ==
                            PlacementMode.Deposit
                            ? depositSprite
                            : groundSprite;

                marker.color = node.Contested
                    ? Color.white
                    : slot.placementMode ==
                        PlacementMode.Deposit
                        ? new Color32(255, 224, 100, 255)
                        : new Color32(235, 250, 255, 230);

                Vector2 p = node.Position;

                if (slot.placementMode ==
                    PlacementMode.Deposit)
                {
                    p.y += slot.halfSize.y + 0.2f;
                }

                marker.transform.position =
                    new Vector3(p.x, p.y, 0f);

                marker.transform.localScale =
                    Vector3.one * markerSize;

                marker.sortingOrder = 12;
            }

            for (int i = index;
                 i < markers.Count;
                 i++)
            {
                markers[i].gameObject.SetActive(false);
            }
        }

        private Sprite CreateMarker(int shape)
        {
            const int size = 32;

            Texture2D texture = new Texture2D(
                size, size, TextureFormat.RGBA32, false);

            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx =
                        (x + 0.5f) / size * 2f - 1f;

                    float ny =
                        (y + 0.5f) / size * 2f - 1f;

                    float d = Mathf.Sqrt(nx * nx + ny * ny);

                    bool visible;

                    switch (shape)
                    {
                        case 1:
                            visible =
                                (Mathf.Abs(nx - ny) < 0.23f ||
                                 Mathf.Abs(nx + ny) < 0.23f) &&
                                Mathf.Abs(nx) < 0.85f &&
                                Mathf.Abs(ny) < 0.85f;
                            break;

                        case 2:
                            float box = Mathf.Max(
                                Mathf.Abs(nx),
                                Mathf.Abs(ny));

                            visible = box < .76f && ny > -.28f && (ny < .35f || Mathf.Abs(nx) > .35f || Mathf.Abs(nx) < .14f);
                            visible |= ny < -.35f && ny > -.86f && Mathf.Abs(nx) < (ny + .86f) * .9f;
                            break;

                        case 3:
                            float diamond =
                                Mathf.Abs(nx) + Mathf.Abs(ny);

                            visible = (d < .65f && d > .44f && ny > -.33f) ||
                                (Mathf.Abs(nx) < .095f && ny > -.24f && ny < .64f ||
                                Mathf.Abs(ny - (-.12f + .5f * nx)) < .075f && Mathf.Abs(nx) < .31f ||
                                Mathf.Abs(ny - (.32f + .5f * nx)) < .075f && Mathf.Abs(nx) < .31f) ||
                                (ny < -.38f && ny > -.88f && Mathf.Abs(nx) < (ny + .88f) * .9f);
                            break;

                        default:
                            float envelope = new Vector2(nx, (ny - .22f) * .9f).magnitude;
                            visible = envelope < .61f && envelope > .44f ||
                                ny < -.35f && ny > -.78f && Mathf.Abs(nx) < .2f ||
                                ny < -.13f && ny >= -.35f && Mathf.Abs(Mathf.Abs(nx) - .22f) < .06f;
                            break;
                    }

                    pixels[y * size + x] =
                        new Color32(
                            255, 255, 255,
                            visible ? (byte)255 : (byte)0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            runtimeTextures.Add(texture);

            return Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size);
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

        private void OnDestroy()
        {
            Destroy(circleSprite);
            Destroy(crossSprite);
            Destroy(groundSprite);
            Destroy(depositSprite);
            Destroy(ropeSprite);

            foreach (var texture in runtimeTextures)
                Destroy(texture);
        }
    }
}
