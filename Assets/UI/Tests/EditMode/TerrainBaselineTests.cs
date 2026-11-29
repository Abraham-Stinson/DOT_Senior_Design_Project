using NUnit.Framework;
using PirateGame.Gameplay.Terrain;

namespace PirateGame.UI.Tests
{
    public class TerrainBaselineTests
    {
        [Test]
        public void Level01MaskHasExpectedInitialContents()
        {
            Assert.AreEqual(0x3F3A8259u,TerrainMask.CreateLevel01().Checksum());
        }
    }
}
