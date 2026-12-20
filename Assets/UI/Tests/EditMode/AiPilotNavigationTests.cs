using System.Collections.Generic;
using NUnit.Framework;
using PirateGame.Gameplay.AI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PirateGame.UI.Tests
{
    public sealed class AiPilotNavigationTests
    {
        [Test] public void DirectFlightReturnsOneWaypointAndRejectsInvalidWorldTarget()
        {
            var nav = new AiPilotNavigation(SceneManager.GetActiveScene());
            var bound = Rect.MinMaxRect(-2,-2,2,2);
            var path = new List<Vector2>();
            Assert.IsTrue(nav.Plan(bound,Vector2.zero,Vector2.one,Vector2.one * .5f,Vector2.zero,path));
            CollectionAssert.AreEqual(new[]{Vector2.one},path);
            Assert.IsFalse(nav.Plan(bound,Vector2.zero,Vector2.one * 3,Vector2.one * .5f,Vector2.zero,path));
            Assert.IsEmpty(path);
            Assert.IsFalse(AiPilotNavigation.IsReachablePoint(bound,new Vector2(float.NaN,0)));
            Assert.IsTrue(AiPilotNavigation.IsReachablePoint(bound,new Vector2(2,-2)));
        }
    }
}
