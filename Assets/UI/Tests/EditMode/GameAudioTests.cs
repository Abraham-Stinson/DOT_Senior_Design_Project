using System.Reflection;
using NUnit.Framework;
using PirateGame.Audio;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Tests
{
    public sealed class GameAudioTests
    {
        [Test]
        public void CatalogLoadsFromResourcesAndAllAudioClipsResolve()
        {
            var catalog = GameAudioCatalog.Shared;
            Assert.IsNotNull(catalog, "Resources/GameAudioCatalog.asset must load.");

            var fields = typeof(GameAudioCatalog).GetFields(BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotEmpty(fields);

            foreach (var field in fields)
            {
                object value = field.GetValue(catalog);
                if (field.FieldType == typeof(AudioClip))
                {
                    var clip = value as AudioClip;
                    Assert.IsNotNull(clip, $"Missing AudioClip on GameAudioCatalog.{field.Name}");
                    Assert.That(AssetDatabase.GetAssetPath(clip), Does.StartWith("Assets/Audio/"), field.Name);
                }
                else if (field.FieldType == typeof(AudioClip[]))
                {
                    var array = value as AudioClip[];
                    Assert.IsNotNull(array, field.Name);
                    Assert.IsNotEmpty(array, field.Name);
                    for (int i = 0; i < array.Length; i++)
                    {
                        Assert.IsNotNull(array[i], $"Missing AudioClip on GameAudioCatalog.{field.Name}[{i}]");
                        Assert.That(AssetDatabase.GetAssetPath(array[i]), Does.StartWith("Assets/Audio/"), $"{field.Name}[{i}]");
                    }
                }
                else if (field.FieldType == typeof(DynamicBattleMusicSet))
                {
                    var set = (DynamicBattleMusicSet)value;
                    Assert.IsTrue(set.IsComplete, $"Incomplete DynamicBattleMusicSet on GameAudioCatalog.{field.Name}");
                }
            }
        }

        [Test]
        public void SyncedMusicStemsShareMatchingSampleCounts()
        {
            var catalog = GameAudioCatalog.Shared;
            Assert.AreEqual(6, catalog.armySelectStems.Length);
            int armySamples = catalog.armySelectStems[0].samples;
            Assert.Greater(armySamples, 0);
            foreach (var stem in catalog.armySelectStems)
                Assert.AreEqual(armySamples, stem.samples, stem.name);

            AssertMatchingBattleSet(catalog.coastalBattleMusic);
            AssertMatchingBattleSet(catalog.competitiveBattleMusic);

            static void AssertMatchingBattleSet(DynamicBattleMusicSet set)
            {
                int samples = set.level1Both.samples;
                Assert.Greater(samples, 0);
                Assert.AreEqual(samples, set.level2Both.samples);
                Assert.AreEqual(samples, set.level2Blue.samples);
                Assert.AreEqual(samples, set.level2Red.samples);
                Assert.AreEqual(samples, set.level3Both.samples);
                Assert.AreEqual(samples, set.level3Blue.samples);
                Assert.AreEqual(samples, set.level3Red.samples);
            }
        }

        [Test]
        public void DynamicBattleMusicResolvesIntensityTiersAndTeamAdvantageWithoutDroppingTier()
        {
            var set = GameAudioCatalog.Shared.coastalBattleMusic;
            int tier = 1;

            Assert.AreSame(set.level1Both, set.Resolve(1.0f, 0.85f, ref tier));
            Assert.AreEqual(1, tier);

            // Blue leads once Red drops into Tier 2 (<= 0.70).
            Assert.AreSame(set.level2Blue, set.Resolve(0.90f, 0.60f, ref tier));
            Assert.AreEqual(2, tier);

            // Close health difference uses the shared 'both' stem.
            Assert.AreSame(set.level2Both, set.Resolve(0.62f, 0.55f, ref tier));
            Assert.AreEqual(2, tier);

            // Red leads in Tier 3 (<= 0.35).
            Assert.AreSame(set.level3Red, set.Resolve(0.20f, 0.55f, ref tier));
            Assert.AreEqual(3, tier);

            // Intensity never drops below the highest reached tier in the same match.
            Assert.AreSame(set.level3Both, set.Resolve(0.95f, 0.95f, ref tier));
            Assert.AreEqual(3, tier);
        }

        [Test]
        public void MusicAndSfxChannelVolumesClampIndependentlyOfMasterAudioListener()
        {
            float originalMaster = AudioListener.volume;
            float originalMusic = GameAudio.MusicVolume;
            float originalSfx = GameAudio.SfxVolume;
            try
            {
                AudioListener.volume = 0.5f;
                GameAudio.MusicVolume = 1.5f;
                GameAudio.SfxVolume = -0.2f;

                Assert.AreEqual(1f, GameAudio.MusicVolume, 0.0001f);
                Assert.AreEqual(0f, GameAudio.SfxVolume, 0.0001f);
                Assert.AreEqual(0.5f, AudioListener.volume, 0.0001f);
            }
            finally
            {
                AudioListener.volume = originalMaster;
                GameAudio.MusicVolume = originalMusic;
                GameAudio.SfxVolume = originalSfx;
            }
        }
    }
}
