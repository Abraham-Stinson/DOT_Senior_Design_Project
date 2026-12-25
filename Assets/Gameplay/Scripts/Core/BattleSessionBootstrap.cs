
using System.Collections.Generic;
using System;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.AI;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.Gameplay
{
    [DefaultExecutionOrder(-200)]
    public class BattleSessionBootstrap : MonoBehaviour
    {
        [Header("Battle Configuration")]
        [SerializeField] private BattleMode gameMode =
            BattleMode.LocalPvP;

        [Header("Scene Players")]
        [SerializeField] private ZeppelinMotor player1Motor;
        [SerializeField] private ZeppelinMotor player2Motor;

        [SerializeField] private ZeppelinLocalInput player1Input;
        [SerializeField] private ZeppelinLocalInput player2Input;

        public BattleMode CurrentMode => gameMode;

        public bool IsOnline =>
            gameMode == BattleMode.OnlinePvP;

        static readonly Dictionary<int,BattleSessionBootstrap> fields = new();
        internal static bool TryGetField(Scene scene, out BattleSessionBootstrap field) =>
            fields.TryGetValue(scene.handle, out field) && field && field.isActiveAndEnabled;
        internal static bool IntroductionPending(Scene scene) =>
            fields.TryGetValue(scene.handle, out var field) && field.launch && field.launch.IntroductionPending;
        BattleLaunchService launch;
        BattleLaunchContext context;
        bool standalone, paused;
        int resumedFrame = -1;
        private AiPilotDriver enemyPilot;
        private AiPilotDriver dispatchingPilot;
        private BattleMatch match;

        bool IsBound => !IsOnline && (standalone || (launch && launch.Context == context && context != null));
        public OnlineBattle Online { get; private set; }
        internal bool HostsOnline => IsOnline && launch && launch.network.Session.IsServer;
        internal static bool IsReplica(Scene scene) => fields.TryGetValue(scene.handle,out var field) &&
            field.IsOnline && !field.HostsOnline;
        internal static bool IsOnlineScene(Scene scene) => fields.TryGetValue(scene.handle,out var field) && field.IsOnline;
        internal static OnlineBattle OnlineFor(Scene scene) => fields.TryGetValue(scene.handle,out var field) ? field.Online : null;

        bool IsRunning => IsBound && !paused && resumedFrame != Time.frameCount && !BattleMatch.IsStopped(gameObject.scene) &&
            (standalone || launch.IsActive);

        internal static bool IsOfflineMatch(Scene scene) =>
            fields.TryGetValue(scene.handle, out var field) && field.IsBound && !field.standalone;

        internal static bool CanInitializeGameplay(Scene scene) =>
            fields.TryGetValue(scene.handle,out var field) && (field.IsBound || field.IsOnline && field.context != null);

        internal static bool CanSimulateGameplay(Scene scene) =>
            fields.TryGetValue(scene.handle,out var field) && (field.IsRunning || field.Online && field.Online.Simulating);

        internal static bool CanControl(Scene scene,TerritoryOwner owner) =>
            fields.TryGetValue(scene.handle,out var field) && (field.IsRunning && field.HumanSeat(owner) ||
                field.dispatchingPilot && field.dispatchingPilot.Team == owner && field.CanDrive(field.dispatchingPilot) ||
                field.Online && field.Online.Simulating && field.Online.HasSeat(owner));

        internal bool CanDrive(AiPilotDriver pilot) => pilot && pilot == enemyPilot && IsRunning &&
            launch.IsAuthority && match && !match.Ending &&
            (gameMode == BattleMode.BattleVsAI || gameMode == BattleMode.Campaign && match.EnemyAiAllowed);

        internal bool EnemySeatCurrent => !standalone && launch && context != null && launch.Context == context &&
            gameMode is (BattleMode.Campaign or BattleMode.BattleVsAI) && match && !match.Ending;

        // Only a local offline match with an enemy seat can bind this pilot.
        public bool TryBindEnemyPilot(out AiPilotDriver pilot)
        {
            pilot = null;
            if (!EnemySeatCurrent) return false;
            if (!enemyPilot)
            {
                var team = context.LocalTeam == TerritoryOwner.Blue ? TerritoryOwner.Red : TerritoryOwner.Blue;
                var motor = team == TerritoryOwner.Blue ? player1Motor : player2Motor;
                if (!motor || !motor.TryGetComponent<ZeppelinTowerController>(out var controller) ||
                    controller.Placement == null || controller.Placement.Owner != team) return false;
                enemyPilot = motor.gameObject.AddComponent<AiPilotDriver>();
                enemyPilot.Bind(this,motor,controller,team);
            }
            pilot = enemyPilot;
            return true;
        }

        internal bool Dispatch(AiPilotDriver pilot,Func<bool> action)
        {
            if (!CanDrive(pilot) || dispatchingPilot) return false;
            dispatchingPilot = pilot;
            try { return action(); }
            finally { dispatchingPilot = null; }
        }

        internal static bool OfflineControlsSuspended(Scene scene) =>
            fields.TryGetValue(scene.handle, out var field) && !field.IsOnline &&
            (field.paused || field.resumedFrame == Time.frameCount) && !BattleMatch.IsStopped(scene);

        // Existing online terrain journals and authoritative building support have their own guards.
        internal static bool AllowsSharedSimulation(Scene scene) =>
            !fields.TryGetValue(scene.handle,out var field) || field.IsOnline || field.IsRunning;

        internal static bool AllowsLocalMutation(Scene scene) =>
            !fields.TryGetValue(scene.handle,out var field) || field.IsRunning || field.Online && field.Online.Simulating;

        bool HumanSeat(TerritoryOwner owner) =>
            (owner == TerritoryOwner.Blue || owner == TerritoryOwner.Red) &&
            (gameMode == BattleMode.LocalPvP || owner == (context?.LocalTeam ?? TerritoryOwner.Blue));

        public Vector3 BluePosition => player1Motor.transform.position;
        public Vector3 RedPosition => player2Motor.transform.position;
        public CampaignTutorialRun CreateTutorial(BattleMatch match, TerritoryOwner team, float movement, float aim, float completion) =>
            new(match, team == TerritoryOwner.Red ? player2Motor : player1Motor, team, movement, aim, completion);
        public void SetOfflinePaused(bool value)
        {
            if (!IsBound || BattleMatch.IsStopped(gameObject.scene)) return;
            if (paused && !value) resumedFrame = Time.frameCount;
            paused = value;
            UpdatePilotPause(player1Motor,player1Input,TerritoryOwner.Blue);
            UpdatePilotPause(player2Motor,player2Input,TerritoryOwner.Red);
        }

        void UpdatePilotPause(ZeppelinMotor motor, ZeppelinLocalInput input, TerritoryOwner owner)
        {
            var pilot = motor.GetComponent<ZeppelinTowerController>();
            bool free = !paused && (!pilot || !pilot.IsShipDocked && !pilot.IsShipTransitioning && !pilot.IsDocked);
            input.enabled = free && HumanSeat(owner);
            motor.SetMovementEnabled(free);
        }

        private void Awake()
        {
            launch = FindFirstObjectByType<BattleLaunchService>();
            if (launch && launch.Context?.MapId == gameObject.scene.name)
                context = launch.Context;
            standalone = !launch && Application.isEditor && SceneManager.sceneCount == 1 &&
                (gameObject.scene.name == BattleLaunchContext.DefaultMap ||
                 gameObject.scene.name is BattleLaunchContext.CampaignMap or BattleLaunchContext.CampaignSecondMap
                     or BattleLaunchContext.CampaignThirdMap);
            if (context != null) gameMode = context.Mode;
            fields.Add(gameObject.scene.handle,this);

            if (context != null)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var placement in root.GetComponentsInChildren<BuildingPlacementController>(true))
                        placement.BindLoadout(context);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (GameplayDebugTools.Enabled && context != null)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var marker in root.GetComponentsInChildren<Terrain.BuildingFallTester>(true))
                        marker.gameObject.SetActive(true);
#endif
            ConfigurePlayers();
            if (launch && launch.IntroductionPending) SetOfflinePaused(true);
            match = gameObject.AddComponent<BattleMatch>();
            match.Bind(gameMode, context != null ? launch : null);
        }

        void Start()
        {
            if (TryBindEnemyPilot(out var pilot))
                pilot.gameObject.AddComponent<EnemyAiBrain>().Bind(pilot,match,context);

            // Enumerate the online terrain after Unity has finished activating the scene roots.
            if (IsOnline && context != null)
            {
                var journal = gameObject.AddComponent<Terrain.TerrainSync>();
                journal.Bind(launch);
                Online = gameObject.AddComponent<OnlineBattle>();
                Online.Bind(launch,journal);
            }
        }

        void OnDestroy() => fields.Remove(gameObject.scene.handle);

        private void ConfigurePlayers()
        {
            if (player1Motor == null ||
                player2Motor == null ||
                player1Input == null ||
                player2Input == null)
            {
                Debug.LogError(
                    "Battle Session: Missing player references.");
                enabled = false;
                return;
            }

            player1Motor.SetMoveInput(Vector2.zero);
            player2Motor.SetMoveInput(Vector2.zero);

            player1Input.enabled = false;
            player2Input.enabled = false;
            player1Input.CampaignDirectionalInput = gameMode == BattleMode.Campaign && HumanSeat(TerritoryOwner.Blue);
            player2Input.CampaignDirectionalInput = gameMode == BattleMode.Campaign && HumanSeat(TerritoryOwner.Red);

            player1Motor.enabled = false;
            player2Motor.enabled = false;

            switch (gameMode)
            {
                case BattleMode.Campaign:
                case BattleMode.BattleVsAI:

                    player1Motor.enabled = true;
                    player2Motor.enabled = true;
                    player1Input.enabled = IsBound && HumanSeat(TerritoryOwner.Blue);
                    player2Input.enabled = IsBound && HumanSeat(TerritoryOwner.Red);

                    break;

                case BattleMode.LocalPvP:

                    var devices = context?.LocalDevices ?? (standalone ? LocalPvpDevices.EditorKeyboardPair() : null);
                    player1Input.BindLocalDevice(devices, 0);
                    player2Input.BindLocalDevice(devices, 1);
                    player1Motor.enabled = true;
                    player2Motor.enabled = true;

                    player1Input.enabled = IsBound;
                    player2Input.enabled = IsBound;
                    break;

                case BattleMode.OnlinePvP:

                    // Online players will be spawned and
                    // controlled by the network authority.
                    player1Motor.gameObject.SetActive(false);
                    player2Motor.gameObject.SetActive(false);
                    break;
            }

            Debug.Log("Battle Mode: " + gameMode);
        }
    }
}
