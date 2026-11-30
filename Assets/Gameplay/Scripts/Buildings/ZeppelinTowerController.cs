
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Economy;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PirateGame.Gameplay.Buildings
{
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(ZeppelinMotor))]
    [RequireComponent(typeof(ZeppelinLocalInput))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ZeppelinTowerController
        : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField]
        private TerritoryOwner owner =
            TerritoryOwner.Blue;

        [Header("References")]
        [SerializeField]
        private BuildingPlacementController buildingPlacement;

        [SerializeField]
        private GoldEconomy goldEconomy;

        [SerializeField]
        private Transform projectilesRoot;

        [Header("Docking")]
        [SerializeField, Min(0.1f)]
        private float dockDistance = 1.2f;

        [Header("Runtime State")]
        [SerializeField] private bool isDocked;
        [SerializeField] private CannonTower dockedTower;

        private ZeppelinMotor motor;
        private ZeppelinLocalInput localInput;
        private Rigidbody2D rb;

        private void Awake()
        {
            motor = GetComponent<ZeppelinMotor>();
            localInput = GetComponent<ZeppelinLocalInput>();
            rb = GetComponent<Rigidbody2D>();
        }

        private bool CanOperate()
        {
            return Application.isEditor &&
                SceneManager.sceneCount == 1 &&
                gameObject.scene ==
                    SceneManager.GetActiveScene() &&
                gameObject.scene.name == "Level_01" &&
                buildingPlacement != null &&
                (owner == TerritoryOwner.Blue ||
                 owner == TerritoryOwner.Red);
        }

        private void Update()
        {
            if (!CanOperate() ||
                Time.timeScale <= 0f)
            {
                return;
            }

            if (isDocked &&
                (dockedTower == null ||
                 !dockedTower.isActiveAndEnabled ||
                 !dockedTower.IsOccupied ||
                 dockedTower.DockPoint == null))
            {
                Undock();
                return;
            }

            if (DockPressed())
            {
                if (isDocked)
                    Undock();
                else
                    TryDock();

                return;
            }

            if (!isDocked)
                return;

            dockedTower.AdjustAim(
                ReadAimInput(),
                Time.deltaTime);

            if (UpgradePressed())
            {
                dockedTower.TryUpgrade(
                    owner,
                    goldEconomy);

                return;
            }

            if (FirePressed())
            {
                dockedTower.TryFire(
                    projectilesRoot);
            }
        }

        private void FixedUpdate()
        {
            if (!CanOperate() ||
                !isDocked ||
                dockedTower == null ||
                dockedTower.DockPoint == null)
            {
                return;
            }

            rb.MovePosition(
                (Vector2)dockedTower.DockPoint.position);
        }

        private void TryDock()
        {
            if (!localInput.enabled ||
                !buildingPlacement.enabled)
            {
                return;
            }

            CannonTower nearest = null;
            float bestDistance = dockDistance;

            foreach (var tower in CannonTower.ActiveTowers)
            {
                if (tower == null ||
                    !tower.isActiveAndEnabled ||
                    tower.IsOccupied ||
                    tower.Owner != owner ||
                    tower.DockPoint == null ||
                    tower.gameObject.scene != gameObject.scene)
                {
                    continue;
                }

                float distance = Vector2.Distance(
                    rb.position,
                    tower.DockPoint.position);

                if (distance > bestDistance)
                    continue;

                nearest = tower;
                bestDistance = distance;
            }

            if (nearest == null)
                return;

            if (!nearest.TryOccupy(owner))
                return;

            buildingPlacement.CancelPurchase();
            buildingPlacement.enabled = false;

            localInput.enabled = false;
            motor.SetMovementEnabled(false);

            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;

            dockedTower = nearest;
            isDocked = true;

            Debug.Log(
                $"[Cannon] {owner} docked.");
        }

        private void Undock()
        {
            if (!isDocked)
                return;

            if (dockedTower != null)
                dockedTower.Release();

            dockedTower = null;
            isDocked = false;

            if (motor != null)
            {
                motor.SetMoveInput(Vector2.zero);
                motor.SetMovementEnabled(true);
            }

            if (localInput != null)
                localInput.enabled = true;

            if (buildingPlacement != null)
                buildingPlacement.enabled = true;

            Debug.Log(
                $"[Cannon] {owner} undocked.");
        }

        private Vector2 ReadAimInput()
        {
            Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM

            Keyboard k = Keyboard.current;

            if (k == null)
                return input;

            if (owner == TerritoryOwner.Blue)
            {
                if (k.aKey.isPressed) input.x -= 1f;
                if (k.dKey.isPressed) input.x += 1f;

                if (k.wKey.isPressed) input.y += 1f;
                if (k.sKey.isPressed) input.y -= 1f;
            }
            else
            {
                if (k.leftArrowKey.isPressed)
                    input.x -= 1f;

                if (k.rightArrowKey.isPressed)
                    input.x += 1f;

                if (k.upArrowKey.isPressed)
                    input.y += 1f;

                if (k.downArrowKey.isPressed)
                    input.y -= 1f;
            }

#elif ENABLE_LEGACY_INPUT_MANAGER

            if (owner == TerritoryOwner.Blue)
            {
                if (Input.GetKey(KeyCode.A))
                    input.x -= 1f;

                if (Input.GetKey(KeyCode.D))
                    input.x += 1f;

                if (Input.GetKey(KeyCode.W))
                    input.y += 1f;

                if (Input.GetKey(KeyCode.S))
                    input.y -= 1f;
            }
            else
            {
                if (Input.GetKey(KeyCode.LeftArrow))
                    input.x -= 1f;

                if (Input.GetKey(KeyCode.RightArrow))
                    input.x += 1f;

                if (Input.GetKey(KeyCode.UpArrow))
                    input.y += 1f;

                if (Input.GetKey(KeyCode.DownArrow))
                    input.y -= 1f;
            }

#endif

            return input;
        }

        private bool DockPressed()
        {
#if ENABLE_INPUT_SYSTEM

            Keyboard k = Keyboard.current;

            if (k == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? k.eKey.wasPressedThisFrame
                : k.rightCtrlKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

            return owner == TerritoryOwner.Blue
                ? Input.GetKeyDown(KeyCode.E)
                : Input.GetKeyDown(KeyCode.RightControl);

#else
            return false;
#endif
        }

        private bool FirePressed()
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

        private bool UpgradePressed()
        {
#if ENABLE_INPUT_SYSTEM

            Keyboard k = Keyboard.current;

            if (k == null)
                return false;

            return owner == TerritoryOwner.Blue
                ? k.leftShiftKey.wasPressedThisFrame
                : k.rightShiftKey.wasPressedThisFrame;

#elif ENABLE_LEGACY_INPUT_MANAGER

            return owner == TerritoryOwner.Blue
                ? Input.GetKeyDown(KeyCode.LeftShift)
                : Input.GetKeyDown(KeyCode.RightShift);

#else
            return false;
#endif
        }

        private void OnDisable()
        {
            Undock();
        }
    }
}
