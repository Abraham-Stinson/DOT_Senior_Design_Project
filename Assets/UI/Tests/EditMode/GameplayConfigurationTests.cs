using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;
using PirateGame.Gameplay.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public class GameplayConfigurationTests
    {
        const string Prefabs = "Assets/Gameplay/Prefabs/";

        [Test]
        public void GoldDepositsHaveStableLevel01IdsAndResourceGroundingDefaults()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Gameplay/Scenes/Level_01.unity");
            try
            {
                var deposits = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<GoldDeposit>(true))
                    .OrderBy(deposit => deposit.transform.position.x).ToArray();
                CollectionAssert.AreEqual(new[] { 1, 2, 3 }, deposits.Select(deposit => deposit.DepositId).ToArray());
                foreach (var deposit in deposits)
                {
                    var contact = new SerializedObject(deposit.GetComponent<TerrainDepositContact>());
                    Assert.That(contact.FindProperty("maximumSlope").floatValue, Is.EqualTo(60f));
                    Assert.That(contact.FindProperty("visualEmbedDepth").floatValue, Is.EqualTo(.03f));
                    Assert.That(contact.FindProperty("settlingSeconds").floatValue, Is.EqualTo(.20f));
                    Assert.IsNull(deposit.GetComponent<Rigidbody2D>());
                    Assert.IsNull(deposit.GetComponent<CombatTarget>());
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase("CannonTower", 40f)]
        [TestCase("ShieldTower", 40f)]
        [TestCase("MiningCamp", 35f)]
        public void GroundedPrefabAuthorsSlopeLimitsAndArtOnlyEmbedding(string name, float maxSlope)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Buildings/" + name + ".prefab");
            var data = new SerializedObject(prefab.GetComponent<BuildingFootprint>());
            Assert.That(data.FindProperty("maximumSlope").floatValue, Is.EqualTo(maxSlope));
            Assert.That(data.FindProperty("minimumGroundSupport").floatValue, Is.EqualTo(.65f));
            Assert.That(data.FindProperty("settlingSeconds").floatValue, Is.EqualTo(.20f));
            Assert.That(data.FindProperty("visualEmbedDepth").floatValue, Is.InRange(.03f, .06f));
            var baseArt = (SpriteRenderer)data.FindProperty("groundBaseVisual").objectReferenceValue;
            Assert.IsNotNull(baseArt);
            Assert.AreNotSame(prefab.transform, baseArt.transform);
            Assert.IsNull(prefab.GetComponent<TerrainFootingVisual>());
        }

        [Test]
        public void Level01SerializesBothPlayersPurchaseAndTerritorySettings()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Gameplay/Scenes/Level_01.unity");
            try
            {
                var roots = scene.GetRootGameObjects();
                var placements = roots.SelectMany(g => g.GetComponentsInChildren<BuildingPlacementController>(true)).ToArray();
                Assert.AreEqual(2, placements.Length);
                var shield = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Buildings/ShieldTower.prefab");
                foreach (var placement in placements)
                {
                    var data = new SerializedObject(placement);
                    Assert.AreEqual(1.5f,data.FindProperty("normalBuildingTerritoryRadius").floatValue);
                    var slots = data.FindProperty("slots");
                    for (int index = 0; index < 4; index++)
                    {
                        var slot = slots.GetArrayElementAtIndex(index);
                        Assert.IsNotNull(slot.FindPropertyRelative("prefab").objectReferenceValue);
                        Assert.AreEqual(new[] {20,15,45,45}[index],slot.FindPropertyRelative("cost").intValue);
                    }
                    Assert.AreSame(shield,slots.GetArrayElementAtIndex(3).FindPropertyRelative("prefab").objectReferenceValue);
                    Assert.AreEqual(2.25f,slots.GetArrayElementAtIndex(0).FindPropertyRelative("territoryRadius").floatValue);
                }
                var economy = new SerializedObject(roots.SelectMany(g=>g.GetComponentsInChildren<GoldEconomy>()).Single());
                Assert.AreEqual(100,economy.FindProperty("blueStartingGold").intValue);
                Assert.AreEqual(100,economy.FindProperty("redStartingGold").intValue);
                Assert.AreEqual(1,economy.FindProperty("goldPerSecond").intValue);
                Assert.IsTrue(economy.FindProperty("enablePassiveIncome").boolValue);
                Assert.AreEqual(.75f,roots.SelectMany(g=>g.GetComponentsInChildren<TerritorySystem>()).Single().GridSpacing);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [TestCase("Campaign_01")]
        [TestCase("Campaign_02")]
        [TestCase("Campaign_03")]
        [TestCase("Competitive_01")]
        public void BattlefieldsUseTheSameWorldPlacementGrid(string name)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/Gameplay/Scenes/{name}.unity");
            try
            {
                var grid = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TerritorySystem>()).Single();
                Assert.AreEqual(.75f, grid.GridSpacing);
                Assert.AreEqual(Vector2.zero, grid.GridOrigin);
                Assert.AreEqual(Vector3.one, grid.transform.lossyScale);
                Assert.AreEqual(new Vector2(.75f, -1.5f), grid.SnapToGrid(new Vector2(.89f, -1.48f)));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void PrefabCombatAndEconomyDataMatchesApprovedValues()
        {
            GameObject Prefab(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + path + ".prefab");
            var ship=Prefab("Players/Ship");
            var balloon=Prefab("Buildings/TerritoryBalloon");
            var camp=Prefab("Buildings/MiningCamp");
            Assert.AreEqual(2.75f,ship.GetComponentInChildren<TerritorySource>().Radius);
            Assert.AreEqual(2.25f,balloon.GetComponent<TerritorySource>().Radius);
            Assert.AreEqual(30,new SerializedObject(ship.GetComponent<CombatHealth>()).FindProperty("baseMaxHealth").intValue);
            Assert.AreEqual(5,new SerializedObject(balloon.GetComponent<CombatHealth>()).FindProperty("baseMaxHealth").intValue);
            Assert.AreEqual(10,new SerializedObject(camp.GetComponent<CombatHealth>()).FindProperty("baseMaxHealth").intValue);
            var mining=new SerializedObject(camp.GetComponent<MiningCamp>());
            Assert.AreEqual(5,mining.FindProperty("goldPerCycle").intValue);
            Assert.AreEqual(5f,mining.FindProperty("productionInterval").floatValue);
            var cannon=new SerializedObject(Prefab("Buildings/CannonTower").GetComponent<CannonTower>());
            Assert.IsTrue(cannon.FindProperty("showTrajectory").boolValue);
            Assert.IsFalse(cannon.FindProperty("showImpactPreview").boolValue);
            var shield=new SerializedObject(Prefab("Buildings/ShieldTower").GetComponent<ShieldTower>());
            Assert.AreEqual(2f,shield.FindProperty("outerRadius").floatValue);
            Assert.AreEqual(90f,shield.FindProperty("coverageAngle").floatValue);
            Assert.Greater(shield.FindProperty("layerSpacing").floatValue,0f);
            var projectile=new SerializedObject(Prefab("Projectiles/CannonProjectile").GetComponent<CannonProjectile>());
            Assert.Greater(projectile.FindProperty("shieldHitPause").floatValue,0f);
        }

        [Test]
        public void GameplayArtAndNetworkZeppelinVariantsResolve()
        {
            string[] prefabs = {
                "Players/Ship", "Players/Zeppelin", "Players/NetworkZeppelin", "Players/NetworkZeppelinBlue",
                "Players/NetworkZeppelinRed", "Buildings/TerritoryBalloon", "Buildings/MiningCamp",
                "Buildings/CannonTower", "Buildings/ShieldTower", "Projectiles/CannonProjectile", "Resources/GoldDeposits"
            };
            var assets = prefabs.ToDictionary(path=>path,path=>AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+path+".prefab"));
            foreach (var entry in assets)
            {
                Assert.IsNotNull(entry.Value,entry.Key);
                foreach (var child in entry.Value.GetComponentsInChildren<Transform>(true))
                    Assert.Zero(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject),entry.Key+"/"+child.name);
                foreach (var renderer in entry.Value.GetComponentsInChildren<SpriteRenderer>())
                {
                    Assert.IsNotNull(renderer.sprite,entry.Key+"/"+renderer.name);
                    Assert.That(AssetDatabase.GetAssetPath(renderer.sprite),Does.StartWith("Assets/Gameplay/Art/"));
                }
            }
            var zeppelin=assets["Players/Zeppelin"];
            var inherited=assets["Players/NetworkZeppelin"];
            var registered=AssetDatabase.LoadAllAssetsAtPath("Assets/DefaultPrefabObjects.asset")
                .Single(asset=>asset.GetType().Name=="DefaultPrefabObjects");
            var spawnables=new SerializedObject(registered).FindProperty("_prefabs");
            var baseRenderer=zeppelin.transform.Find("AirTenderVisualRoot/Envelope").GetComponent<SpriteRenderer>();
            Assert.AreEqual(400,baseRenderer.sprite.pixelsPerUnit);
            foreach (var path in prefabs.Where(p=>p.StartsWith("Players/NetworkZeppelin")))
            {
                var variant=assets[path];
                Assert.AreEqual(PrefabAssetType.Variant,PrefabUtility.GetPrefabAssetType(variant));
                Assert.AreSame(variant==inherited ? zeppelin : inherited,PrefabUtility.GetCorrespondingObjectFromSource(variant));
                var renderer=variant.transform.Find("AirTenderVisualRoot/Envelope").GetComponent<SpriteRenderer>();
                Assert.AreSame(baseRenderer.sprite,renderer.sprite);
                Assert.IsTrue(new SerializedObject(variant.GetComponent<ClassicPirateArt>())
                    .FindProperty("redByDefault").boolValue==path.EndsWith("Red"));
                Assert.IsNotNull(variant.transform.Find("AirTenderVisualRoot/DockSocket"));
                var components=variant.GetComponents<MonoBehaviour>();
                var networkObject=components.Single(component=>component.GetType().Name=="NetworkObject");
                var transform=components.Single(component=>component.GetType().Name=="NetworkTransform");
                Assert.IsFalse(new SerializedObject(transform).FindProperty("_clientAuthoritative").boolValue);
                Assert.IsTrue(Enumerable.Range(0,spawnables.arraySize).Any(i=>spawnables.GetArrayElementAtIndex(i).objectReferenceValue==networkObject));
            }
        }

        [TestCase("CannonTower",1,15,5,5.5f,.30f,12,0)]
        [TestCase("CannonTower",2,20,7,8.5f,.45f,13,60)]
        [TestCase("CannonTower",3,25,10,12.5f,.60f,14,90)]
        [TestCase("ShieldTower",1,15,0,.1f,0,33,0)]
        [TestCase("ShieldTower",2,17,0,.1f,0,36,45)]
        [TestCase("ShieldTower",3,20,0,.1f,0,38,60)]
        public void TowerUpgradeAsset(string tower,int level,int hp,int damage,float speed,float radius,int cooldown,int cost)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"Buildings/"+tower+".prefab");
            var data=(BuildingUpgradeData)new SerializedObject(prefab.GetComponent<BuildingUpgrade>())
                .FindProperty("upgradeData").objectReferenceValue;
            var stats=data.GetStats(level);
            Assert.AreEqual(hp,stats.maxHealth);
            Assert.AreEqual(damage,stats.damage);
            Assert.AreEqual(speed,stats.maxProjectileSpeed);
            Assert.AreEqual(radius,stats.explosionRadius);
            Assert.AreEqual(cooldown,stats.cooldown);
            Assert.AreEqual(cost,stats.upgradeCost);
        }
    }
}
