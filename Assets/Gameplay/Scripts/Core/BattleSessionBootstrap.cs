
using System.Collections.Generic;
using PirateGame.Audio;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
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
        CombatHealth blueShipHealth, redShipHealth;
        readonly List<ZeppelinTowerController> trackedPilots = new(2);
        readonly Dictionary<ZeppelinTowerController, Vector2> previousPilotPositions = new();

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
                field.Online && field.Online.Simulating && field.Online.HasSeat(owner));

        internal static bool CampaignControlsSuspended(Scene scene) =>
            fields.TryGetValue(scene.handle, out var field) && field.gameMode == BattleMode.Campaign &&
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
                 gameObject.scene.name == BattleLaunchContext.CampaignMap);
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
            gameObject.AddComponent<BattleMatch>().Bind(gameMode, context != null ? launch : null);
        }

        void Start()
        {
            // Enumerate the online terrain after Unity has finished activating the scene roots.
            if (IsOnline && context != null)
            {
                var journal = gameObject.AddComponent<Terrain.TerrainSync>();
                journal.Bind(launch);
                Online = gameObject.AddComponent<OnlineBattle>();
                Online.Bind(launch,journal);
            }
            CacheAudioTargets();
            if (!IntroductionPending(gameObject.scene))
                GameAudio.BeginBattleMusic(coastal: gameMode == BattleMode.Campaign, ducked: paused);
        }

        void CacheAudioTargets()
        {
            trackedPilots.Clear();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var target in root.GetComponentsInChildren<CombatTarget>(true))
                {
                    if (!target.IsShip || !target.TryGetComponent<CombatHealth>(out var health)) continue;
                    if (health.Owner == TerritoryOwner.Blue) blueShipHealth = health;
                    else if (health.Owner == TerritoryOwner.Red) redShipHealth = health;
                }
                foreach (var pilot in root.GetComponentsInChildren<ZeppelinTowerController>(true))
                    trackedPilots.Add(pilot);
            }
        }

        void LateUpdate()
        {
            if (BattleMatch.IsStopped(gameObject.scene)) return;
            if (IsOnline && trackedPilots.Count < 4)
            {
                foreach (var root in gameObject.scene.GetRootGameObjects())
                    foreach (var pilot in root.GetComponentsInChildren<ZeppelinTowerController>())
                        if (!trackedPilots.Contains(pilot)) trackedPilots.Add(pilot);
            }

            float blueHp = blueShipHealth ? blueShipHealth.HealthNormalized : 1f;
            float redHp = redShipHealth ? redShipHealth.HealthNormalized : 1f;
            bool pausedOrIntro = paused || IntroductionPending(gameObject.scene) || Time.timeScale <= 0.001f ||
                (Online && Online.LocalMenuOpen);

            bool anyFlying = false;
            float maxFlight = 0f;
            float dt = Mathf.Max(0.001f, Time.deltaTime);
            for (int i = 0; i < trackedPilots.Count; i++)
            {
                var pilot = trackedPilots[i];
                if (!pilot || !pilot.isActiveAndEnabled || !pilot.gameObject.activeInHierarchy) continue;
                Vector2 pos = pilot.transform.position;
                bool hadPrev = previousPilotPositions.TryGetValue(pilot, out var prev);
                previousPilotPositions[pilot] = pos;
                if (pilot.IsShipDocked || pilot.IsShipTransitioning || pilot.PilotHidden) continue;
                anyFlying = true;
                if (hadPrev)
                {
                    float speedNorm = Vector2.Distance(pos, prev) / (dt * 5f);
                    if (speedNorm > maxFlight) maxFlight = Mathf.Clamp01(speedNorm);
                }
            }

            bool anyShield = false;
            foreach (var shield in ShieldTower.ActiveTowers)
            {
                if (shield && shield.gameObject.scene == gameObject.scene && shield.RemainingLayers > 0)
                {
                    anyShield = true;
                    break;
                }
            }

            bool anyConstructing = BuildingConstruction.AnyConstructingIn(gameObject.scene);
            GameAudio.UpdateBattleState(
                coastal: gameMode == BattleMode.Campaign,
                blueHpNormalized: blueHp,
                redHpNormalized: redHp,
                pausedOrIntro: pausedOrIntro,
                anyFlyingZeppelin: anyFlying,
                maxFlightActivity: maxFlight,
                anyActiveShield: anyShield,
                anyConstructing: anyConstructing);
        }

        void OnDestroy()
        {
            fields.Remove(gameObject.scene.handle);
            GameAudio.StopBattleLoops();
        }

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

                    // The opponent can receive AI commands in a later milestone.
                    break;

                case BattleMode.LocalPvP:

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
