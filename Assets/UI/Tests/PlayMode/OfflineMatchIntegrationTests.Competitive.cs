#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Tests
{
    public partial class OfflineMatchIntegrationTests
    {
        static readonly TerritoryOwner[] competitiveTeams = { TerritoryOwner.Blue, TerritoryOwner.Red };

        IEnumerator OpenCompetitive()
        {
            Assert.IsTrue(EditorApplication.ExecuteMenuItem("Tools/Gameplay/Test Competitive_01 (Local PvP)"));
            yield return Until(() => ui.launch.IsActive && SceneManager.GetActiveScene().name == BattleLaunchContext.CompetitiveMap,
                "Competitive_01 is active through the development Local PvP launcher");
            yield return null;
        }

        static DestructibleTerrain[] CompetitiveIslands() => Object.FindObjectsByType<DestructibleTerrain>(FindObjectsSortMode.None)
            .OrderBy(terrain => terrain.TerrainId).ToArray();

        [UnityTest] public IEnumerator CompetitiveMapStartsWithMirroredTerrainFleetAndOre()
        {
            yield return OpenCompetitive();
            var terrains = CompetitiveIslands();
            CollectionAssert.AreEqual(new[] { 21, 22, 23 }, terrains.Select(terrain => terrain.TerrainId));
            var origins = new[] { new Vector3(-6.625f, -5.4375f), new Vector3(1.5f, -5.4375f), new Vector3(-2.25f, -.5625f) };
            var sizes = new[] { new Vector2Int(328, 320), new Vector2Int(328, 320), new Vector2Int(288, 136) };
            for (int i = 0; i < terrains.Length; i++)
            {
                Assert.AreEqual(origins[i], terrains[i].transform.position);
                Assert.AreEqual(sizes[i], terrains[i].Artwork.CollisionResolution);
                Assert.AreEqual(sizes[i] * 3, terrains[i].Artwork.ArtworkResolution);
                Assert.AreEqual(64, terrains[i].Mask.Resolution);
                Assert.AreEqual(1, terrains[i].Topology.ComponentCount);
                Assert.Positive(terrains[i].GetComponent<TerrainColliderBuilder>().GeneratedShapeCount);
                CollectionAssert.AreEquivalent(new[] { -1, 0, 24 }, terrains[i].transform.Find("Terrain artwork")
                    .GetComponentsInChildren<SpriteRenderer>().Select(renderer => renderer.sortingOrder));
            }
            AssertMirror(terrains[0].Mask, terrains[1].Mask);
            AssertMirror(terrains[2].Mask, terrains[2].Mask);
            Assert.IsEmpty(BuildingFootprint.ActiveBuildings);
            Assert.That(Camera.main.orthographicSize, Is.EqualTo(5.625f));
            Assert.That(SeaLevel.FindIn(SceneManager.GetActiveScene()).Height, Is.EqualTo(-3.4f).Within(.00001f));
            var territory = Object.FindFirstObjectByType<TerritorySystem>();
            foreach (var team in competitiveTeams)
            {
                CheckBerth(team, false);
                float sign = team == TerritoryOwner.Blue ? -1 : 1;
                Assert.That(Ship(team).transform.position.x, Is.EqualTo(sign * 8.2f));
                Assert.That(TerritorySource.ActiveSources.Single(source => territory.IsRelevantSource(source) && source.Owner == team).Radius,
                    Is.EqualTo(2.75f));
                Assert.AreEqual(100, Economy.GetGold(team));
                Assert.AreEqual(60, Economy.IncomePerMinute(team));
                Assert.AreEqual(team == TerritoryOwner.Blue ? TerritoryCoverage.Blue : TerritoryCoverage.Red,
                    territory.GetCoverage(new Vector2(sign * 5.95f, -2.25f)));
                Assert.AreEqual(TerritoryCoverage.None, territory.GetCoverage(new Vector2(sign * 4, -.953125f)));
            }
            Assert.AreEqual(TerritoryCoverage.None, territory.GetCoverage(Resource(5).Position));
            Assert.AreEqual(5, GoldDeposit.ActiveDeposits.Count);
            var ores = new[] { new Vector2(-5.95f, -2.25f), new Vector2(-4, -.953125f), new Vector2(5.95f, -2.25f),
                new Vector2(4, -.953125f), new Vector2(0, 1.296875f) };
            for (int i = 0; i < ores.Length; i++)
            {
                var ore = Resource(i + 1);
                Assert.That(Vector2.Distance(ore.Position, ores[i]), Is.LessThan(.025f));
                Assert.AreEqual(i < 2 ? 21 : i < 4 ? 22 : 23, ore.TerrainId);
                Assert.IsTrue(ore.IsAvailable);
                Assert.IsTrue(HasDepositGlow(ore));
                Debug.Log(FormattableString.Invariant($"[M35F2] Ore {i + 1}: ({ore.Position.x:F6}, {ore.Position.y:F6}) / {ore.TerrainId}"));
            }
        }

        static void AssertMirror(TerrainMask west, TerrainMask east)
        {
            Assert.AreEqual(west.PixelWidth, east.PixelWidth);
            Assert.AreEqual(west.PixelHeight, east.PixelHeight);
            for (int y = 0; y < west.PixelHeight; y++)
                for (int x = 0; x < west.PixelWidth; x++)
                    if (west.IsSolid(x, y) != east.IsSolid(east.PixelWidth - 1 - x, y))
                        Assert.Fail($"Terrain is not mirrored at ({x}, {y})");
        }

        static Vector2[] CompetitiveRoute(TerritoryOwner team)
        {
            float x = team == TerritoryOwner.Blue ? -1 : 1;
            return new[] { new Vector2(7 * x, -1), new Vector2(5 * x, 0), new Vector2(3 * x, 1), new Vector2(2 * x, 2) };
        }

        static BuildingGroundPose[] CompetitiveGroundNodes(TerritoryOwner team) =>
            Read<IList>(Placement(team), "nodes").Cast<object>()
                .Where(node => !(bool)node.GetType().GetField("Contested").GetValue(node))
                .Select(node => (BuildingGroundPose?)node.GetType().GetField("GroundPose").GetValue(node))
                .Where(pose => pose.HasValue).Select(pose => pose.Value).ToArray();

        [UnityTest] public IEnumerator CompetitiveTerracesSupportRealMinesAndTowers(
            [ValueSource(nameof(competitiveTeams))] TerritoryOwner team)
        {
            yield return OpenCompetitive();
            bool blue = team == TerritoryOwner.Blue;
            int sign = blue ? -1 : 1;
            var territory = Object.FindFirstObjectByType<TerritorySystem>();
            var mineKey = blue ? Key.Digit2 : Key.Numpad2;
            var cannonKey = blue ? Key.Digit3 : Key.Numpad3;
            var shieldKey = blue ? Key.Digit4 : Key.Numpad4;
            var nearOre = Resource(blue ? 1 : 3);
            var highOre = Resource(blue ? 2 : 4);
            var neutralOre = Resource(5);

            yield return KeyPress(blue ? Key.X : Key.Backspace);
            yield return WaitForShipDeparture(Zeppelin(team));
            yield return BuyAndPlace(team, mineKey, 15, nodes => NearX(nodes, nearOre.Position.x));
            var firstMine = MiningCamp.Active.Single();
            Assert.AreSame(nearOre, firstMine.Deposit);
            Assert.IsFalse(HasDepositGlow(nearOre));
            foreach (var point in CompetitiveRoute(team)) yield return CampaignBalloon(team, point);
            Assert.AreEqual(blue ? TerritoryCoverage.Blue : TerritoryCoverage.Red, territory.GetCoverage(neutralOre.Position));
            yield return Until(() => firstMine.GoldPerSecond > 0 && Economy.IncomePerMinute(team) == 120, "Local mine adds 60 gold/min");

            // The opening route and first mine use normal starting gold. Top up for the tower/occupancy survey.
            Economy.AddGold(team, 240);
            yield return BuyAndPlace(team, mineKey, 15, nodes => NearX(nodes, highOre.Position.x));
            yield return BuyAndPlace(team, mineKey, 15, nodes => NearX(nodes, neutralOre.Position.x));
            CollectionAssert.AreEquivalent(new[] { nearOre, highOre, neutralOre }, MiningCamp.Active.Select(mine => mine.Deposit));
            yield return Until(() => Economy.IncomePerMinute(team) == 240, "All three camps produce");

            void CheckTowerNodes(Vector2[] nodes, string card, int slotIndex, bool outerOccupied)
            {
                var placement = Placement(team);
                var island = CompetitiveIslands()[blue ? 0 : 1];
                var slot = Read<BuildingPlacementController.BuildingSlot[]>(placement, "slots")[slotIndex];
                var settings = slot.prefab.GetComponent<BuildingFootprint>();
                var poses = CompetitiveGroundNodes(team);
                Assert.AreEqual(!outerOccupied, nodes.Any(node => Mathf.Abs(node.x - sign * 5) < .01f));
                var coordinates = poses.OrderBy(pose => pose.Anchor.x).Select(pose => FormattableString.Invariant(
                    $"{pose.Surface.Terrain.TerrainId}: anchor ({pose.Anchor.x:F6}, {pose.Anchor.y:F6}) root ({pose.Position.x:F6}, {pose.Position.y:F6})"));
                Debug.Log($"[M35F2] {team} {card} ({poses.Length}): {string.Join("; ", coordinates)}");
                foreach (int column in new[] { sign * 3, sign * 2 })
                {
                    var surfaces = new TerrainLandingUtility.ExposedSurfaces(island, column, 4.8f, -3.4f);
                    Assert.IsTrue(surfaces.Next(out float height, out int component));
                    var contact = new Vector2(column, height);
                    bool fits = BuildingGroundPose.TrySolveAtSurface(island, contact, component, slot.halfSize,
                        settings, out var pose, out var fitRejection);
                    var coverage = territory.GetCoverage(fits ? pose.Position : contact + Vector2.up * slot.halfSize.y);
                    string rejection = fits ? (string)typeof(BuildingPlacementController).GetMethod("NodeRejection", Private)
                        .Invoke(placement, new object[] { slot, pose.Position, pose.Rotation, coverage }) : fitRejection;
                    bool valid = poses.Any(node => node.Surface.Terrain == island && Mathf.Abs(node.Anchor.x - column) < .15f);
                    Debug.Log(FormattableString.Invariant($"[M35F2] {team} {card} x={column}, y={height:F6}: fit={fits}, coverage={coverage}, rejection={rejection ?? "none"}, node={valid}"));
                }
            }
            yield return BuyAndPlace(team, cannonKey, 45, nodes =>
            {
                CheckTowerNodes(nodes, "Cannon", 2, false);
                return NearX(nodes, sign * 5);
            });
            yield return CampaignBalloon(team, new Vector2(sign * 3, -1));
            yield return BuyAndPlace(team, shieldKey, 45, nodes =>
            {
                CheckTowerNodes(nodes, "Shield after outer Cannon", 3, true);
                int islandId = blue ? 21 : 22;
                var local = CompetitiveGroundNodes(team).Where(pose => pose.Surface.Terrain.TerrainId == islandId).ToArray();
                Assert.IsTrue(local.Any(pose => Mathf.Abs(pose.Anchor.x - sign * 2) < .15f || Mathf.Abs(pose.Anchor.x - sign * 3) < .15f),
                    "The additional inner balloon opens a side-island tower site");
                return local.OrderBy(pose => Mathf.Abs(pose.Anchor.x - sign * 3)).First().Position;
            });
            yield return BuyAndPlace(team, cannonKey, 45, nodes => NearX(nodes, sign));
            var floatingCannon = CannonTower.ActiveTowers.Single(tower => tower.GetComponent<BuildingSupport>().SourceTerrain.TerrainId == 23);
            Assert.AreEqual(team, floatingCannon.Owner);
            Assert.That(floatingCannon.GetComponent<BuildingFootprint>().GroundAnchor.x, Is.EqualTo(sign).Within(.01f));
            yield return BuyAndPlace(team, shieldKey, 45, nodes => NearX(nodes, -sign));
            var floatingShield = Object.FindObjectsByType<ShieldTower>(FindObjectsSortMode.None)
                .Single(tower => tower.GetComponent<BuildingSupport>().SourceTerrain.TerrainId == 23);
            Assert.AreEqual(team, floatingShield.GetComponent<BuildingFootprint>().Owner);
            Assert.That(floatingShield.GetComponent<BuildingFootprint>().GroundAnchor.x, Is.EqualTo(-sign).Within(.01f));

            Move(Zeppelin(team), firstMine.transform.position);
            yield return Hold(1.7f, blue ? Key.X : Key.Backspace);
            yield return Until(() => nearOre.IsAvailable && HasDepositGlow(nearOre), "Selling the mine restores ore and Glow");
        }

        [UnityTest] public IEnumerator CompetitiveCannonLandsOnConnectedDamagedTerrain()
        {
            yield return OpenCompetitive();
            var team = TerritoryOwner.Blue;
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(team));
            yield return CampaignBalloon(team, CompetitiveRoute(team)[0]);
            yield return CampaignBalloon(team, CompetitiveRoute(team)[1]);
            yield return BuyAndPlace(team, Key.Digit3, 45, nodes => NearX(nodes, -5));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Competitive support tower completes");
            var support = cannon.GetComponent<BuildingSupport>();
            var footprint = cannon.GetComponent<BuildingFootprint>();
            var island = support.SourceTerrain;
            int component = support.SourceComponent;
            Vector2 start = footprint.GroundAnchor;
            CutMiningBench(island, start, 24);
            Assert.AreEqual(BuildingPhase.Falling, support.Phase);
            yield return Until(() => support && support.Phase == BuildingPhase.Grounded, "The tower lands in its dry crater");
            Assert.AreSame(island, support.SourceTerrain);
            Assert.AreEqual(component, support.SourceComponent);
            Assert.Less(footprint.GroundAnchor.y, start.y - .25f);
            Assert.Greater(footprint.GroundAnchor.y, -3.4f);
        }

        [UnityTest] public IEnumerator CompetitiveFloatingTowerIsDestroyedOnAnotherIsland()
        {
            yield return OpenCompetitive();
            var team = TerritoryOwner.Blue;
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(team));
            var route = new[] { new Vector2(-7.5f, -1.5f), new Vector2(-6f, -.75f), new Vector2(-4.5f, 0f),
                new Vector2(-3f, 1.5f), new Vector2(-1.5f, 2.25f) };
            foreach (var point in route) yield return CampaignBalloon(team, point);
            Economy.AddGold(team, 40);
            yield return BuyAndPlace(team, Key.Digit3, 45, _ => CompetitiveGroundNodes(team)
                .Where(pose => pose.Surface.Terrain.TerrainId == 23)
                .OrderBy(pose => Mathf.Abs(pose.Anchor.x + 2f)).First().Position);
            var tower = CannonTower.ActiveTowers.Single();
            yield return Until(() => tower.GetComponent<BuildingConstruction>().Completed, "Floating ledge tower completes");
            var actor = tower.GetComponent<BuildingActor>();
            var islands = CompetitiveIslands();
            Vector2 anchor = tower.GetComponent<BuildingFootprint>().GroundAnchor;
            uint lowerChecksum = islands[0].Mask.Checksum();
            Assert.Positive(CutAt(islands[2], anchor, 64));
            yield return Until(() => actor.Destruction.HasValue, "Floating tower hits the western island below it");
            Assert.AreEqual(DestructionReason.DifferentTerrain, actor.Destruction.Value.Reason);
            Assert.AreEqual(23, actor.Destruction.Value.SourceTerrainId);
            Assert.AreEqual(lowerChecksum, islands[0].Mask.Checksum());
        }

        [UnityTest] public IEnumerator CompetitiveProjectileAndFloodedFoundationUseSharedTerrainRules()
        {
            yield return OpenCompetitive();
            var team = TerritoryOwner.Blue;
            yield return KeyPress(Key.X);
            yield return WaitForShipDeparture(Zeppelin(team));
            yield return CampaignBalloon(team, CompetitiveRoute(team)[0]);
            yield return CampaignBalloon(team, CompetitiveRoute(team)[1]);
            var ore = Resource(1);
            yield return BuyAndPlace(team, Key.Digit3, 45, nodes => NearX(nodes, -5));
            var cannon = CannonTower.ActiveTowers.Single();
            yield return Until(() => cannon.GetComponent<BuildingConstruction>().Completed, "Competitive shooter is ready");
            var islands = CompetitiveIslands();
            uint east = islands[1].Mask.Checksum(), center = islands[2].Mask.Checksum();
            Vector2 originalOre = ore.Position;
            yield return ShootGroundAt(cannon, islands[0], ore.Position + Vector2.right * .07f, 3, .15f);
            var hit = islands[0].Grid.WorldToCell(originalOre - Vector2.up * .04f);
            Assert.IsFalse(islands[0].Mask.IsSolid(hit.x, hit.y));
            Assert.IsFalse(islands[0].ArtworkVisual.IsVisible(hit.x, hit.y));
            Assert.AreEqual(east, islands[1].Mask.Checksum());
            Assert.AreEqual(center, islands[2].Mask.Checksum());
            yield return Until(() => ore.IsAvailable && ore.Position.y < originalOre.y - .05f, "West ore relocates after a real shot");
            Assert.AreEqual(21, ore.TerrainId);

            var support = cannon.GetComponent<BuildingSupport>();
            var footprint = cannon.GetComponent<BuildingFootprint>();
            var sea = SeaLevel.FindIn(SceneManager.GetActiveScene());
            var actor = cannon.GetComponent<BuildingActor>();
            var marker = cannon.GetComponentInChildren<WaterDeathPoint>();
            int destroyed = 0;
            actor.Destroyed += _ => destroyed++;
            Vector2 start = footprint.GroundAnchor;
            int radius = Mathf.CeilToInt((start.y - sea.Height + .26f) * islands[0].Mask.Resolution);
            for (int i = -2; i <= 2; i++) CutAt(islands[0], start + Vector2.right * (.20f * i), radius);
            Assert.AreEqual(BuildingPhase.Falling, support.Phase);
            var submerged = DynamicSurfaceSolver.FindBelow(islands[0], new SurfaceQuery(new Vector2(start.x, sea.Height), 0f, 1.2f));
            Assert.IsTrue(submerged.Found);
            Assert.Less(submerged.Contact.y, sea.Height);
            for (int i = 0; i < 1800 && footprint.GroundAnchor.y > sea.Height && !actor.Destruction.HasValue; i++)
                support.Step(.001f);
            Assert.LessOrEqual(footprint.GroundAnchor.y, sea.Height);
            Assert.Greater(marker.transform.position.y, sea.Height);
            Assert.IsFalse(actor.Destruction.HasValue);
            for (int i = 0; i < 600 && !actor.Destruction.HasValue; i++) support.Step(.001f);
            Assert.IsTrue(actor.Destruction.HasValue, "Competitive WaterDeath triggers at the platform marker");
            Assert.AreEqual(DestructionReason.WaterDeath, actor.Destruction.Value.Reason);
            Assert.AreEqual(1, destroyed);
            Assert.IsEmpty(sea.GetComponentsInChildren<CannonProjectile>(), "Water VFX does not spawn a gameplay shell");
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                var particles = Camera.main.transform.Find("Battle VFX").GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(1, particles.Count(p => p.enabled && p.sprite.name == "Battle VFX Ring"),
                    "WaterDeath emits a single splash ring");
            }
            var waterCell = islands[0].Grid.WorldToCell(new Vector2(start.x, sea.Height - .05f));
            Assert.IsFalse(islands[0].Mask.IsSolid(waterCell.x, waterCell.y));
            Assert.IsFalse(islands[0].ArtworkVisual.IsVisible(waterCell.x, waterCell.y));

            var markerCoverage = AddGroundingTerritory(team, start.x);
            markerCoverage.transform.position = new Vector2(start.x, sea.Height);
            markerCoverage.Configure(team, 1.2f);
            Assert.AreEqual(TerritoryCoverage.Blue,
                Object.FindFirstObjectByType<TerritorySystem>().GetCoverage(submerged.Contact));
            Economy.AddGold(team, 85);
            foreach (var point in CompetitiveRoute(team).Skip(2)) yield return CampaignBalloon(team, point);
            yield return BuyAndPlace(team, Key.Digit3, 45, nodes =>
            {
                var all = Read<IList>(Placement(team), "nodes").Cast<object>();
                Assert.IsTrue(all.All(node => ((Vector2)node.GetType().GetField("VisualAnchor").GetValue(node)).y > sea.Height));
                Assert.IsFalse(CompetitiveGroundNodes(team).Any(pose => Mathf.Abs(pose.Anchor.x - start.x) < .01f));
                return NearX(nodes, -1f);
            });
            Assert.AreEqual(23, CannonTower.ActiveTowers.Single().GetComponent<BuildingSupport>().SourceTerrain.TerrainId);
        }

        [UnityTest] public IEnumerator CompetitiveBothSeatsReachCenterAndContestedBlocksConstruction()
        {
            yield return OpenCompetitive();
            yield return KeyPress(Key.X, Key.Backspace);
            foreach (var team in competitiveTeams)
                yield return WaitForShipDeparture(Zeppelin(team));

            var territory = Object.FindFirstObjectByType<TerritorySystem>();
            foreach (var team in competitiveTeams)
            {
                float sign = team == TerritoryOwner.Blue ? -1 : 1;
                var route = new[] { new Vector2(7.5f * sign, -1.5f), new Vector2(6f * sign, -.75f),
                    new Vector2(4.5f * sign, 0), new Vector2(3f * sign, 1.5f), new Vector2(1.5f * sign, 2.25f) };
                foreach (var center in route)
                {
                    var before = BuildingFootprint.ActiveBuildings.ToArray();
                    yield return CampaignBalloon(team, center);
                    var balloon = BuildingFootprint.ActiveBuildings.Single(building => !before.Contains(building) && building.Owner == team);
                    Assert.That(balloon.GetComponent<TerritorySource>().Radius, Is.EqualTo(2.25f));
                }
                Assert.AreEqual(route.Length, BuildingFootprint.ActiveBuildings.Count(building => building.Owner == team));
            }
            var neutralOre = Resource(5);
            Assert.AreEqual(TerritoryCoverage.Contested, territory.GetCoverage(neutralOre.Position));
            foreach (var team in competitiveTeams)
            {
                Economy.AddGold(team, 20);
                var action = team == TerritoryOwner.Blue ? Key.Space : Key.Enter;
                var cycle = team == TerritoryOwner.Blue ? Key.D : Key.RightArrow;
                var cancel = team == TerritoryOwner.Blue ? Key.X : Key.Backspace;
                var placement = Placement(team);
                Move(Zeppelin(team), Ship(team).transform.position + Vector3.up * .52f);
                yield return KeyPress(action);
                yield return Until(() => placement.ShopOpen, "Competitive camp shop");
                yield return KeyPress(cycle);
                yield return KeyPress(action);
                yield return WaitForShipDeparture(Zeppelin(team));
                Assert.IsTrue(placement.IsCarrying);
                Assert.IsFalse(Nodes(placement).Any(node => Vector2.Distance(node, neutralOre.Position) < .2f));
                Move(Zeppelin(team), neutralOre.Position + Vector2.up * 1.1f);
                yield return KeyPress(action);
                Assert.IsTrue(placement.IsCarrying);
                Assert.IsFalse(MiningCamp.Active.Any(mine => mine.Deposit == neutralOre));
                yield return KeyPress(cancel);
            }
        }
    }
}
#endif
