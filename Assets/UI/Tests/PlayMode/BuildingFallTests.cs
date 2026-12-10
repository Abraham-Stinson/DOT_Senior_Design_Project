#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace PirateGame.UI.Tests
{
    public class BuildingFallTests
    {
        GameObject root;
        DestructibleTerrain source;
        BuildingActor actor;
        BuildingSupport support;
        Vector3 origin;
        Quaternion rotation;

        [SetUp] public void Setup()
        {
            root = new GameObject("E2 fixtures");
            source = Field(0);
        }
        DestructibleTerrain Field(float y)
        {
            var go = new GameObject("Island");
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(-6.25f,y,0);
            go.AddComponent<TerrainColliderBuilder>();
            go.GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            return go.AddComponent<DestructibleTerrain>();
        }
        void Place(params DestructibleTerrain[] others)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/Buildings/DevelopmentBuilding.prefab");
            var go = Object.Instantiate(prefab,root.transform);
            go.transform.position = new Vector3(0,237f/64+.3f,0);
            go.transform.rotation = Quaternion.Euler(0,0,90);
            actor = go.GetComponent<BuildingActor>();
            actor.Initialize(1,source,others,9.81f,-6.5f,null);
            support = go.GetComponent<BuildingSupport>();
            Assert.IsTrue(support.Initialized);
            origin = go.transform.position;
            rotation = go.transform.rotation;
            Assert.AreEqual(BuildingPhase.Grounded,support.Phase);
        }
        void PlaceAligned(params DestructibleTerrain[] others)
        {
            var go = new GameObject("Aligned falling building");
            go.transform.SetParent(root.transform);
            var footprint = go.AddComponent<BuildingFootprint>();
            footprint.Configure(TerritoryOwner.Blue, new Vector2(.3f, .3f));
            Assert.IsTrue(BuildingGroundPose.TrySolve(source, 0f, 4f, 2f, footprint.HalfSize, footprint, out var pose));
            go.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            actor = go.AddComponent<BuildingActor>();
            actor.Initialize(1, source, others, 9.81f, -6.5f, null, pose);
            support = go.GetComponent<BuildingSupport>();
            Assert.IsTrue(support.Initialized);
            origin = go.transform.position;
            rotation = go.transform.rotation;
        }
        [TearDown] public void Cleanup() => Object.DestroyImmediate(root);
        void Finish(BuildingPhase expected)
        {
            Assert.AreEqual(BuildingPhase.Falling,support.Phase);
            for(int i=0; i<200 && support.Phase==BuildingPhase.Falling; i++) support.Step(.02f);
            Assert.AreEqual(expected,support.Phase);
            Assert.AreEqual(origin.x,actor.transform.position.x);
            Assert.AreEqual(rotation,actor.transform.rotation);
        }
        [Test] public void CraterPointAndRepeatedFalls()
        {
            Place();
            source.ApplyDestruction(370,236,45);
            source.ApplyDestruction(430,236,45);
            // The highest remaining pixel within the footprint is the central point.
            Finish(BuildingPhase.Grounded);
            var y = actor.transform.position.y;
            Assert.Less(y,origin.y);
            Assert.IsTrue(TerrainLandingUtility.TryFindFloor(source,-.3f,.3f,y-.3f,y-.304f,out var hit));
            Assert.IsTrue(source.Mask.IsSolid(400,hit.Row));
            Assert.IsFalse(source.Mask.IsSolid(390,hit.Row));
            source.ApplyDestruction(400,hit.Row,38);
            support.Step(.02f);
            source.ApplyDestruction(400,hit.Row-20,38);
            Finish(BuildingPhase.Grounded);
            Assert.Less(actor.transform.position.y,y);
        }
        [TestCase(false,false)] [TestCase(true,false)] [TestCase(false,true)]
        public void CavityFloorInSameComponentSupportsBuilding(bool open,bool dynamicCavity)
        {
            if(dynamicCavity) Place();
            if(open)
                for(int x=400;x<850;x+=25) source.ApplyDestruction(x,100,50);
            else source.ApplyDestruction(400,100,50);
            Assert.AreEqual(1,source.Topology.ComponentCount);
            if(!dynamicCavity) Place();
            source.ApplyDestruction(400,210,85);
            // The open tunnel can leave a remote fragment when its roof is cut.
            // The floor under the building must still belong to the main island.
            int mainComponent = source.Topology.GetComponentId(120,30);
            Assert.AreNotEqual(0,mainComponent);
            Assert.AreEqual(mainComponent,source.Topology.GetComponentId(400,30));
            Finish(BuildingPhase.Grounded);
            Assert.IsNull(actor.Destruction);
            Assert.Less(actor.transform.position.y,origin.y);
        }
        [TestCase(false)] [TestCase(true)]
        public void SeparatedComponentRejected(bool aligned)
        {
            if (aligned) PlaceAligned();
            else Place();
            for(int x=0;x<800;x+=32) source.ApplyDestruction(x,165,32);
            Assert.AreEqual(2,source.Topology.ComponentCount);
            source.ApplyDestruction(400,220,64);
            Finish(BuildingPhase.Destroyed);
            Assert.AreEqual(DestructionReason.DifferentTerrainComponent,actor.Destruction.Value.Reason);
        }
        [TestCase(false)] [TestCase(true)]
        public void DifferentIslandRejected(bool aligned)
        {
            if (aligned) PlaceAligned(Field(-.2f));
            else Place(Field(-.2f));
            source.ApplyDestruction(400,236,65);
            Finish(BuildingPhase.Destroyed);
            Assert.AreEqual(DestructionReason.DifferentTerrain,actor.Destruction.Value.Reason);
        }

        [Test]
        public void AlignedBuildingTerminatesAtTheExistingWorldBoundary()
        {
            PlaceAligned();
            source.ApplyDestruction(400,120,140);
            Finish(BuildingPhase.Destroyed);
            Assert.AreEqual(DestructionReason.WorldKillBoundary, actor.Destruction.Value.Reason);
        }
        [UnityTest] public IEnumerator KillBoundaryIsTerminalAndClearsPresentation()
        {
            Place();
            source.ApplyDestruction(400,120,140);
            Finish(BuildingPhase.Destroyed);
            Assert.AreEqual(DestructionReason.WorldKillBoundary,actor.Destruction.Value.Reason);
            support.Step(.02f);
            yield return null;
            yield return null;
            Assert.AreEqual(BuildingPhase.Destroyed,actor.Phase);
            Assert.IsFalse(actor.gameObject.activeSelf);
        }
        [TestCase(DestructionReason.WorldKillBoundary)]
        [TestCase(DestructionReason.WaterDeath)]
        public void ReplicaWaitsForTerrainAndSnapsToAuthoritativeLanding(DestructionReason reason)
        {
            var view = root.AddComponent<BuildingActor>();
            view.InitializeReplica(7,"sample");
            var snapshot = new BuildingSnapshot { Match="sample", Building=7, Serial=1, TerrainSequence=3,
                Phase=BuildingPhase.Falling, Position=new Vector3(2,-1,0), Rotation=Quaternion.Euler(0,0,15) };
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.PresentReplica(2);
            Assert.IsFalse(root.GetComponent<SpriteRenderer>().enabled);
            view.PresentReplica(3);
            Assert.AreEqual(BuildingPhase.Falling,view.Phase);
            Assert.IsNull(root.GetComponent<BuildingSupport>());
            snapshot.Serial++; snapshot.Phase=BuildingPhase.Grounded; snapshot.Position.y=-2f;
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.PresentReplica(3);
            Assert.AreEqual(snapshot.Position,root.transform.position);
            Assert.Less(Quaternion.Angle(snapshot.Rotation,root.transform.rotation),.001f);
            var previous = root.transform.rotation;
            snapshot.Serial++;
            snapshot.Phase = BuildingPhase.Settling;
            snapshot.Rotation = Quaternion.Euler(0, 0, -23f);
            snapshot.TerrainSequence = 4;
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.PresentReplica(3);
            Assert.That(Quaternion.Angle(previous,root.transform.rotation), Is.LessThan(.001f));
            view.PresentReplica(4);
            Assert.AreEqual(BuildingPhase.Settling,view.Phase);
            Assert.That(Quaternion.Angle(snapshot.Rotation,root.transform.rotation), Is.LessThan(.001f));
            snapshot.Serial++; snapshot.Phase=BuildingPhase.Destroyed; snapshot.Reason=reason;
            snapshot.TerrainSequence = 5;
            int delivered=0;
            view.Destroyed += record => { delivered++; Assert.AreEqual(snapshot.Position,record.Position); };
            Assert.IsFalse(view.TryDestroy(reason));
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.PresentReplica(4);
            Assert.AreEqual(0,delivered);
            Assert.IsTrue(root.activeSelf);
            view.PresentReplica(5);
            snapshot.Serial++; snapshot.Phase=BuildingPhase.Falling;
            view.Receive(snapshot,FishNet.Transporting.Channel.Reliable);
            view.PresentReplica(5);
            Assert.AreEqual(1,delivered);
            Assert.IsFalse(root.activeSelf);
            Assert.AreEqual(reason, view.Destruction.Value.Reason);
        }
        [TestCase(false)] [TestCase(true)]
        public void AuthoritativeCleanupIsIdempotent(bool falling)
        {
            Place();
            var scene=actor.gameObject.scene.handle;
            if(falling) source.ApplyDestruction(400,236,45);
            Assert.AreEqual(falling ? BuildingPhase.Falling : BuildingPhase.Grounded,support.Phase);
            int received=0;
            var collider=actor.gameObject.AddComponent<BoxCollider2D>();
            actor.Destroyed += record =>
            {
                received++;
                Assert.IsFalse(BuildingActor.IsRegistered(scene,record.BuildingId));
                Assert.IsFalse(collider.enabled);
                Assert.IsFalse(support.enabled);
                Assert.IsFalse(actor.gameObject.activeSelf);
                Assert.AreEqual(source.Topology.Revision,record.TerrainRevision);
                Assert.AreEqual(actor.transform.position,record.Position);
            };
            var subscribers = typeof(DestructibleTerrain).GetField("TerrainChanged",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            bool Subscribed()
            {
                var handlers = (System.Delegate)subscribers.GetValue(source);
                return handlers != null && System.Array.Exists(handlers.GetInvocationList(),h => ReferenceEquals(h.Target,support));
            }
            Assert.IsTrue(Subscribed());
            Assert.IsTrue(actor.TryDestroy(DestructionReason.DevelopmentTest));
            Assert.IsFalse(Subscribed());
            source.ApplyDestruction(380,150,20);
            Assert.IsFalse(actor.TryDestroy(DestructionReason.DevelopmentTest));
            Assert.AreEqual(1,received);
        }

        [Test] public void IndependentIdentitiesAndSilentSceneCleanup()
        {
            Place();
            var other = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Gameplay/Prefabs/Buildings/DevelopmentBuilding.prefab"),root.transform);
            other.transform.position=actor.transform.position;
            var second=other.GetComponent<BuildingActor>();
            second.Initialize(2,source,null,9.81f,-6.5f,null);
            int shutdownEvents=0;
            second.Destroyed += _ => shutdownEvents++;
            Assert.IsTrue(actor.TryDestroy(DestructionReason.DevelopmentTest));
            Assert.IsTrue(BuildingActor.IsRegistered(root.scene.handle,2));
            Assert.IsTrue(second.gameObject.activeSelf);
            Object.DestroyImmediate(other);
            Assert.AreEqual(0,shutdownEvents);
            Assert.IsFalse(BuildingActor.IsRegistered(root.scene.handle,2));
        }

        [Test] public void ReplicaOrdersByMatchIdentitySerialAndTerrain()
        {
            var receiver = new BuildingReplica();
            var sample = new BuildingSnapshot { Match="first", Building=2, Serial=1,TerrainSequence=4,Phase=BuildingPhase.Falling };
            Assert.IsFalse(receiver.Offer(sample,"second",2));
            Assert.IsFalse(receiver.Offer(sample,"first",1));
            Assert.IsTrue(receiver.Offer(sample,"first",2));
            Assert.IsFalse(receiver.Offer(sample,"first",2));
            Assert.IsFalse(receiver.CanPresent(3));
            Assert.IsTrue(receiver.CanPresent(4));
            sample.Serial=2; sample.Phase=BuildingPhase.Destroyed;
            Assert.IsTrue(receiver.Offer(sample,"first",2));
            sample.Serial=3; sample.Phase=BuildingPhase.Grounded;
            Assert.IsFalse(receiver.Offer(sample,"first",2));
            Assert.IsFalse(new BuildingReplica().CanPresent(10));
        }
    }
}
#endif
