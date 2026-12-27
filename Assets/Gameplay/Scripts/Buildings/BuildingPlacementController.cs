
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
            internal BuildingCardCatalog.Card Definition;
        }

        private struct PlacementNode
        {
            public Vector2 Position;
            public Vector2 VisualAnchor;
            public bool Contested;
            public BuildingGroundPose? GroundPose;
            public GoldDeposit Deposit;
            public DestructibleTerrain DepositTerrain;
            public Vector2 DepositPosition;
            public (int terrain, int component, int revision) DepositSupport;

            public PlacementNode(
                Vector2 position,
                Vector2 visualAnchor,
                bool contested,
                BuildingGroundPose? groundPose, GoldDeposit deposit, DestructibleTerrain depositTerrain)
            {
                Position = position;
                VisualAnchor = visualAnchor;
                Contested = contested;
                GroundPose = groundPose;
                Deposit = deposit;
                DepositTerrain = depositTerrain;
                DepositPosition = deposit ? deposit.Position : default;
                DepositSupport = deposit ? DepositSupportOf(deposit) : default;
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
        private uint carryGeneration;
        internal uint CarryGeneration => carryGeneration;
        internal float PurchaseDistance => purchaseDistance;
        internal GoldEconomy Economy => goldEconomy;
        internal bool OwnsPlacementPoint(Vector2 point) => territorySystem.CanBuildInTerritory(owner, point);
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
        private SpriteRenderer previewFoundation;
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
            public DestructibleTerrain DepositTerrain;
            public Vector2 DepositPosition;
            public (int terrain, int component, int revision) DepositSupport;
        }

        private readonly List<NodeMarker>
            markers = new();

        private readonly List<PlacementNode>
            nodes = new();

        private DestructibleTerrain[] terrains;
        private SeaLevel sea;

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
            sea = SeaLevel.FindIn(gameObject.scene);
            terrains =
                FindObjectsByType<DestructibleTerrain>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var terrain in terrains)
                if (terrain.gameObject.scene == gameObject.scene) terrain.TerrainChanged += OnTerrainChanged;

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

        internal Bounds PilotBounds() => new(zeppelin.position + Vector3.up * .06f, new Vector3(1.15f, .78f, 0));

        internal Bounds CargoBounds()
        {
            Bounds bounds = new(preview ? preview.transform.position : zeppelin.position, Vector3.zero);
            bool found = false;
            foreach (var visual in carriedRenderers)
            {
                if (!visual || !visual.enabled || !visual.gameObject.activeInHierarchy) continue;
                if (found) bounds.Encapsulate(visual.bounds);
                else bounds = visual.bounds;
                found = true;
            }
            return bounds;
        }

        internal Bounds CarryBounds()
        {
            var bounds = PilotBounds();
            bounds.Encapsulate(CargoBounds());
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

        internal bool Captured => isCarrying && nodeCaptured &&
            (!capturedGroundPose.HasValue || capturedGroundPose.Value.IsCurrent);
        internal int SelectedSlot => selectedSlot;
        internal BuildingSlot GetSlot(int index) => ActiveSlots[index];
        internal int FindShopSlotForBuilding(int building)
        {
            var prefab = cardCatalog ? cardCatalog.Get(building)?.prefab : null;
            if (!prefab) return -1;
            var shop = ActiveSlots;
            for (int index = 0; index < shop.Length; index++)
                if (shop[index]?.prefab == prefab) return index;
            return -1;
        }
        internal BuildingSlot SelectedCard => GetSlot(selectedSlot);
        internal int TutorialCarriedCard => isCarrying && carriedSlot != null ? System.Array.IndexOf(ActiveSlots, carriedSlot) : -1;
        internal bool CanAffordTutorialCard(int slot) => GetSlot(slot) is { } card && goldEconomy.GetGold(owner) >= card.cost;
        internal bool CanBuy => CanBuySlot(SelectedCard);
        internal bool CanBuySlot(BuildingSlot slot) => slot?.prefab &&
            (online && !online.Host ? ShopOpen && goldEconomy.GetGold(owner) >= slot.cost :
                NearShip && goldEconomy.CanAfford(owner, slot.cost));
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
                        Definition = definition,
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
            carryGeneration++;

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
            if (carriedSlot.placementMode == PlacementMode.Deposit)
                previewFoundation = MiningCamp.CreateFoundation(preview.transform, ropeSprite, 13);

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

            CollectNodes(slot, nodes);
            RenderNodes(slot);
        }

        private void CollectNodes(BuildingSlot slot, List<PlacementNode> output)
        {
            switch (slot.placementMode)
            {
                case PlacementMode.Floating:
                    CollectFloatingNodes(slot, output);
                    break;

                case PlacementMode.Ground:
                    CollectGroundNodes(slot, output);
                    break;

                case PlacementMode.Deposit:
                    CollectDepositNodes(slot, output);
                    break;
            }
        }

        private void CollectFloatingNodes(
            BuildingSlot slot, List<PlacementNode> output)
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

                    TryAddNode(output, slot, point);
                }
            }
        }

        private void CollectGroundNodes(
            BuildingSlot slot, List<PlacementNode> output)
        {
            float spacing = territorySystem.GridSpacing;
            float originX = territorySystem.GridOrigin.x;

            int minX = Mathf.CeilToInt(
                (minimum.x - originX) / spacing);

            int maxX = Mathf.FloorToInt(
                (maximum.x - originX) / spacing);

            var settings = slot.prefab.GetComponent<BuildingFootprint>();
            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain))
                    continue;

                for (int i = minX; i <= maxX; i++)
                {
                    float x = originX + i * spacing;
                    var bounds = terrain.Grid.Bounds;
                    float adjustment = spacing / 3f;
                    if (x + adjustment < bounds.xMin || x - adjustment >= bounds.xMax) continue;

                    int first = output.Count;
                    if (CollectGroundColumn(output, slot, terrain, x, settings, showInvalid: true)) continue;
                    int invalidCount = output.Count - first;
                    // Keep the nominal grid. Search inside its cell only when terrain or occupancy
                    // rejects the center, and verify the resulting footprint at its actual pose.
                    for (int step = 1; step <= 2; step++)
                    {
                        float offset = step * adjustment * .5f;
                        if (!CollectGroundColumn(output, slot, terrain, x - offset, settings, showInvalid: false) &&
                            !CollectGroundColumn(output, slot, terrain, x + offset, settings, showInvalid: false))
                            continue;
                        output.RemoveRange(first, invalidCount);
                        break;
                    }
                }
            }
        }

        private void CollectDepositNodes(
            BuildingSlot slot, List<PlacementNode> output)
        {
            var settings = slot.prefab.GetComponent<BuildingFootprint>();
            foreach (var deposit in GoldDeposit.ActiveDeposits)
            {
                if (!deposit || !deposit.IsAvailable || deposit.gameObject.scene != gameObject.scene) continue;
                Vector2 p = deposit.Position;
                if (sea && p.y <= sea.Height) continue;
                if (matchSlots != null && !territorySystem.CanBuildInTerritory(owner, p)) continue;
                var terrain = CurrentDepositTerrain(deposit);
                if (!terrain) continue;
                if (DepositFitRejection(slot, deposit, terrain, settings, out var pose) == null)
                    TryAddNode(output, slot, pose.Position, p, pose, resource: deposit, resourceTerrain: terrain);
                else TryAddNode(output, slot, p + Vector2.up * slot.halfSize.y, p,
                    invalidGround: true, resource: deposit, resourceTerrain: terrain);
            }
        }

        internal bool CanPlaceTutorialMine(GoldDeposit deposit, int slotIndex)
        {
            var slot = GetSlot(slotIndex);
            if (slot?.prefab == null || !deposit || !deposit.IsAvailable || deposit.gameObject.scene != gameObject.scene ||
                !territorySystem.CanBuildInTerritory(owner, deposit.Position)) return false;
            var terrain = CurrentDepositTerrain(deposit);
            return terrain && DepositFitRejection(slot, deposit, terrain, slot.prefab.GetComponent<BuildingFootprint>(), out var pose) == null &&
                AllowsWaterPlacement(slot, deposit.Position, pose, deposit) &&
                NodeRejection(slot, pose.Position, pose.Rotation, territorySystem.GetCoverage(deposit.Position)) == null;
        }

        internal bool ExpandsTutorialTerritory(TerritorySource source)
        {
            if (!territorySystem.IsRelevantSource(source) || source.Owner != owner || source.Radius <= 0f) return false;
            var coverage = owner == TerritoryOwner.Blue ? TerritoryCoverage.Blue : TerritoryCoverage.Red;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI / 8f;
                var point = source.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (source.Radius * .95f);
                if (territorySystem.GetCoverage(point) == coverage && territorySystem.GetCoverage(point, source) != coverage) return true;
            }
            return false;
        }

        internal Transform TutorialMarker(Vector2 preferred, GoldDeposit deposit, bool approachDeposit)
        {
            if (!isCarrying) return null;
            float best = float.PositiveInfinity;
            Transform target = null;
            for (int i = 0; i < nodes.Count && i < markers.Count; i++)
            {
                var node = nodes[i];
                var marker = markers[i];
                if (node.Contested || !marker.Valid || !marker.Anchor.gameObject.activeInHierarchy || !marker.Visual.enabled ||
                    node.GroundPose is { IsCurrent: false } || !AllowsWaterPlacement(carriedSlot, node.VisualAnchor, node.GroundPose, node.Deposit) ||
                    node.Deposit && !SameAvailableDeposit(node.Deposit, node.DepositTerrain, node.DepositPosition, node.DepositSupport) ||
                    NodeRejection(carriedSlot, node.Position, node.GroundPose?.Rotation ?? Quaternion.identity,
                        territorySystem.GetCoverage(node.Deposit ? node.Deposit.Position : node.Position)) != null) continue;
                if (deposit && !approachDeposit && node.Deposit != deposit) continue;
                float score = (node.Position - preferred).sqrMagnitude;
                if (deposit && approachDeposit)
                {
                    float distance = Vector2.Distance(node.Position, deposit.Position);
                    // Prefer direct coverage, then the closest valid extension if another hop is needed.
                    if (distance > carriedSlot.territoryRadius) score = 10000f + distance;
                }
                if (score >= best) continue;
                best = score;
                target = marker.Visual.transform;
            }
            return target;
        }

        private DestructibleTerrain CurrentDepositTerrain(GoldDeposit deposit)
        {
            foreach (var terrain in terrains)
                if (ValidTerrain(terrain) && deposit.HasCurrentSupport(terrain)) return terrain;
            return null;
        }

        private string DepositFitRejection(BuildingSlot slot, GoldDeposit deposit, DestructibleTerrain terrain,
            BuildingFootprint settings, out BuildingGroundPose pose)
        {
            pose = default;
            if (!settings) return "MissingCampFootprint";
            return BuildingGroundPose.TrySolveAtDeposit(terrain, deposit, terrains, slot.halfSize, settings,
                out pose, out var reason) ? null : reason;
        }

        private bool CollectGroundColumn(List<PlacementNode> output, BuildingSlot slot, DestructibleTerrain terrain,
            float x, BuildingFootprint settings, bool showInvalid)
        {
            if (x < minimum.x || x > maximum.x) return false;
            bool placedCandidate = false;
            var surfaces = new TerrainLandingUtility.ExposedSurfaces(terrain, x,
                maximum.y + slot.halfSize.y, minimum.y - slot.halfSize.y);
            while (surfaces.Next(out float height, out int component))
            {
                if (sea && height <= sea.Height) continue;
                var contact = new Vector2(x, height);
                if (settings && BuildingGroundPose.TrySolveAtSurface(terrain, contact, component, slot.halfSize, settings,
                        out var pose, out _) && FitsOtherTerrain(pose, slot.halfSize, settings.GroundContactTolerance))
                    placedCandidate |= TryAddNode(output, slot, pose.Position, pose.Anchor, pose, showContested: showInvalid);
                else if (showInvalid)
                    TryAddNode(output, slot, contact + Vector2.up * slot.halfSize.y, contact, invalidGround: true);
            }
            return placedCandidate;
        }

        private bool FitsOtherTerrain(BuildingGroundPose pose, Vector2 halfSize, float tolerance)
        {
            foreach (var terrain in terrains)
                if (ValidTerrain(terrain) && terrain != pose.Surface.Terrain &&
                    !pose.HasClearance(terrain, halfSize, tolerance))
                    return false;
            return true;
        }

        private bool TryAddNode(
            List<PlacementNode> output,
            BuildingSlot slot,
            Vector2 point,
            Vector2? visualAnchor = null,
            BuildingGroundPose? pose = null,
            bool invalidGround = false, GoldDeposit resource = null, DestructibleTerrain resourceTerrain = null,
            bool showContested = true)
        {
            Vector2 anchor = visualAnchor ?? point;
            if (!AllowsWaterPlacement(slot, anchor, pose, resource)) return false;
            Vector2 territoryPoint = resource ? resource.Position : point;
            var coverage = territorySystem.GetCoverage(territoryPoint);
            if ((!showContested && coverage == TerritoryCoverage.Contested) ||
                NodeRejection(slot, point, pose?.Rotation ?? Quaternion.identity, coverage) != null) return false;
            output.Add(new PlacementNode(point, anchor, coverage == TerritoryCoverage.Contested || invalidGround,
                pose, resource, resourceTerrain));
            return !invalidGround && coverage != TerritoryCoverage.Contested;
        }

        internal readonly struct PilotSite
        {
            internal readonly Vector2 Position, Approach;
            internal readonly GoldDeposit Deposit;
            internal PilotSite(Vector2 position, Vector2 approach, GoldDeposit deposit) =>
                (Position, Approach, Deposit) = (position, approach, deposit);
        }

        private readonly List<PlacementNode> siteNodes = new();

        internal void ReadPilotSites(int slotIndex, List<PilotSite> output)
        {
            output.Clear();
            var slot = GetSlot(slotIndex);
            if (slot?.prefab == null || isCarrying && slot != carriedSlot) return;
            siteNodes.Clear();
            CollectNodes(slot, siteNodes);
            foreach (var node in siteNodes)
            {
                if (node.Contested || node.GroundPose is { IsCurrent: false }) continue;
                float reach = Mathf.Min(.8f, maximumReach * .65f);
                var approach = node.Position + Vector2.up * (slot.halfSize.y + reach);
                output.Add(new PilotSite(node.Position, approach, node.Deposit));
            }
            siteNodes.Clear();
        }

        private bool AllowsWaterPlacement(BuildingSlot slot, Vector2 anchor, BuildingGroundPose? pose, GoldDeposit deposit) =>
            !sea || slot.placementMode == PlacementMode.Floating ||
            anchor.y > sea.Height && (!deposit || deposit.Position.y > sea.Height) &&
            (!pose.HasValue || sea.IsDry(pose.Value));

        private string NodeRejection(BuildingSlot slot, Vector2 point, Quaternion rotation, TerritoryCoverage coverage)
        {
            if (point.x < minimum.x || point.x > maximum.x || point.y < minimum.y || point.y > maximum.y)
                return "OutsidePlacementBounds";
            if (coverage == TerritoryCoverage.Contested && !isCarrying) return "ContestedTerritory";
            bool ownsTerritory = owner == TerritoryOwner.Blue && coverage == TerritoryCoverage.Blue ||
                owner == TerritoryOwner.Red && coverage == TerritoryCoverage.Red;
            if (coverage != TerritoryCoverage.Contested && !ownsTerritory)
                return "OutsideTeamTerritory";
            if (slot.placementMode == PlacementMode.Floating && OverlapsTerrain(point, slot.halfSize))
                return "TerrainOverlap";

            foreach (var building in
                     BuildingFootprint.ActiveBuildings)
            {
                if (building == null ||
                    building.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                if (BlocksPlacement(building, slot, point, rotation)) return "OccupiedFootprint";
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
                        return "OccupiedTerritorySource";
                    }
                }
            }

            // The sail, mast and HP bar are presentation. Only the hull blocks placement.
            if (shipTarget != null && shipTarget.OverlapsPlacement(point, slot.halfSize))
                return "ShipHull";

            return null;
        }

        internal static bool BlocksPlacement(BuildingFootprint building, BuildingSlot slot,
            Vector2 position, Quaternion rotation) =>
            building.IsFloating == (slot.placementMode == PlacementMode.Floating) &&
            building.Overlaps(position, slot.halfSize, rotation);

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
                if (node.Contested || !AllowsWaterPlacement(carriedSlot, node.VisualAnchor, node.GroundPose, node.Deposit) ||
                    node.GroundPose.HasValue && !node.GroundPose.Value.IsCurrent ||
                    node.Deposit && !SameAvailableDeposit(node.Deposit, node.DepositTerrain,
                        node.DepositPosition, node.DepositSupport))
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

            bool grounded = nodeCaptured && capturedGroundPose.HasValue;
            Vector3 target = nodeCaptured
                ? new Vector3(
                    capturedPosition.x,
                    capturedPosition.y, 0f)
                : SuspendedPosition(carryScale);

            var rotation = grounded ? capturedGroundPose.Value.Rotation : Quaternion.identity;
            var scale = Vector3.one * (nodeCaptured ? 1f : carryScale);
            float t = 1f - Mathf.Exp(-animationSpeed * Time.deltaTime);
            var visual = preview.transform;
            Vector3 position = Vector3.Lerp(visual.position, target, t);
            Quaternion angle = Quaternion.Slerp(visual.rotation, rotation, t);
            visual.SetPositionAndRotation((position - target).sqrMagnitude < .000001f ? target : position, angle);
            var size = Vector3.Lerp(visual.localScale, scale, t);
            visual.localScale = (size - scale).sqrMagnitude < .000001f ? scale : size;
            ShowGroundedPreview(grounded);
            if (previewFoundation)
            {
                if (grounded && visual.localScale.x == 1f && visual.position == target)
                    MiningCamp.DrawFoundation(previewFoundation, capturedGroundPose.Value.Anchor,
                        capturedGroundPose.Value.Surface.Contact);
                else previewFoundation.gameObject.SetActive(false);
            }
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
            if (!previewBase || carriedSlot.placementMode == PlacementMode.Deposit) return;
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
                if (previewFoundation) previewFoundation.gameObject.SetActive(false);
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

        internal void UpdateAiCarry()
        {
            if (!CanOperate() || !isCarrying) return;
            if (Time.time >= nextRefresh) RefreshNodes();
            FindCapturedNode();
            AnimateCarry();
        }

        internal readonly struct AiCapture
        {
            internal readonly Vector2 Position;
            private readonly GoldDeposit deposit;
            internal GoldDeposit Deposit => deposit;
            internal AiCapture(Vector2 position, GoldDeposit deposit) =>
                (Position, this.deposit) = (position, deposit);
            internal bool Matches(Vector2 position, GoldDeposit liveDeposit) =>
                Position.Equals(position) && ReferenceEquals(deposit, liveDeposit);
        }

        internal bool TryReadAiCapture(out AiCapture capture)
        {
            capture = default;
            if (!CanOperate() || !isCarrying) return false;
            RefreshNodes();
            FindCapturedNode();
            if (!nodeCaptured) return false;
            capture = new AiCapture(capturedPosition, capturedDeposit);
            return true;
        }

        public bool TryPlaceBuilding() => TryPlaceBuilding(null);

        internal bool TryPlaceBuilding(AiCapture? expected)
        {
            if (!CanOperate() || !isCarrying)
                return false;

            // Validate against the current terrain,
            // not an old cached node.
            RefreshNodes();
            FindCapturedNode();

            if (!nodeCaptured || expected.HasValue && !expected.Value.Matches(capturedPosition, capturedDeposit))
            {
                LogDepositRejection();
                LogGroundRejection();
                return false;
            }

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
            BattleViewport.RequestShake(gameObject.scene, BattleViewport.Shake.Light);
            Debug.Log($"[Building] {owner} placed {carriedSlot.buildingName}");
            ClearCarry();
            RefreshNodes();
            return true;
        }

        private void LogGroundRejection()
        {
            if (!GameplayDebugTools.Enabled || carriedSlot.placementMode != PlacementMode.Ground) return;
            Vector2 origin = zeppelin.position;
            float x = territorySystem.SnapToGrid(origin).x;
            var settings = carriedSlot.prefab.GetComponent<BuildingFootprint>();
            if (!settings) return;
            foreach (var terrain in terrains)
            {
                if (!ValidTerrain(terrain)) continue;
                var surfaces = new TerrainLandingUtility.ExposedSurfaces(terrain, x, origin.y,
                    origin.y - maximumReach - carriedSlot.halfSize.y * 2f);
                if (!surfaces.Next(out float height, out int component)) continue;
                var contact = new Vector2(x, height);
                bool fits = BuildingGroundPose.TrySolveAtSurface(terrain, contact, component, carriedSlot.halfSize,
                    settings, out var pose, out var reason);
                Vector2 node = fits ? pose.Position : contact + Vector2.up * carriedSlot.halfSize.y;
                if (fits)
                {
                    var coverage = territorySystem.GetCoverage(node);
                    reason = coverage == TerritoryCoverage.Contested ? "ContestedTerritory" :
                        !FitsOtherTerrain(pose, carriedSlot.halfSize, settings.GroundContactTolerance) ? "OtherTerrainClearance" :
                        NodeRejection(carriedSlot, node, pose.Rotation, coverage) ?? "OutsideCaptureRange";
                }
                Debug.Log($"[Placement QA] team={owner} query={origin} contact={contact} node={node} " +
                    $"terrain={terrain.TerrainId} fragment={component} revision={terrain.Topology.Revision} cause={reason}");
                return;
            }
            Debug.Log($"[Placement QA] team={owner} query={origin} column={x:F2} cause=NoExposedSurface");
        }

        private void LogDepositRejection()
        {
            if (!GameplayDebugTools.Enabled || carriedSlot.placementMode != PlacementMode.Deposit) return;
            GoldDeposit nearest = null;
            float best = float.PositiveInfinity;
            foreach (var deposit in FindObjectsByType<GoldDeposit>(FindObjectsSortMode.None))
            {
                if (deposit.gameObject.scene != gameObject.scene) continue;
                float distance = (deposit.Position - (Vector2)zeppelin.position).sqrMagnitude;
                if (distance >= best) continue;
                nearest = deposit;
                best = distance;
            }
            if (!nearest)
            {
                Debug.Log($"[Placement QA] team={owner} cause=NoDeposit");
                return;
            }

            TerritoryCoverage coverage = territorySystem.GetCoverage(nearest.Position);
            string reason;
            Vector2 node = nearest.Position;
            if (nearest.IsOccupied) reason = "DepositClaimed";
            else if (!nearest.IsAvailable) reason = "DepositUnavailable";
            else if (sea && nearest.Position.y <= sea.Height) reason = "BelowSeaLevel";
            else if (coverage == TerritoryCoverage.Contested) reason = "ContestedTerritory";
            else if (!territorySystem.CanBuildInTerritory(owner, nearest.Position)) reason = "OutsideTeamTerritory";
            else
            {
                var terrain = CurrentDepositTerrain(nearest);
                reason = "StaleTerrainSupport";
                if (terrain)
                {
                    reason = DepositFitRejection(carriedSlot, nearest, terrain,
                        carriedSlot.prefab.GetComponent<BuildingFootprint>(), out var pose);
                    if (reason == null)
                    {
                        node = pose.Position;
                        reason = AllowsWaterPlacement(carriedSlot, nearest.Position, pose, nearest)
                            ? NodeRejection(carriedSlot, node, pose.Rotation, coverage) ?? "OutsideCaptureRange"
                            : "BelowSeaLevel";
                    }
                }
            }
            Debug.Log($"[Placement QA] team={owner} ore={nearest.DepositId} cause={reason} phase={nearest.Phase} " +
                $"position={nearest.Position} rotation={Mathf.DeltaAngle(0, nearest.transform.eulerAngles.z):F1} " +
                $"terrain={nearest.TerrainId} fragment={nearest.ComponentId} revision={nearest.TerrainRevision} " +
                $"coverage={coverage} node={node} footing={carriedSlot.halfSize.x * 2f:F2}");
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
            footprint.Configure(owner,slot.halfSize,slot.placementMode == PlacementMode.Floating);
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
                    LogDepositCommitFailure(deposit, position, "BuildingSupportInitialization");
                    Destroy(building);
                    return null;
                }
            }
            if (slot.placementMode == PlacementMode.Ground) footprint.EmbedBase(footprint.GroundBaseVisual);
            MiningCamp camp = null;
            if (slot.placementMode == PlacementMode.Deposit &&
                (!building.TryGetComponent(out camp) || !camp.BindDeposit(deposit, online && !online.Host)))
            {
                LogDepositCommitFailure(deposit, position, "DepositClaimRejected");
                Destroy(building);
                return null;
            }
            if (matchSlots != null)
                building.AddComponent<BuildingConstruction>().Initialize(slot,paid,radius,saleRefundRatio);
            if (camp) camp.AttachFoundation(ropeSprite, footprint.GroundBaseVisual);
            if (footprint.IsFloating) SetPlacedBalloonSorting(building);
            building.SetActive(true);
            if (footprint.IsFloating)
                BattleEffects.Play(gameObject.scene, BattleEffects.Cue.BalloonOpen, footprint.Center + Vector2.up * .25f);
            else if (matchSlots == null)
                BattleEffects.Play(gameObject.scene, BattleEffects.Cue.Construction, footprint.GroundAnchor,
                    scale: Mathf.Max(.35f, footprint.HalfSize.x * 2f));
            return building;
        }

        internal static void SetPlacedBalloonSorting(GameObject balloon)
        {
            // Shift authored balloon sprites only. Health bars and contextual feedback retain their own depth.
            if (balloon.TryGetComponent<TeamBuildingArt>(out var art))
            {
                art.SetTopSortingOrder(9);
                return;
            }
            var sprites = balloon.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sprite in sprites)
                if (sprite.sortingOrder is >= 10 and <= 14) sprite.sortingOrder -= 5;
        }

        private void LogDepositCommitFailure(GoldDeposit deposit, Vector3 position, string reason)
        {
            if (!GameplayDebugTools.Enabled || !deposit) return;
            Debug.Log($"[Placement QA] team={owner} ore={deposit.DepositId} cause={reason} " +
                $"terrain={deposit.TerrainId} fragment={deposit.ComponentId} revision={deposit.TerrainRevision} node={position}");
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
            previewFoundation = null;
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

        private static (int terrain, int component, int revision) DepositSupportOf(GoldDeposit deposit) =>
            (deposit.TerrainId, deposit.ComponentId, deposit.TerrainRevision);

        private static bool SameAvailableDeposit(GoldDeposit deposit, DestructibleTerrain terrain, Vector2 position,
            (int terrain, int component, int revision) support) =>
            deposit.HasCurrentSupport(terrain) && deposit.Position.Equals(position) && DepositSupportOf(deposit) == support;

        private void PulseMarkers()
        {
            if (matchSlots == null) return;

            float pulse = .95f + .07f * Mathf.Sin(Time.time * 4f);
            foreach (var marker in markers)
            {
                if (!marker.Anchor.gameObject.activeSelf) break;
                marker.Visual.enabled = !marker.Deposit ||
                    SameAvailableDeposit(marker.Deposit, marker.DepositTerrain, marker.DepositPosition, marker.DepositSupport);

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
                marker.DepositTerrain = node.DepositTerrain;
                marker.DepositPosition = node.DepositPosition;
                marker.DepositSupport = node.DepositSupport;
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

        private void OnTerrainChanged() => nextRefresh = 0f;

        private void OnDestroy()
        {
            if (terrains != null)
                foreach (var terrain in terrains)
                    if (terrain) terrain.TerrainChanged -= OnTerrainChanged;
            Destroy(ropeSprite);
        }
    }
}
