#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public class LocalGameplayTests
    {
        const string ScenePath = "Assets/Gameplay/Scenes/Level_01.unity";
        const string PrefabPath = "Assets/Gameplay/Prefabs/";
        const float Step = .02f;
        DestructibleTerrain ground;
        GoldEconomy gold;
        TerritorySystem territory;
        bool previousDebugTools;

        [UnitySetUp] public IEnumerator Open()
        {
            previousDebugTools=GameplayDebugTools.Enabled;
            GameplayDebugTools.Enabled=false;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            ground=Object.FindFirstObjectByType<DestructibleTerrain>();
            gold=Object.FindFirstObjectByType<GoldEconomy>();
            territory=Object.FindFirstObjectByType<TerritorySystem>();
            Assert.IsNotNull(ground);
        }

        [UnityTearDown] public IEnumerator Close()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Scenes/SampleScene.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            GameplayDebugTools.Enabled=previousDebugTools;
            Assert.IsEmpty(BuildingFootprint.ActiveBuildings);
            Assert.IsEmpty(CannonTower.ActiveTowers);
            Assert.IsEmpty(ShieldTower.ActiveTowers);
            Assert.IsEmpty(TerritorySource.ActiveSources);
            Assert.IsEmpty(GoldDeposit.ActiveDeposits);
        }

        static T Read<T>(object instance,string field) => (T)instance.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(instance);
        static void Write(object instance,string field,object value) => instance.GetType().GetField(field,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(instance,value);
        static void Call(object instance,string method) => instance.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(instance,null);
        static GameObject Prefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath+path+".prefab");

        [UnityTest] public IEnumerator CannonImpactUsesActualHpLossAndOnlyTheFirstHalfHealthCrossing()
        {
            var building = new GameObject("QA contact target");
            building.SetActive(false);
            var target = building.AddComponent<CombatTarget>();
            Assert.AreEqual(5f / 15f, target.CannonHitSeverity(15, 10, 15), .001f);
            Assert.AreEqual(.72f, target.CannonHitSeverity(15, 7, 15), .001f);
            Assert.AreEqual(1f / 15f, target.CannonHitSeverity(7, 6, 15), .001f);
            Assert.AreEqual(8f / 15f, target.CannonHitSeverity(15, 7, 15), .001f, "Repair must not rearm the first-crossing boost");
            Assert.AreEqual(3f / 15f, target.CannonHitSeverity(3, 0, 15), .001f, "Fatal overkill is clamped to the HP actually lost");
            Object.Destroy(building);
            yield return null;
        }

        static void Move(Transform actor,Vector2 p)
        {
            if (actor.TryGetComponent<Rigidbody2D>(out var rb)) { rb.position=p; rb.linearVelocity=Vector2.zero; }
            actor.position=new Vector3(p.x,p.y,actor.position.z);
            Physics2D.SyncTransforms();
        }

        GameObject Spawn(string path,Vector2 point,TerritoryOwner owner)
        {
            var staging=new GameObject("QA inactive setup");
            staging.SetActive(false);
            var placed=Object.Instantiate(Prefab(path),point,Quaternion.identity,staging.transform);
            if(placed.TryGetComponent<BuildingFootprint>(out var footprint)) footprint.Configure(owner,footprint.HalfSize);
            if(placed.TryGetComponent<TerritorySource>(out var source)) source.Configure(owner,source.Radius);
            placed.transform.SetParent(null,true);
            Object.DestroyImmediate(staging);
            return placed;
        }

        TerritorySource Source(Vector2 point,TerritoryOwner owner,float radius)
        {
            var go=new GameObject("QA territory");
            go.transform.position=point;
            var source=go.AddComponent<TerritorySource>();
            source.Configure(owner,radius);
            return source;
        }

        CannonProjectile Fire(Vector2 position,Vector2 velocity,int level,TerritoryOwner owner)
        {
            var shell=Object.Instantiate(Prefab("Projectiles/CannonProjectile"),position,Quaternion.identity)
                .GetComponent<CannonProjectile>();
            shell.GetComponent<Rigidbody2D>().gravityScale=0f;
            var stats=new SerializedObject(Prefab("Buildings/CannonTower").GetComponent<BuildingUpgrade>());
            var data=(BuildingUpgradeData)stats.FindProperty("upgradeData").objectReferenceValue;
            var shot=data.GetStats(level);
            shell.Launch(owner,velocity,level,shot.damage,shot.explosionRadius);
            return shell;
        }

        static Vector2[] AvailableNodes(BuildingPlacementController placement) => Read<IList>(placement,"nodes")
            .Cast<object>().Where(node=>!(bool)node.GetType().GetField("Contested").GetValue(node))
            .Select(node=>(Vector2)node.GetType().GetField("Position").GetValue(node)).ToArray();

        static BuildingPlacementController Placement(TerritoryOwner owner) =>
            GameObject.Find(owner+"BuildingPlacement").GetComponent<BuildingPlacementController>();

        static void AtShip(BuildingPlacementController placement) =>
            Move(Read<Transform>(placement,"zeppelin"),Read<Transform>(placement,"ship").position+Vector3.up*.5f);

        static void AtNode(BuildingPlacementController placement,Vector2 point,float height=1f) =>
            Move(Read<Transform>(placement,"zeppelin"),point+Vector2.up*height);

        [UnityTest] public IEnumerator TerritoryAndPurchaseUseOwnershipFootprintsAndSingleCharges()
        {
            Vector2 neutral=new(0f,3f);
            var blueSource=Source(neutral,TerritoryOwner.Blue,1.5f);
            var secondBlue=Source(neutral+Vector2.right,TerritoryOwner.Blue,1.5f);
            Assert.AreEqual(TerritoryCoverage.Blue,territory.GetCoverage(neutral));
            Assert.IsTrue(territory.CanBuildInTerritory(TerritoryOwner.Blue,neutral+Vector2.right*2f));
            var redSource=Source(neutral,TerritoryOwner.Red,1.5f);
            Assert.AreEqual(TerritoryCoverage.Contested,territory.GetCoverage(neutral));
            Assert.IsFalse(territory.CanBuildInTerritory(TerritoryOwner.Blue,neutral));
            Assert.IsFalse(territory.CanBuildInTerritory(TerritoryOwner.Red,neutral));
            Object.DestroyImmediate(blueSource.gameObject);
            Object.DestroyImmediate(secondBlue.gameObject);
            Object.DestroyImmediate(redSource.gameObject);

            var placement=Placement(TerritoryOwner.Blue);
            AtShip(placement);
            var ship=Read<Transform>(placement,"ship").GetComponent<CombatTarget>();
            Assert.IsTrue(ship.OverlapsPlacement(ship.transform.position,Vector2.one*.1f));
            Assert.IsFalse(ship.OverlapsPlacement(ship.transform.position+Vector3.up*.55f,Vector2.one*.1f));
            placement.SelectSlot(0);
            int blue=gold.GetGold(TerritoryOwner.Blue), red=gold.GetGold(TerritoryOwner.Red);
            Assert.IsTrue(placement.TryPurchaseBuilding());
            Assert.IsFalse(placement.TryPurchaseBuilding());
            Assert.AreEqual(blue-20,gold.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(red,gold.GetGold(TerritoryOwner.Red));
            Move(Read<Transform>(placement,"zeppelin"),new Vector2(0f,4f));
            Assert.IsFalse(placement.TryPlaceBuilding());
            Call(placement,"AnimateCarry");
            var preview=Read<GameObject>(placement,"preview");
            Assert.Less(preview.transform.localScale.x,1f);
            var balloonArt=Prefab("Buildings/TerritoryBalloon").GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer=>renderer.enabled && renderer.sprite).Select(renderer=>renderer.sprite.name);
            CollectionAssert.AreEquivalent(balloonArt,preview.GetComponentsInChildren<SpriteRenderer>()
                .Select(renderer=>renderer.sprite.name));
            placement.CancelPurchase();
            placement.CancelPurchase();
            Assert.AreEqual(blue,gold.GetGold(TerritoryOwner.Blue));

            AtShip(placement);
            Assert.IsTrue(placement.TryPurchaseBuilding());
            var node=AvailableNodes(placement).OrderBy(p=>p.x).First();
            var enemy=Source(node,TerritoryOwner.Red,.2f);
            AtNode(placement,node);
            Write(placement,"horizontalCapture",.1f);
            Assert.IsFalse(placement.TryPlaceBuilding(),"Contested node must be rejected at commit.");
            Object.DestroyImmediate(enemy.gameObject);
            AtNode(placement,node);
            Assert.IsTrue(placement.TryPlaceBuilding());
            var balloon=GameObject.Find("Blue_Territory Balloon");
            Assert.AreEqual(2.25f,balloon.GetComponent<TerritorySource>().Radius);
            Assert.IsNull(balloon.GetComponent<BuildingSupport>());
            AtShip(placement);
            Assert.IsTrue(gold.TrySpendGold(TerritoryOwner.Blue,gold.GetGold(TerritoryOwner.Blue)));
            Assert.IsFalse(placement.TryPurchaseBuilding());
            Assert.AreEqual(0,gold.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(red,gold.GetGold(TerritoryOwner.Red));
            yield return null;
        }

        [UnityTest] public IEnumerator ShieldPurchasesForBothOwnersPlaceAndCleanUpRegistries()
        {
            foreach(var owner in new[]{TerritoryOwner.Blue,TerritoryOwner.Red})
            {
                Source(new Vector2(owner == TerritoryOwner.Blue ? -4.8f : 4.8f, -1.8f), owner, 1.6f);
                var placement=Placement(owner);
                AtShip(placement);
                int before=gold.GetGold(owner);
                placement.SelectSlot(3);
                Assert.IsTrue(placement.TryPurchaseBuilding());
                Assert.AreEqual(before-45,gold.GetGold(owner));
                var preview=Read<GameObject>(placement,"preview");
                var prefab = Prefab("Buildings/ShieldTower");
                var shieldArt = prefab.GetComponent<ShieldTower>();
                var parts = prefab.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(renderer => renderer.enabled && renderer.sprite)
                    .Select(renderer => shieldArt.CarrySprite(renderer, owner));
                CollectionAssert.AreEquivalent(parts, preview.GetComponentsInChildren<SpriteRenderer>().Select(r => r.sprite));
                var point=AvailableNodes(placement).OrderBy(n=>Mathf.Abs(n.x)).First();
                AtNode(placement,point);
                Assert.IsTrue(placement.TryPlaceBuilding());
                var tower=ShieldTower.ActiveTowers.Single(t=>t.Owner==owner);
                var footprint=tower.GetComponent<BuildingFootprint>();
                var source=tower.GetComponent<TerritorySource>();
                var actor=tower.GetComponent<BuildingActor>();
                Assert.IsTrue(actor.GetComponent<BuildingSupport>().Initialized);
                Assert.AreEqual(1.5f,source.Radius);
                Assert.IsTrue(BuildingActor.IsRegistered(tower.gameObject.scene.handle,actor.BuildingId));
                Assert.IsTrue(tower.GetComponent<CombatHealth>().ApplyDamage(99));
                Assert.IsFalse(tower.gameObject.activeSelf);
                Assert.IsFalse(tower.GetComponent<CombatHealth>().ApplyDamage(1));
                Assert.AreEqual(0,tower.GetComponent<CombatHealth>().CurrentHealth);
                Assert.AreEqual(DestructionReason.HealthDepleted,actor.Destruction.Value.Reason);
                Assert.IsFalse(TerritorySource.ActiveSources.Contains(source));
                Assert.IsFalse(BuildingFootprint.ActiveBuildings.Contains(footprint));
            }
            yield return null;
        }

        [UnityTest] public IEnumerator PassiveIncomeAndTwoMinesAccumulateAndReleaseDeposits()
        {
            Assert.IsFalse(gold.TrySpendGold(TerritoryOwner.Blue,-1));
            Assert.IsFalse(gold.AddGold(TerritoryOwner.None,1));
            int red=gold.GetGold(TerritoryOwner.Red), blue=gold.GetGold(TerritoryOwner.Blue);
            Write(gold,"incomeTimer",1f);
            Call(gold,"Update");
            Assert.AreEqual(red+1,gold.GetGold(TerritoryOwner.Red));
            Assert.AreEqual(blue+1,gold.GetGold(TerritoryOwner.Blue));
            Write(gold,"enablePassiveIncome",false);
            var deposits=GoldDeposit.ActiveDeposits.OrderBy(d=>d.Position.x).Take(2).ToArray();
            Assert.AreEqual(2,deposits.Length);
            Vector2 Site(GoldDeposit d) => d.Position+Vector2.up*.3f;
            var first=Spawn("Buildings/MiningCamp",Site(deposits[0]),TerritoryOwner.Blue).GetComponent<MiningCamp>();
            var second=Spawn("Buildings/MiningCamp",Site(deposits[1]),TerritoryOwner.Blue).GetComponent<MiningCamp>();
            Assert.IsTrue(deposits.All(d=>d.IsOccupied));
            var duplicate=Spawn("Buildings/MiningCamp",Site(deposits[0]),TerritoryOwner.Blue).GetComponent<MiningCamp>();
            Assert.IsNull(Read<GoldDeposit>(duplicate,"deposit"));
            foreach(var mine in new[]{first,second,duplicate}) { Write(mine,"productionTimer",5f); Call(mine,"Update"); }
            Assert.AreEqual(blue+11,gold.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(red+1,gold.GetGold(TerritoryOwner.Red));
            first.GetComponent<CombatHealth>().ApplyDamage(10);
            Assert.IsFalse(deposits[0].IsOccupied);
            Assert.IsTrue(GoldDeposit.ActiveDeposits.Contains(deposits[0]));
            Assert.IsTrue(Read<GameObject>(deposits[0],"depositVisual").activeSelf);
            var old=gold.GetGold(TerritoryOwner.Blue);
            int x=Mathf.RoundToInt((deposits[1].Position.x-ground.transform.position.x)*64);
            int y=Mathf.RoundToInt((deposits[1].Position.y-ground.transform.position.y)*64);
            ground.ApplyDestruction(x,y,40);
            Write(second,"productionTimer",5f);
            Call(second,"Update");
            Assert.AreEqual(old,gold.GetGold(TerritoryOwner.Blue));
            Assert.IsTrue(deposits[1].IsOccupied,"Unsupported deposit remains claimed until the camp is removed.");
            yield return null;
        }

        [UnityTest] public IEnumerator MiningPlacementRequiresAvailableDepositAndExpandsCapturedPreview()
        {
            var placement=Placement(TerritoryOwner.Blue);
            var deposit=GoldDeposit.ActiveDeposits.OrderBy(d=>d.Position.x).First();
            Source(deposit.Position,TerritoryOwner.Blue,1.5f);
            void Purchase()
            {
                AtShip(placement);
                placement.SelectSlot(1);
                Assert.IsTrue(placement.TryPurchaseBuilding());
            }
            Purchase();
            var nodes = Read<IList>(placement, "nodes").Cast<object>()
                .Where(n => !(bool)n.GetType().GetField("Contested").GetValue(n)).ToArray();
            object NodeDeposit(object n) => n.GetType().GetField("Deposit").GetValue(n);
            var target = nodes.Single(n => ReferenceEquals(NodeDeposit(n), deposit));
            Assert.IsTrue(nodes.All(n => NodeDeposit(n) is GoldDeposit d && GoldDeposit.ActiveDeposits.Contains(d)));
            var point = (Vector2)target.GetType().GetField("Position").GetValue(target);
            Assert.IsTrue(placement.GetComponentsInChildren<SpriteRenderer>()
                .Any(marker=>marker.sprite && marker.sprite.name=="PlacementNode_Gold"));
            var preview=Read<GameObject>(placement,"preview");
            Assert.Less(preview.transform.localScale.x,1f);
            AtNode(placement,point);
            yield return new WaitForSeconds(.5f);
            Assert.That(preview.transform.localScale.x,Is.GreaterThan(.98f));
            Assert.IsTrue(placement.TryPlaceBuilding());
            Assert.IsTrue(deposit.IsOccupied);
            var first=Object.FindFirstObjectByType<MiningCamp>();
            Assert.IsTrue(first.GetComponent<BuildingSupport>().Initialized);
            Purchase();
            AtNode(placement,point);
            Assert.IsFalse(placement.TryPlaceBuilding());
            Assert.IsFalse(Read<IList>(placement, "nodes").Cast<object>().Any(n => ReferenceEquals(NodeDeposit(n), deposit)));
            first.GetComponent<CombatHealth>().ApplyDamage(10);
            Assert.IsFalse(deposit.IsOccupied);
            Assert.IsTrue(placement.TryPlaceBuilding());
            Assert.IsTrue(deposit.IsOccupied);
            yield return null;
        }

        [UnityTest] public IEnumerator PhotoshopCannonMuzzleAndArtFollowEveryAimAcrossLevels()
        {
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                var cannon = Spawn("Buildings/CannonTower", new Vector2(team == TerritoryOwner.Blue ? -3 : 3, 2), team)
                    .GetComponent<CannonTower>();
                var body = cannon.transform.Find("R1 Body").GetComponent<SpriteRenderer>();
                var gear = cannon.transform.Find("R1 TurretPivot/R1 Gear").GetComponent<SpriteRenderer>();
                var bearing = cannon.transform.Find("R1 Bearing");
                Assert.AreEqual("CannonTower_Lv1_" + team + "_Body", body.sprite.name);
                Assert.AreEqual("CannonTower_Lv1_BrassGear", gear.sprite.name);
                Assert.AreEqual(400f, body.sprite.pixelsPerUnit);
                Assert.That(body.sprite.pivot.y, Is.EqualTo(122).Within(.01));
                Assert.AreEqual(Color.white, body.color);
                Assert.IsTrue(body.enabled);
                Assert.IsFalse(cannon.transform.Find("Body").GetComponent<SpriteRenderer>().enabled);
                Assert.AreEqual(new Vector3(0, .48f, 0), cannon.Muzzle.parent.localPosition);
                Assert.AreEqual(new Vector3(.376f, -.004f, 0), cannon.Muzzle.localPosition);

                for (int angle = 0; angle < 360; angle++)
                {
                    cannon.PresentReplica(angle, .7f, 0, 0, false);
                    var expected = cannon.transform.position + new Vector3(0, .48f, 0) +
                        Quaternion.Euler(0, 0, angle) * new Vector3(.376f, -.004f, 0);
                    Assert.That(Vector3.Distance(expected, cannon.Muzzle.position), Is.LessThan(.0001f));
                    Assert.That(Quaternion.Angle(gear.transform.rotation, cannon.Muzzle.rotation), Is.LessThan(.05f));
                    Assert.AreEqual(Quaternion.identity, body.transform.rotation);
                    Assert.AreEqual(Quaternion.identity, bearing.rotation);
                }

                cannon.PresentReplica(team == TerritoryOwner.Blue ? 38 : 142, .7f, 0, 0, false);
                Assert.IsTrue(cannon.TryOccupy(team));
                Call(cannon, "UpdateTrajectory");
                Assert.IsTrue(Read<List<SpriteRenderer>>(cannon,"trajectoryArrows").Any(arrow => arrow.gameObject.activeInHierarchy));
                var spawn = cannon.Muzzle.position;
                Assert.IsTrue(cannon.TryFire(null));
                var projectile = Object.FindObjectsByType<CannonProjectile>(FindObjectsSortMode.None).Single(shot => shot.Owner == team);
                Assert.That(Vector3.Distance(spawn, projectile.transform.position), Is.LessThan(.0001f));
                Assert.AreEqual(5, projectile.Damage);
                Assert.That(projectile.ExplosionRadius, Is.EqualTo(.30f));
                gold.AddGold(team,150);
                for (int level = 2; level <= 3; level++)
                {
                    Assert.IsTrue(cannon.TryUpgrade(team,gold));
                    Assert.AreEqual(level,cannon.CurrentLevel);
                    Assert.AreEqual(new Vector3(0,.48f,0),cannon.Muzzle.parent.localPosition);
                    Assert.AreEqual(new Vector3(.376f,-.004f,0),cannon.Muzzle.localPosition);
                    Assert.IsTrue(body.enabled);
                    Assert.IsTrue(gear.enabled);
                    Assert.IsFalse(cannon.transform.Find("Body").GetComponent<SpriteRenderer>().enabled);
                }
            }
            yield return null;
        }

        [UnityTest] public IEnumerator LevelOneFlightArtMatchesTeamAndVelocityWithoutChangingShotGeometry()
        {
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                var shell = Fire(new Vector2(0, 3), team == TerritoryOwner.Blue ? Vector2.right : Vector2.left, 1, team);
                var visual = shell.GetComponentInChildren<SpriteRenderer>();
                Assert.AreEqual("CannonProjectile_Lv1_" + team, visual.sprite.name);
                Assert.AreEqual(400f, visual.sprite.pixelsPerUnit);
                Assert.AreEqual(Vector3.one,visual.transform.localScale);
                Assert.That(visual.sprite.rect.height,Is.EqualTo(515));
                Assert.That(visual.sprite.bounds.size.y * shell.transform.localScale.y,Is.EqualTo(.18025f).Within(.0001f));
                Assert.That(Vector3.Dot(visual.transform.right, team == TerritoryOwner.Blue ? Vector3.right : Vector3.left),
                    Is.GreaterThan(.999f));
                Assert.That(shell.transform.localScale.x, Is.EqualTo(.14f).Within(.0001f));
                Assert.That(CannonProjectile.RadiusForLevel(shell.CollisionRadius, 1), Is.EqualTo(.07f).Within(.0001f));
                Object.Destroy(shell.gameObject);
            }

            var replica = Object.Instantiate(Prefab("Projectiles/CannonProjectile")).GetComponent<CannonProjectile>();
            var renderer = replica.GetComponentInChildren<SpriteRenderer>();
            replica.PresentShot(new BattleShotView
            {
                Phase = BattleShotPhase.Spawn, Level = 2, Team = (byte)TerritoryOwner.Red, Velocity = Vector2.left
            });
            Assert.AreEqual("CannonProjectile_Lv1_Red", renderer.sprite.name);
            Assert.That(replica.transform.localScale.x,Is.EqualTo(.18f).Within(.0001f));
            replica.PresentShot(new BattleShotView
            {
                Phase = BattleShotPhase.ShieldPause, Level = 1, Team = (byte)TerritoryOwner.Red,
                Velocity = Vector2.down, Pause = .12f
            });
            Assert.AreEqual("CannonProjectile_Lv1_Red", renderer.sprite.name);
            Assert.That(Vector3.Dot(renderer.transform.right, Vector3.down), Is.GreaterThan(.999f));
            Object.Destroy(replica.gameObject);
            yield return null;
        }

        [UnityTest] public IEnumerator ShieldMatrixAndPreviewRespectSeparatePhysicalContacts()
        {
            gold.AddGold(TerritoryOwner.Blue,2000);
            uint initial=ground.Mask.Checksum();
            for(int shieldLevel=1;shieldLevel<=3;shieldLevel++)
            for(int shotLevel=1;shotLevel<=3;shotLevel++)
            for(int broken=0;broken<=1;broken++)
            {
                var tower=Spawn("Buildings/ShieldTower",new Vector2(0,2.5f),TerritoryOwner.Blue).GetComponent<ShieldTower>();
                Assert.IsTrue(tower.TryOccupy(TerritoryOwner.Blue));
                while(tower.CurrentLevel<shieldLevel) Assert.IsTrue(tower.TryUpgrade(TerritoryOwner.Blue,gold));
                Assert.AreEqual(0,tower.RemainingLayers);
                Assert.IsTrue(tower.TryFire(null));
                Assert.IsFalse(tower.TryFire(null));
                var layers=tower.GetComponentsInChildren<ShieldLayer>();
                Assert.AreEqual(shieldLevel+1,layers.Length);
                if(broken==1) Assert.IsTrue(layers[0].TryBreak());
                var origin=(Vector2)Read<Transform>(tower,"shieldOrigin").position;
                Vector2 start=origin+Vector2.right*2.45f;
                Physics2D.SyncTransforms();
                var prediction=new CannonBallistics();
                var virtualBreaks=new HashSet<ShieldLayer>();
                Vector2 p=start,v=Vector2.left*6;
                int level=shotLevel;
                for(int i=0;i<40 && !prediction.StepShielded(tower.gameObject.scene,TerritoryOwner.Red,
                    ref p,ref v,Vector2.zero,.09f,Step,ref level,virtualBreaks,out _);i++) { }
                int expected=Mathf.Min(shotLevel,shieldLevel+1-broken);
                Assert.AreEqual(expected,virtualBreaks.Count);
                Assert.AreEqual(broken,layers.Count(l=>!l.IsIntact),"Preview cannot consume physical layers.");

                var shell=Fire(start,Vector2.left*6,shotLevel,TerritoryOwner.Red);
                int transitions=0;
                for(int i=0;i<80 && !Read<bool>(shell,"hasExploded");i++)
                {
                    int before=shell.CurrentLevel;
                    Call(shell,"FixedUpdate");
                    if(shell.CurrentLevel==before) continue;
                    transitions++;
                    Assert.AreEqual(before-1,shell.CurrentLevel);
                    Assert.AreEqual(transitions+broken,layers.Count(l=>!l.IsIntact));
                    if(shell.CurrentLevel==0) break;
                    if (shell.CurrentLevel == 1)
                        Assert.AreEqual("CannonProjectile_Lv1_Red", shell.GetComponentInChildren<SpriteRenderer>().sprite.name);
                    int[] damage={0,5,7,10};
                    float[] radius={0,.30f,.45f,.60f};
                    Assert.AreEqual(damage[shell.CurrentLevel],shell.Damage);
                    Assert.AreEqual(radius[shell.CurrentLevel],shell.ExplosionRadius);
                    float pause=Read<float>(shell,"shieldPauseRemaining");
                    Assert.Greater(pause,0f);
                    Vector2 stopped=Read<Vector2>(shell,"position");
                    for(int tick=0;tick<Mathf.CeilToInt(pause/Time.fixedDeltaTime);tick++)
                    {
                        Call(shell,"FixedUpdate");
                        Assert.AreEqual(stopped,Read<Vector2>(shell,"position"));
                        Assert.AreEqual(Vector2.left*6,Read<Vector2>(shell,"velocity"));
                        Assert.AreEqual(transitions+broken,layers.Count(l=>!l.IsIntact));
                    }
                }
                Assert.AreEqual(expected,transitions);
                Assert.IsTrue(Read<bool>(shell,"hasExploded"));
                Assert.That(Vector2.Distance(p,Read<Vector2>(shell,"position")),Is.LessThan(.001f),
                    "Preview and real simulation must reach the same sweep contact within subpixel tolerance.");
                Assert.AreEqual(initial,ground.Mask.Checksum());
                Object.DestroyImmediate(shell.gameObject);
                Object.DestroyImmediate(tower.gameObject);
            }
            yield return null;
        }

        [UnityTest] public IEnumerator PhotoshopShieldArtKeepsVisualAndGameplayPivotsAndEachArcTracksItsCollider()
        {
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                var tower=Spawn("Buildings/ShieldTower",new Vector2(team == TerritoryOwner.Blue ? -4 : 4,2),team).GetComponent<ShieldTower>();
                var dishPivot=tower.transform.Find("PS DishPivot");
                var scissor=tower.transform.Find("PS Scissor");
                var origin=Read<Transform>(tower,"shieldOrigin");
                Assert.AreEqual(new Vector3(0,.395f,0),dishPivot.localPosition);
                Assert.AreEqual(new Vector3(0,.25f,0),origin.localPosition);
                Assert.AreEqual("ShieldTower_Lv1_" + team + "_Dish",
                    dishPivot.GetComponentInChildren<SpriteRenderer>().sprite.name);
                Assert.IsTrue(tower.TryOccupy(team));
                for (int angle=0;angle<360;angle++)
                {
                    var rotation=Quaternion.Euler(0,0,angle);
                    tower.AdjustAim(rotation * Vector3.right, 6f);
                    Assert.That(Quaternion.Angle(rotation,dishPivot.rotation),Is.LessThan(.1f));
                    Assert.AreEqual(new Vector3(0,.395f,0),dishPivot.localPosition);
                    Assert.AreEqual(Quaternion.identity,scissor.rotation);
                }
                Assert.IsTrue(tower.TryFire(null));
                gold.AddGold(team,200);
                var layers=Read<List<ShieldLayer>>(tower,"layers");
                for (int level=1;level<=3;level++)
                {
                    Assert.AreEqual(level+1,layers.Count);
                    for (int i=0;i<layers.Count;i++)
                    {
                        var layer=layers[i];
                        var edge=layer.GetComponent<EdgeCollider2D>();
                        var arc=layer.GetComponentInChildren<SpriteRenderer>(true);
                        Assert.AreEqual(origin,layer.transform.parent);
                        Assert.AreEqual("ShieldLayer_"+team,arc.sprite.name);
                        Assert.AreEqual(400f,arc.sprite.pixelsPerUnit);
                        Assert.That(arc.sprite.pivot.x,Is.EqualTo(1f).Within(.005f));
                        Assert.AreEqual(Vector3.zero,arc.transform.localPosition);
                        Assert.That(Quaternion.Angle(dishPivot.rotation,arc.transform.rotation),Is.LessThan(.05f));
                        Assert.That(edge.points[edge.pointCount/2].x,Is.EqualTo(2f-i*.1f).Within(.0001f));
                        Assert.That(arc.transform.localScale.x*2f,Is.EqualTo(edge.points[edge.pointCount/2].magnitude).Within(.0001f));
                        Assert.That(Vector2.Angle(edge.points[0],edge.points[edge.pointCount-1]),Is.EqualTo(90f).Within(.01f));
                    }
                    if (level==1) Assert.IsTrue(layers[0].TryBreak());
                    Assert.IsFalse(layers[0].gameObject.activeSelf);
                    if (level<3) Assert.IsTrue(tower.TryUpgrade(team,gold));
                }
            }
            yield return null;
        }

        [UnityTest] public IEnumerator ActiveShieldUpgradesOnlyAddTheNewInnerLayer()
        {
            var tower=Spawn("Buildings/ShieldTower",new Vector2(0,2.5f),TerritoryOwner.Blue).GetComponent<ShieldTower>();
            Assert.IsFalse(tower.TryOccupy(TerritoryOwner.Red));
            Assert.IsTrue(tower.TryOccupy(TerritoryOwner.Blue));
            foreach(var direction in new[]{Vector2.up,Vector2.left,Vector2.down,Vector2.right})
                tower.AdjustAim(direction,4f);
            Assert.That(tower.AimAngle,Is.EqualTo(0f).Within(.01));
            tower.AdjustAim(Vector2.up,4f);
            Assert.IsTrue(tower.TryFire(null));
            tower.Release();
            float cooldown=tower.CooldownRemaining;
            var layers=Read<List<ShieldLayer>>(tower,"layers");
            var outer=layers[0];
            Assert.That(outer.GetComponent<EdgeCollider2D>().points[0].magnitude,Is.EqualTo(2f).Within(.001));
            float activeAngle=Read<float>(tower,"activeAngle");
            Assert.IsTrue(outer.TryBreak());
            int goldBefore=gold.GetGold(TerritoryOwner.Blue);
            var upgrade=tower.GetComponent<BuildingUpgrade>();
            Assert.IsTrue(upgrade.TryUpgrade(TerritoryOwner.Blue,gold));
            Assert.AreEqual(goldBefore-45,gold.GetGold(TerritoryOwner.Blue));
            Assert.AreEqual(2,tower.RemainingLayers);
            Assert.IsFalse(outer.IsIntact);
            foreach(var layer in layers) if(layer.IsIntact) layer.TryBreak();
            Assert.IsFalse(upgrade.TryUpgrade(TerritoryOwner.Blue,gold),"Insufficient gold must preserve the level.");
            gold.AddGold(TerritoryOwner.Blue,100);
            Assert.IsTrue(upgrade.TryUpgrade(TerritoryOwner.Blue,gold));
            Assert.AreEqual(1,tower.RemainingLayers);
            Assert.AreEqual(activeAngle,Read<float>(tower,"activeAngle"));
            Assert.AreEqual(cooldown,tower.CooldownRemaining);
            Assert.That(layers[3].GetComponent<EdgeCollider2D>().points[0].magnitude,Is.EqualTo(1.7f).Within(.001));
            var left=gold.GetGold(TerritoryOwner.Blue);
            Assert.IsFalse(upgrade.TryUpgrade(TerritoryOwner.Blue,gold));
            Assert.AreEqual(left,gold.GetGold(TerritoryOwner.Blue));

            Assert.IsTrue(tower.TryOccupy(TerritoryOwner.Blue));
            Assert.IsFalse(tower.TryFire(null));
            Write(tower,"cooldownRemaining",0f);
            Assert.IsTrue(tower.TryFire(null));
            Assert.AreEqual(4,tower.RemainingLayers);
            var rebuilt=layers.ToArray();
            tower.GetComponent<CombatHealth>().ApplyDamage(90);
            Assert.IsTrue(rebuilt.All(l=>!l.IsIntact));
            Assert.IsFalse(ShieldTower.ActiveTowers.Contains(tower));
            yield return null;
        }

        [UnityTest] public IEnumerator SweptDirectHitsOnlyDamageTheEnemyAndNeverChangeTerrain()
        {
            var ally=Spawn("Buildings/TerritoryBalloon",new Vector2(-2f,2.5f),TerritoryOwner.Blue).GetComponent<CombatHealth>();
            var enemy=Spawn("Buildings/MiningCamp",new Vector2(0,2.5f),TerritoryOwner.Red).GetComponent<CombatHealth>();
            var neighbour=Spawn("Buildings/MiningCamp",new Vector2(.8f,2.5f),TerritoryOwner.Red).GetComponent<CombatHealth>();
            uint before=ground.Mask.Checksum();
            Move(Read<Transform>(Placement(TerritoryOwner.Red),"zeppelin"),new Vector2(-1,2.5f));
            var shell=Fire(new Vector2(-3,2.5f),Vector2.right*220,1,TerritoryOwner.Blue);
            for(int i=0;i<3;i++) Call(shell,"FixedUpdate");
            Assert.AreEqual(5,ally.CurrentHealth);
            Assert.AreEqual(5,enemy.CurrentHealth);
            Assert.AreEqual(10,neighbour.CurrentHealth);
            Assert.AreEqual(before,ground.Mask.Checksum());

            var ships=Object.FindObjectsByType<CombatHealth>(FindObjectsSortMode.None).Where(h=>h.MaxHealth==30).ToArray();
            var redShip=ships.Single(h=>h.Owner==TerritoryOwner.Red);
            var blueShip=ships.Single(h=>h.Owner==TerritoryOwner.Blue);
            var shipShell=Fire((Vector2)redShip.transform.position+Vector2.right*1.8f,Vector2.left*100,2,TerritoryOwner.Blue);
            Call(shipShell,"FixedUpdate");
            Assert.AreEqual(23,redShip.CurrentHealth);
            Assert.AreEqual(30,blueShip.CurrentHealth);
            Assert.AreEqual(before,ground.Mask.Checksum());

            var impact=Fire(new Vector2(.5f,0f),Vector2.down*100,1,TerritoryOwner.Blue);
            Call(impact,"FixedUpdate");
            Assert.AreNotEqual(before,ground.Mask.Checksum());
            Assert.AreEqual(5,enemy.CurrentHealth);
            var expiring=Fire(new Vector2(0,4),Vector2.zero,1,TerritoryOwner.Blue);
            Write(expiring,"remainingLifetime",.001f);
            Call(expiring,"FixedUpdate");
            yield return null;
            Assert.IsTrue(expiring==null);
        }

        [UnityTest] public IEnumerator BothPlayersDockFireAndRestoreVisualsWithoutBuying()
        {
            var blue=Placement(TerritoryOwner.Blue);
            var red=Placement(TerritoryOwner.Red);
            var blueZeppelin=Read<Transform>(blue,"zeppelin");
            var redZeppelin=Read<Transform>(red,"zeppelin");
            var cannon=Spawn("Buildings/CannonTower",Read<Transform>(blue,"ship").position+Vector3.up*.35f,TerritoryOwner.Blue).GetComponent<CannonTower>();
            var farther=Spawn("Buildings/CannonTower",cannon.transform.position+Vector3.right*.35f,TerritoryOwner.Blue).GetComponent<CannonTower>();
            var shield=Spawn("Buildings/ShieldTower",Read<Transform>(red,"ship").position+Vector3.up*.35f,TerritoryOwner.Red).GetComponent<ShieldTower>();
            var blueDock=blueZeppelin.GetComponent<ZeppelinTowerController>();
            var redDock=redZeppelin.GetComponent<ZeppelinTowerController>();
            var blueParts = blueZeppelin.GetComponentsInChildren<SpriteRenderer>(true);
            var redParts = redZeppelin.GetComponentsInChildren<SpriteRenderer>(true);
            var bluePartStates = blueParts.Select(r => r.enabled).ToArray();
            var redPartStates = redParts.Select(r => r.enabled).ToArray();
            var initialBackground=InputSystem.settings.backgroundBehavior;
            var initialRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            IEnumerator Press(params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                yield return null; yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null; yield return null;
            }
            try
            {
                Move(blueZeppelin,shield.DockPoint.position);
                Call(blueDock,"RefreshNearby");
                Call(blueDock,"TryDock");
                Assert.IsFalse(blueDock.IsDocked);
                Move(blueZeppelin,cannon.DockPoint.position);
                blue.SelectSlot(0);
                Assert.IsTrue(blue.TryPurchaseBuilding());
                Call(blueDock,"RefreshNearby");Call(blueDock,"TryDock");
                Assert.IsFalse(blueDock.IsDocked);
                blue.CancelPurchase();
                Move(redZeppelin,shield.DockPoint.position);
                yield return null;
                Call(blueDock,"RefreshNearby");Call(redDock,"RefreshNearby");
                yield return null;yield return null;
                var interaction=cannon.GetComponent<TowerInteractionView>();
                var highlight=Read<SpriteRenderer>(interaction,"highlight");
                Assert.IsTrue(highlight.gameObject.activeInHierarchy);
                Assert.IsTrue(Read<TMPro.TextMeshPro>(interaction,"prompts").gameObject.activeInHierarchy);
                float near=highlight.transform.localScale.x;
                Call(blueDock,"TryDock");Call(redDock,"TryDock");
                Assert.AreEqual(cannon,blueDock.DockedTower);
                Assert.AreEqual(shield,redDock.DockedShield);
                Assert.IsFalse(farther.IsOccupied);
                Assert.IsTrue(blueZeppelin.GetComponentsInChildren<SpriteRenderer>().All(v=>!v.enabled));
                Assert.IsTrue(redZeppelin.GetComponentsInChildren<SpriteRenderer>().All(v=>!v.enabled));
                Assert.IsFalse(blueZeppelin.GetComponent<ZeppelinLocalInput>().enabled);
                Assert.IsFalse(redZeppelin.GetComponent<ZeppelinLocalInput>().enabled);
                yield return null; yield return null;
                Assert.Greater(highlight.transform.localScale.x,near);

                float startingAngle=cannon.AimAngle;
                yield return Press(Key.W,Key.UpArrow);
                Assert.AreNotEqual(startingAngle,cannon.AimAngle);
                int b=gold.GetGold(TerritoryOwner.Blue),r=gold.GetGold(TerritoryOwner.Red);
                yield return Press(Key.Space,Key.Enter);
                Assert.IsFalse(blueDock.IsDocked);
                Assert.IsFalse(redDock.IsDocked);
                Assert.Greater(cannon.CooldownRemaining,0f);
                Assert.Greater(shield.CooldownRemaining,0f);
                Assert.IsFalse(blue.IsCarrying);
                Assert.IsFalse(red.IsCarrying);
                Assert.GreaterOrEqual(gold.GetGold(TerritoryOwner.Blue),b);
                Assert.GreaterOrEqual(gold.GetGold(TerritoryOwner.Red),r);
                CollectionAssert.AreEqual(bluePartStates, blueParts.Select(r => r.enabled));
                CollectionAssert.AreEqual(redPartStates, redParts.Select(r => r.enabled));
                Assert.IsTrue(blueZeppelin.GetComponent<ZeppelinLocalInput>().enabled);
                Assert.IsTrue(redZeppelin.GetComponent<ZeppelinLocalInput>().enabled);
                Assert.IsTrue(Read<TMPro.TextMeshPro>(interaction,"counter").gameObject.activeInHierarchy);
                Call(blueDock,"RefreshNearby");Call(blueDock,"TryDock");
                Assert.IsFalse(blueDock.IsDocked,"The nearest tower is on cooldown.");

                gold.AddGold(TerritoryOwner.Blue,100);
                var fired=Object.FindFirstObjectByType<CannonProjectile>();
                Assert.IsNotNull(fired,"A successful fire must have spawned a shot.");
                Assert.AreEqual(1,fired.SourceLevel);
                var originalDamage=fired.Damage;
                var originalRadius=fired.ExplosionRadius;
                cannon.GetComponent<CombatHealth>().ApplyDamage(4);
                yield return Press(Key.LeftShift);
                Assert.AreEqual(2,cannon.CurrentLevel);
                Assert.AreEqual(16,cannon.GetComponent<CombatHealth>().CurrentHealth);
                Assert.IsTrue(fired);
                Assert.AreEqual(originalDamage,fired.Damage);
                Assert.AreEqual(originalRadius,fired.ExplosionRadius);
                Write(cannon,"cooldownRemaining",0f);
                Move(blueZeppelin,cannon.DockPoint.position);
                Call(blueDock,"RefreshNearby");Call(blueDock,"TryDock");
                Assert.IsTrue(blueDock.IsDocked);
                cannon.GetComponent<CombatHealth>().ApplyDamage(100);
                yield return null;yield return null;
                Assert.IsFalse(blueDock.IsDocked);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior=initialBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode=initialRouting;
            }
        }

        [UnityTest] public IEnumerator CannonAimAcceleratesAndUsesEachLevelsSpeedCap()
        {
            var cannon=Spawn("Buildings/CannonTower",new Vector2(0,2.5f),TerritoryOwner.Blue).GetComponent<CannonTower>();
            gold.AddGold(TerritoryOwner.Blue,180);
            Assert.IsTrue(cannon.TryOccupy(TerritoryOwner.Blue));
            for(int level=1;level<=3;level++)
            {
                foreach(var input in new[]{Vector2.right,Vector2.up,Vector2.left,Vector2.down})
                {
                    Write(cannon,"normalizedAim",Vector2.zero);
                    Call(cannon,"ResetAimInput");
                    cannon.AdjustAim(input,.1f);
                    float first=cannon.CurrentProjectileSpeed;
                    for(int i=0;i<6;i++) cannon.AdjustAim(input,.1f);
                    float before=cannon.CurrentProjectileSpeed;
                    cannon.AdjustAim(input,.1f);
                    Assert.Greater(cannon.CurrentProjectileSpeed-before,first);
                    cannon.AdjustAim(input,5f);
                    Assert.That(cannon.CurrentProjectileSpeed,Is.EqualTo(new[]{5.5f,8.5f,12.5f}[level-1]).Within(.001f));
                    Assert.Less(Vector2.Angle(cannon.Muzzle.right,input),.05f);
                }
                if(level<3) Assert.IsTrue(cannon.TryUpgrade(TerritoryOwner.Blue,gold));
            }
            Call(cannon,"UpdateTrajectory");
            var renderers=cannon.GetComponentsInChildren<SpriteRenderer>();
            Assert.IsTrue(renderers.Any(r=>r.gameObject.activeInHierarchy && r.color.g>r.color.r && r.color.g>r.color.b));
            var impact=Read<SpriteRenderer>(cannon,"impactMarker");
            Assert.IsTrue(impact==null || !impact.gameObject.activeInHierarchy);
            yield return null;
        }

        [UnityTest] public IEnumerator FriendlyShotPassesRaisedShieldWithoutConsumingLayers()
        {
            var tower=Spawn("Buildings/ShieldTower",new Vector2(0,2.5f),TerritoryOwner.Blue).GetComponent<ShieldTower>();
            Assert.IsTrue(tower.TryOccupy(TerritoryOwner.Blue));
            Assert.IsTrue(tower.TryFire(null));
            var layers=tower.GetComponentsInChildren<ShieldLayer>();
            var pos=(Vector2)Read<Transform>(tower,"shieldOrigin").position+Vector2.right*2.3f;
            var projectile=Fire(pos,Vector2.left*8,3,TerritoryOwner.Blue);
            for(int i=0;i<24;i++) Call(projectile,"FixedUpdate");
            Assert.AreEqual(3,projectile.CurrentLevel);
            Assert.IsTrue(layers.All(l=>l.IsIntact));
            Assert.Less(Read<Vector2>(projectile,"position").x,0f);
            Assert.AreEqual(15,tower.GetComponent<CombatHealth>().CurrentHealth);
            yield return null;
        }

        [UnityTest] public IEnumerator ActualCannonPlacementFallsWithItsTerritoryAndReleasesFootprint()
        {
            var placement=Placement(TerritoryOwner.Blue);
            var source=Source(new Vector2(0,-.5f),TerritoryOwner.Blue,2.5f);
            AtShip(placement);
            placement.SelectSlot(2);
            Assert.IsTrue(placement.TryPurchaseBuilding());
            var node=AvailableNodes(placement).OrderBy(p=>Mathf.Abs(p.x)).First();
            Assert.That(node.x,Is.EqualTo(0).Within(.001f));
            var blocker=Spawn("Buildings/CannonTower",node,TerritoryOwner.Blue);
            Call(placement,"RefreshNodes");
            Assert.IsFalse(AvailableNodes(placement).Any(p=>Vector2.Distance(p,node)<.01f));
            Object.DestroyImmediate(blocker);
            AtNode(placement,node);
            Assert.IsTrue(placement.TryPlaceBuilding());
            var actor=Object.FindFirstObjectByType<CannonTower>().GetComponent<BuildingActor>();
            var support=actor.GetComponent<BuildingSupport>();
            var buildingSource=actor.GetComponent<TerritorySource>();
            Object.DestroyImmediate(source.gameObject);
            Assert.AreEqual(1.5f,buildingSource.Radius);
            var origin=actor.transform.position;
            ground.ApplyDestruction(400,236,45);
            Assert.AreEqual(BuildingPhase.Falling,support.Phase);
            for(int i=0;i<200 && support.Phase is BuildingPhase.Falling or BuildingPhase.Settling;i++) support.Step(.02f);
            Assert.AreEqual(BuildingPhase.Grounded,support.Phase);
            Assert.Less(actor.transform.position.y,origin.y);
            Assert.AreEqual(origin.x,buildingSource.Center.x);
            Assert.AreEqual(actor.transform.position.y,buildingSource.Center.y);
            Assert.IsTrue(TerritorySource.ActiveSources.Contains(buildingSource));
            actor.GetComponent<CombatHealth>().ApplyDamage(100);
            Assert.IsFalse(TerritorySource.ActiveSources.Contains(buildingSource));
            yield return null;
        }

    }
}
#endif
