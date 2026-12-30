#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public class MatchResultTests
    {
        bool debug;
        string previousProgressKey;
        Gamepad localBluePad, localRedPad;
        [SetUp] public void Setup()
        {
            previousProgressKey = CampaignPreviewProgress.EditorTestSaveKey;
            CampaignPreviewProgress.EditorTestSaveKey = string.Empty;
            debug = GameplayDebugTools.Enabled;
            GameplayDebugTools.Enabled = false;
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            CampaignPreviewProgress.EditorTestSaveKey = previousProgressKey;
            var launch = Object.FindFirstObjectByType<BattleLaunchService>();
            if (launch && launch.network)
            {
                launch.network.ShutdownSession();
                if (launch.network.Steam) launch.network.Steam.Shutdown();
            }
            GameplayDebugTools.Enabled = debug;
            if (localBluePad is { added: true }) InputSystem.RemoveDevice(localBluePad);
            if (localRedPad is { added: true }) InputSystem.RemoveDevice(localRedPad);
            yield return Load("Assets/Scenes/SampleScene.unity");
        }

        static AsyncOperation Load(string path) =>
            EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
        static CombatHealth Ship(TerritoryOwner owner) =>
            Object.FindObjectsByType<CombatTarget>(FindObjectsSortMode.None).Where(t=>t.IsShip)
                .Select(t=>t.GetComponent<CombatHealth>()).Single(h=>h.Owner==owner);
        static IEnumerator Until(System.Func<bool> ready)
        {
            float deadline = Time.realtimeSinceStartup + 12;
            while (!ready() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(ready(),"Scene or state transition timed out.");
        }
        static string Title(ScreenRouter router) => router.View.Item("resultTitle").GetComponent<TMP_Text>().text;

        [UnityTest] public IEnumerator ActualProjectilesEndStandaloneMatchAndReplayResetsIt()
        {
            yield return Load("Assets/Gameplay/Scenes/Level_01.unity");
            yield return null;
            var red = Ship(TerritoryOwner.Red);
            var blue = Ship(TerritoryOwner.Blue);
            var ground = Object.FindFirstObjectByType<DestructibleTerrain>();
            var gold = Object.FindFirstObjectByType<GoldEconomy>();
            var match = Object.FindFirstObjectByType<BattleMatch>();
            var field = Object.FindFirstObjectByType<BattleSessionBootstrap>();
            Vector3 blueStart=field.BluePosition;
            uint intact = ground.Mask.Checksum();
            Assert.Greater(ground.ApplyDestruction(400,175,12),0);
            Assert.IsTrue(gold.TrySpendGold(TerritoryOwner.Blue,20));
            int events=0;
            match.Finished += _=>events++;
            Assert.IsNull(match.Result);
            var placement=GameObject.Find("BlueBuildingPlacement").GetComponent<BuildingPlacementController>();
            var blueZeppelin=(Transform)typeof(BuildingPlacementController)
                .GetField("zeppelin",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(placement);
            blueZeppelin.GetComponent<Rigidbody2D>().position=blue.transform.position+Vector3.up*.5f;
            blueZeppelin.position=blue.transform.position+Vector3.up*.5f;
            Assert.IsTrue(placement.TryPurchaseBuilding());
            int initialGold=gold.GetGold(TerritoryOwner.Blue);
            var deposit=GoldDeposit.ActiveDeposits.First();
            var minePrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/Buildings/MiningCamp.prefab");
            var mine=Object.Instantiate(minePrefab,deposit.Position+Vector2.up*.3f,Quaternion.identity);
            Assert.IsTrue(deposit.IsOccupied);
            var cannonPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/Buildings/CannonTower.prefab");
            var cannon=Object.Instantiate(cannonPrefab,new Vector3(0,3,0),Quaternion.identity).GetComponent<CannonTower>();
            var footprint=cannon.GetComponent<BuildingFootprint>();
            footprint.Configure(TerritoryOwner.Red,footprint.HalfSize);
            Assert.IsTrue(cannon.TryOccupy(TerritoryOwner.Red));
            var upgrade=cannon.GetComponent<BuildingUpgrade>();
            float timeScale=Time.timeScale;
            var prefab = AssetDatabase.LoadAssetAtPath<CannonProjectile>("Assets/Gameplay/Prefabs/Projectiles/CannonProjectile.prefab");
            CannonProjectile Shoot(Vector2 p,Vector2 velocity)
            {
                var shell = Object.Instantiate(prefab,p,Quaternion.identity);
                shell.GetComponent<Rigidbody2D>().gravityScale=0;
                shell.Launch(TerritoryOwner.Blue,velocity,3,10,.60f);
                return shell;
            }
            var airborne=Shoot(new Vector2(0,4),Vector2.zero);
            for(int i=0;i<3;i++) Shoot(red.transform.position+Vector3.right*1.8f,Vector2.left*60);
            yield return Until(()=>match.Result.HasValue);
            Assert.AreEqual(MatchWinner.Blue,match.Result.Value.Winner);
            Assert.IsFalse(match.Result.Value.CampaignRewardEligible);
            Assert.AreEqual(1,events);
            Assert.IsFalse(placement.IsCarrying);
            Assert.IsFalse(cannon.enabled);
            Assert.IsFalse(cannon.IsOccupied);
            Assert.IsFalse(cannon.TryFire(null));
            Assert.IsFalse(upgrade.TryUpgrade(TerritoryOwner.Red,gold));
            Assert.AreEqual(timeScale,Time.timeScale);
            Assert.IsFalse(placement.TryPurchaseBuilding());
            Assert.IsFalse(placement.TryPlaceBuilding());
            Assert.IsFalse(airborne && airborne.gameObject.activeSelf);
            Assert.IsFalse(blue.ApplyDamage(30));
            Assert.IsFalse(gold.AddGold(TerritoryOwner.Blue,10));
            Assert.IsFalse(gold.TrySpendGold(TerritoryOwner.Blue,1));
            Assert.AreEqual(initialGold,gold.GetGold(TerritoryOwner.Blue));
            Assert.Zero(ground.ApplyDestruction(400,170,12));

            yield return Until(()=>Object.FindFirstObjectByType<ScreenRouter>()?.Current==Page.Victory);
            var router=Object.FindFirstObjectByType<ScreenRouter>();
            Assert.AreEqual("BLUE VICTORY",Title(router));
            Assert.AreEqual(1,events);
            router.View.Item("replay").GetComponent<Button>().onClick.Invoke();
            yield return Until(()=>match==null && SceneManager.sceneCount==1 &&
                SceneManager.GetActiveScene().name=="Level_01" && Object.FindFirstObjectByType<BattleMatch>());
            yield return null;
            Assert.AreEqual(30,Ship(TerritoryOwner.Red).CurrentHealth);
            Assert.AreEqual(30,Ship(TerritoryOwner.Blue).CurrentHealth);
            Assert.AreEqual(100,Object.FindFirstObjectByType<GoldEconomy>().GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(intact,Object.FindFirstObjectByType<DestructibleTerrain>().Mask.Checksum());
            Assert.AreEqual(blueStart,Object.FindFirstObjectByType<BattleSessionBootstrap>().BluePosition);
            Assert.IsNull(Object.FindFirstObjectByType<BattleMatch>().Result);
            Assert.IsEmpty(Object.FindObjectsByType<CannonProjectile>(FindObjectsSortMode.None));
            Assert.IsEmpty(CannonTower.ActiveTowers);
            Assert.IsEmpty(BuildingFootprint.ActiveBuildings);
            Assert.IsTrue(mine==null && cannon==null && deposit==null);
            Assert.IsTrue(GoldDeposit.ActiveDeposits.All(d=>!d.IsOccupied));
        }

        static readonly BattleMode[] additiveModes = { BattleMode.LocalPvP, BattleMode.BattleVsAI, BattleMode.Campaign };

        [UnityTest] public IEnumerator AdditiveResultsReuseNavigationAndRetryContext([ValueSource(nameof(additiveModes))] BattleMode mode)
        {
            yield return Load("Assets/Scenes/MainMenu.unity");
            yield return null;
            var router=Object.FindFirstObjectByType<ScreenRouter>();
            LocalPvpDevices devices = null;
            if (mode == BattleMode.LocalPvP)
            {
                localBluePad = InputSystem.AddDevice<Gamepad>();
                localRedPad = InputSystem.AddDevice<Gamepad>();
                devices = new LocalPvpDevices();
                Assert.IsTrue(devices.TryAssign(0, localBluePad));
                Assert.IsTrue(devices.TryAssign(1, localRedPad));
            }
            var context=new BattleLaunchContext(mode,mode==BattleMode.Campaign?1:0,2,
                BattleCards.Starters,1,localDevices:devices);
            router.launch.LaunchOffline(context);
            yield return Until(()=>router.launch.IsActive);
            yield return null;
            var match=Object.FindFirstObjectByType<BattleMatch>();
            int resolved=0;
            router.launch.MatchFinished += _=>resolved++;
            if(mode==BattleMode.Campaign)
            {
                Ship(TerritoryOwner.Blue).ApplyDamage(30);
                Ship(TerritoryOwner.Red).ApplyDamage(30);
            }
            else Ship(TerritoryOwner.Blue).ApplyDamage(30);
            Assert.IsNull(match.Result,"Deaths are batched before choosing a result.");
            yield return Until(()=>router.launch.Result.HasValue);
            Assert.AreEqual(mode==BattleMode.Campaign?MatchWinner.Draw:MatchWinner.Red,match.Result.Value.Winner);
            Assert.AreEqual(mode==BattleMode.Campaign?"DRAW":mode==BattleMode.BattleVsAI?"DEFEAT":"RED VICTORY",Title(router));
            Assert.AreEqual(1,resolved);
            Assert.AreEqual(1,router.UnlockedLevel);
            Assert.IsFalse(Ship(TerritoryOwner.Red).ApplyDamage(30));
            router.Execute(Command.Replay);
            router.Execute(Command.Replay);
            yield return Until(()=>match==null && router.launch.IsActive && Object.FindFirstObjectByType<BattleMatch>());
            yield return null;
            Assert.AreSame(context,router.launch.Context);
            Assert.IsNull(router.launch.Result);
            Assert.AreEqual(2, SceneManager.sceneCount);
            Assert.AreEqual(30,Ship(TerritoryOwner.Blue).CurrentHealth);
            Assert.AreEqual(30,Ship(TerritoryOwner.Red).CurrentHealth);
            Ship(TerritoryOwner.Blue).ApplyDamage(30);
            yield return Until(()=>router.launch.Result.HasValue);
            if (mode == BattleMode.Campaign)
            {
                yield return Until(()=>router.CampaignResult && router.CampaignResult.InputReady);
                router.CampaignResult.MainMenuButton.onClick.Invoke();
            }
            else router.View.Item("mainMenu").GetComponent<Button>().onClick.Invoke();
            yield return Until(()=>!router.launch.Busy);
            Assert.AreEqual(Page.MainMenu,router.Current);
            Assert.AreEqual(1,SceneManager.sceneCount);
            Assert.IsNull(router.launch.Result);
            Assert.AreEqual(2,resolved);
        }
    }
}
#endif
