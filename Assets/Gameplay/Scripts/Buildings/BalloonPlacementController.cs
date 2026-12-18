
using UnityEngine;
using PirateGame.Audio;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Buildings
{
    public sealed class BalloonPlacementController
        : MonoBehaviour
    {
        [Header("Player References")]

        [SerializeField]
        private TerritoryOwner owner =
            TerritoryOwner.Blue;

        [SerializeField]
        private Transform ship;

        [SerializeField]
        private Transform zeppelin;

        [Header("System References")]

        [SerializeField]
        private TerritorySystem territorySystem;

        [SerializeField]
        private GoldEconomy goldEconomy;

        [SerializeField]
        private Transform buildingsRoot;

        [SerializeField]
        private GameObject balloonPrefab;

        [Header("Balloon Settings")]

        [SerializeField, Min(0)]
        private int balloonCost = 20;

        [SerializeField, Min(0.1f)]
        private float balloonRadius = 2.25f;

        [SerializeField, Min(0.1f)]
        private float purchaseDistance = 2.3f;

        [SerializeField]
        private Vector2 carryOffset =
            new Vector2(0f, -0.55f);

        [SerializeField, Min(0.1f)]
        private float minimumBalloonDistance = 0.6f;

        [SerializeField, Min(0.01f)]
        private float terrainClearance = 0.28f;

        [Header("Placement Bounds")]

        [SerializeField]
        private Vector2 minimum =
            new Vector2(-9.6f, -3.1f);

        [SerializeField]
        private Vector2 maximum =
            new Vector2(9.6f, 4.8f);

        [Header("Runtime State")]

        [SerializeField]
        private bool isCarrying;

        [SerializeField]
        private bool canPlace;

        private GameObject carriedBalloon;
        private TerritorySource carriedSource;

        private SpriteRenderer[] carriedRenderers;

        private DestructibleTerrain[] terrains;

        private Vector2 placementPosition;

        private Color OwnerColor =>
            owner == TerritoryOwner.Blue
                ? new Color32(49, 117, 213, 255)
                : new Color32(213, 67, 67, 255);

        private void Start()
        {
            terrains =
                FindObjectsByType<DestructibleTerrain>(
                    FindObjectsSortMode.None);
        }

        private bool CanOperate() =>
            isActiveAndEnabled && BattleSessionBootstrap.CanControl(gameObject.scene,owner) &&
            ship != null && zeppelin != null && territorySystem != null &&
            goldEconomy != null && balloonPrefab != null && buildingsRoot != null;

        private void Update()
        {
            if (!CanOperate() ||
                Time.timeScale <= 0f)
            {
                return;
            }

            if (isCarrying)
            {
                UpdateCarriedBalloon();
            }

            if (CancelPressed() && isCarrying)
            {
                CancelPurchase();
                return;
            }

            if (!ActionPressed())
                return;

            if (isCarrying)
            {
                TryPlaceBalloon();
            }
            else
            {
                TryPurchaseBalloon();
            }
        }

        public bool TryPurchaseBalloon()
        {
            if (!CanOperate() || isCarrying)
                return false;

            float distance = Vector2.Distance(
                ship.position,
                zeppelin.position);

            if (distance > purchaseDistance)
            {
                Debug.Log(
                    "[Balloon] Move closer to your ship.");

                return false;
            }

            if (!goldEconomy.CanAfford(
                owner, balloonCost))
            {
                Debug.Log("[Balloon] Not enough gold.");
                GameAudio.PlayUiBuzzer();

                return false;
            }

            GameObject instance = Instantiate(
                balloonPrefab,
                buildingsRoot);

            TerritorySource source =
                instance.GetComponent<TerritorySource>();

            if (source == null)
            {
                Destroy(instance);

                Debug.LogError(
                    "[Balloon] TerritorySource missing.");

                return false;
            }

            // A carried balloon must not grant territory.
            source.enabled = false;

            source.Configure(owner, balloonRadius);
            if (instance.TryGetComponent<TeamBuildingArt>(out var art)) art.ApplyTeam(owner);

            if (!goldEconomy.TrySpendGold(
                owner, balloonCost))
            {
                Destroy(instance);
                return false;
            }

            carriedBalloon = instance;
            carriedSource = source;

            carriedBalloon.SetActive(true);

            carriedBalloon.name =
                owner + "_CarriedBalloon";

            carriedRenderers =
                carriedBalloon.GetComponentsInChildren
                    <SpriteRenderer>(true);

            isCarrying = true;

            UpdateCarriedBalloon();
            GameAudio.PlayBuildingPurchased(zeppelin.position);

            Debug.Log(
                $"[Balloon] {owner} purchased. " +
                $"Gold: {goldEconomy.GetGold(owner)}");

            return true;
        }

        private void UpdateCarriedBalloon()
        {
            if (carriedBalloon == null)
            {
                ClearCarriedReferences();
                return;
            }

            Vector2 carryPosition =
                (Vector2)zeppelin.position +
                carryOffset;

            placementPosition =
                territorySystem.SnapToGrid(
                    carryPosition);

            carriedBalloon.transform.position =
                new Vector3(
                    carryPosition.x,
                    carryPosition.y,
                    0f);

            canPlace =
                IsValidPlacement(placementPosition);

            Color color = OwnerColor;

            color.a = canPlace ? 1f : 0.4f;

            ApplyVisualColor(color);
        }

        private bool IsValidPlacement(Vector2 point)
        {
            if (point.x < minimum.x ||
                point.x > maximum.x ||
                point.y < minimum.y ||
                point.y > maximum.y)
            {
                return false;
            }

            // Own territory only.
            // Contested areas are rejected automatically.

            if (!territorySystem.CanBuildInTerritory(
                owner, point))
            {
                return false;
            }

            if (OverlapsTerrain(point))
                return false;

            // Prevent overlapping active balloons.

            foreach (var source in
                     TerritorySource.ActiveSources)
            {
                if (!territorySystem
                    .IsRelevantSource(source))
                {
                    continue;
                }

                float distance = Vector2.Distance(
                    point,
                    source.Center);

                if (distance < minimumBalloonDistance)
                    return false;
            }

            return true;
        }

        private bool OverlapsTerrain(Vector2 point)
        {
            if (terrains == null)
                return false;

            foreach (var terrain in terrains)
            {
                if (terrain == null ||
                    !terrain.isActiveAndEnabled ||
                    terrain.Mask == null ||
                    terrain.gameObject.scene !=
                        gameObject.scene)
                {
                    continue;
                }

                float ppu = terrain.Mask.Resolution;
                Vector2 local =
                    terrain.transform.InverseTransformPoint(
                        point);

                int minX = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (local.x - terrainClearance) * ppu));

                int maxX = Mathf.Min(
                    terrain.Mask.PixelWidth - 1,
                    Mathf.CeilToInt(
                        (local.x + terrainClearance) * ppu));

                int minY = Mathf.Max(
                    0,
                    Mathf.FloorToInt(
                        (local.y - terrainClearance) * ppu));

                int maxY = Mathf.Min(
                    terrain.Mask.PixelHeight - 1,
                    Mathf.CeilToInt(
                        (local.y + terrainClearance) * ppu));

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

        public bool TryPlaceBalloon()
        {
            if (!CanOperate() ||
                !isCarrying ||
                carriedBalloon == null ||
                carriedSource == null)
            {
                return false;
            }

            Vector2 position =
                territorySystem.SnapToGrid(
                    (Vector2)zeppelin.position +
                    carryOffset);

            if (!IsValidPlacement(position))
            {
                Debug.Log(
                    "[Balloon] Invalid placement.");
                GameAudio.PlayUiBuzzer();

                return false;
            }

            carriedBalloon.transform.position =
                new Vector3(
                    position.x,
                    position.y,
                    0f);

            carriedBalloon.name =
                owner + "_TerritoryBalloon";

            ApplyVisualColor(OwnerColor);

            // Territory starts only after placement.
            carriedSource.enabled = true;
            GameAudio.PlayBalloonPlaced(position);

            ClearCarriedReferences();

            Debug.Log(
                $"[Balloon] {owner} placed at {position}.");

            return true;
        }

        internal void EndMatch()
        {
            if (carriedBalloon)
            {
                carriedBalloon.SetActive(false);
                Destroy(carriedBalloon);
            }
            ClearCarriedReferences();
            enabled = false;
        }

        public void CancelPurchase()
        {
            if (!CanOperate() || !isCarrying)
                return;

            if (carriedBalloon != null)
                Destroy(carriedBalloon);

            goldEconomy.AddGold(owner, balloonCost);
            GameAudio.PlayCargoCancelled(zeppelin.position);

            ClearCarriedReferences();

            Debug.Log(
                $"[Balloon] {owner} cancelled. " +
                $"Gold refunded: {balloonCost}");
        }

        private void ApplyVisualColor(Color color)
        {
            if (carriedRenderers == null)
                return;

            foreach (var renderer in carriedRenderers)
            {
                if (renderer != null)
                    renderer.color = TeamColorVisual.Resolve(renderer, color);
            }
        }

        private void ClearCarriedReferences()
        {
            carriedBalloon = null;
            carriedSource = null;
            carriedRenderers = null;

            isCarrying = false;
            canPlace = false;
        }

        private bool ActionPressed()
        {
#if ENABLE_INPUT_SYSTEM

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? keyboard.spaceKey.wasPressedThisFrame
                : keyboard.enterKey.wasPressedThisFrame;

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

            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? keyboard.xKey.wasPressedThisFrame
                : keyboard.backspaceKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

            return owner == TerritoryOwner.Blue
                ? Input.GetKeyDown(KeyCode.X)
                : Input.GetKeyDown(KeyCode.Backspace);

#else

            return false;

#endif
        }
    }
}
