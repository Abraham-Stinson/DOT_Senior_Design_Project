using System;
using NUnit.Framework;
using PirateGame.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public class BattleConfigurationTests
    {
        [TestCase(0,false)] [TestCase(1,true)] [TestCase(5,false)] [TestCase(1025,false)] [TestCase(57,true)]
        public void ValidateFiveSlots(int packed,bool valid) => Assert.AreEqual(valid,BattleCards.Valid((ushort)packed));

        [Test]
        public void OfflineShieldRequiresLevelTwoVictoryAndDoesNotChangeOnlineFormat()
        {
            ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield, 3, true));
            Assert.IsFalse(BattleCards.Valid(hand));
            Assert.Throws<ArgumentException>(()=>new BattleLaunchContext(BattleMode.LocalPvP,0,0,hand,1,campaignVictory:1));
            var context = new BattleLaunchContext(BattleMode.LocalPvP,0,0,hand,1,campaignVictory:2);
            Assert.AreEqual(BattleCards.Shield,BattleCards.Card(context.BlueLoadout,3));
            Assert.AreEqual(-1,BattleCards.Card(context.BlueLoadout,4));
            Assert.IsFalse(BattleCards.ValidOffline((ushort)(hand | BattleCards.EncodeSlot(BattleCards.Shield,4,true)),true));
            Assert.IsFalse(BattleCards.ValidOffline((ushort)(hand | BattleCards.EncodeSlot(1,3,true)),true));
            Assert.IsFalse(BattleCards.ValidOffline((ushort)(hand | BattleCards.EncodeSlot(BattleCards.Shield,0,true)),true));
        }

        [Test]
        public void SharedCardCatalogConfirmsImplementedCapacityAndTemporaryUnlockIsOffline()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            Assert.NotNull(catalog.gameplayCards);
            Assert.AreEqual(4,catalog.gameplayCards.Count);
            Assert.AreEqual(45,catalog.gameplayCards.Get(BattleCards.Shield).cost);
            for (int i=0; i<catalog.gameplayCards.Count; i++)
            {
                Assert.NotNull(catalog.gameplayCards.Get(i).prefab);
                Assert.NotNull(catalog.gameplayCards.Get(i).icon);
            }
            var choices = new LoadoutPresenter(catalog);
            Assert.IsTrue(choices.CanConfirm(0,0));
            choices.Slot(0,1);
            Assert.IsFalse(choices.CanConfirm(0,0));
            Assert.IsFalse(choices.Choice(0,3,0,out _));
            Assert.IsFalse(choices.Choice(0,2,0,out _));
            Assert.IsTrue(choices.Choice(0,1,0,out _));
            Assert.IsFalse(choices.CanConfirm(0,2));
            Assert.IsTrue(choices.Choice(0,3,2,out _));
            Assert.IsTrue(choices.CanConfirm(0,2));
            Assert.IsFalse(choices.Choice(0,4,10,out _));

            var setter = typeof(BattleCards).GetProperty(nameof(BattleCards.EditorUnlockEnabled)).GetSetMethod(true);
            bool previous = BattleCards.EditorUnlockEnabled;
            try
            {
                setter.Invoke(null,new object[]{true});
                ushort hand = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield,3,true));
                var context = new BattleLaunchContext(BattleMode.Campaign,1,0,hand,BattleCards.Starters);
                Assert.IsTrue(context.DevelopmentCards);
                Assert.Throws<ArgumentException>(()=>new BattleLaunchContext(BattleMode.OnlinePvP,0,0,hand,1,15,"match"));
            }
            finally { setter.Invoke(null,new object[]{previous}); }
        }

        [Test]
        public void CampaignEnemyHandDoesNotDependOnPlayerSelection()
        {
            var context = new BattleLaunchContext(BattleMode.Campaign,1,0,1,0);
            Assert.AreEqual(1,context.BlueLoadout);
            Assert.AreEqual(BattleCards.Starters,context.RedLoadout);
        }
        [Test]
        public void RequiresTwoDistinctAuthenticatedSeatsAndFrozenValidChoices()
        {
            var s = new PreparationState {Map=BattleLaunchContext.DefaultMap,Lobby=15, Blue=0,Red=-1,BlueReady=true,RedReady=true,
                BlueCards=BattleCards.Starters,RedCards=BattleCards.Starters};
            Assert.IsFalse(s.CanLaunch);
            s.Red=0;Assert.IsFalse(s.CanLaunch);
            s.Red=1;Assert.IsTrue(s.CanLaunch);
            s.RedReady=false;Assert.IsFalse(s.CanLaunch);
            s.RedReady=true;s.Match="started";Assert.IsFalse(s.CanLaunch);
            s.Match=null;s.RedCards=0;Assert.IsFalse(s.CanLaunch);
        }
        [Test]
        public void OnlyTheSeatWithCampaignVictoryCanReadyWithShieldTower()
        {
            ushort withShield = (ushort)(BattleCards.Starters | BattleCards.EncodeSlot(BattleCards.Shield,4,true));
            var state = new PreparationState
            {
                Lobby = 50, Map = BattleLaunchContext.DefaultMap, Blue = 3, Red = 9,
                BlueCards = BattleCards.Starters, RedCards = withShield,
                BlueReady = true, RedReady = true
            };
            Assert.IsFalse(state.CanLaunch);
            state.RedVictory = 2;
            Assert.IsTrue(state.CanLaunch);
            state.BlueCards = withShield;
            Assert.IsFalse(state.CanLaunch);
            state.BlueCards = 1;
            Assert.IsFalse(state.CanLaunch);
        }

        [Test]
        public void OnlineContextRequiresAuthorityAssignedIds()
        {
            Assert.Throws<ArgumentException>(()=>new BattleLaunchContext(BattleMode.OnlinePvP,0,0,1,1));
            var c=new BattleLaunchContext(BattleMode.OnlinePvP,0,0,1,57,15,"match",4,8);
            Assert.AreEqual("Level_01",c.MapId);
            Assert.Throws<ArgumentException>(()=>new BattleLaunchContext(BattleMode.LocalPvP,0,0,1,1,mapId:"Unknown"));
            Assert.AreEqual(8,c.RedPlayerId);Assert.AreEqual(4,c.BluePlayerId);
        }
        [Test]
        public void TechnicalSceneRetainsSpawnerAndDistinctRegisteredActors()
        {
            var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenPreviewScene("Assets/Gameplay/Scenes/NetworkZeppelinTest.unity");
            try
            {
                NetworkBattleSpawner spawner=null;
                foreach(var root in scene.GetRootGameObjects()) spawner ??= root.GetComponentInChildren<NetworkBattleSpawner>(true);
                Assert.IsNotNull(spawner);
                var data=new SerializedObject(spawner);
                var blue=data.FindProperty("blueZeppelinPrefab").objectReferenceValue;
                var red=data.FindProperty("redZeppelinPrefab").objectReferenceValue;
                Assert.NotNull(blue); Assert.NotNull(red);Assert.AreNotSame(blue,red);
            }
            finally {UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
        }
    }
}
