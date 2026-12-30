using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using PirateGame.Networking;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public sealed class ScreenAssetTests
    {
        [TestCase(BattleMode.LocalPvP, MatchWinner.Blue, TerritoryOwner.Blue, "PLAYER 1 WINS", "19 / 30 HP", "4 / 30 HP")]
        [TestCase(BattleMode.LocalPvP, MatchWinner.Red, TerritoryOwner.Blue, "PLAYER 2 WINS", "19 / 30 HP", "4 / 30 HP")]
        [TestCase(BattleMode.LocalPvP, MatchWinner.Draw, TerritoryOwner.Blue, "DRAW", "19 / 30 HP", "4 / 30 HP")]
        [TestCase(BattleMode.BattleVsAI, MatchWinner.Red, TerritoryOwner.Red, "VICTORY", "4 / 30 HP", "19 / 30 HP")]
        public void SkirmishResultUsesSharedPrefabAndSnapshot(BattleMode mode, MatchWinner winner, TerritoryOwner team,
            string expectedTitle, string playerHealth, string opponentHealth)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Components/BattleResultOverlay.prefab");
            var instance = UnityEngine.Object.Instantiate(prefab);
            try
            {
                var overlay = instance.GetComponent<BattleResultOverlay>();
                var snapshot = new SkirmishMatchMetrics(73.9, 19, 30, 4, 30);
                var result = new BattleMatchResult(winner, mode, team, 0, false, skirmishMetrics: snapshot);
                typeof(BattleResultOverlay).GetMethod("PresentSkirmish",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(overlay, new object[] { result });
                var content = instance.transform.Find("ResultContent");
                Assert.AreEqual(expectedTitle, content.Find("ResultTitle").GetComponent<TMP_Text>().text);
                Assert.IsFalse(content.Find("StarGroup").gameObject.activeSelf);
                Assert.AreEqual("01:13", Value("Victory"));
                Assert.AreEqual(playerHealth, Value("Speed"));
                Assert.AreEqual(opponentHealth, Value("Survival"));
                Assert.AreEqual("Rematch", overlay.ReplayButton.GetComponentInChildren<TMP_Text>().text);
                Assert.AreEqual("Return to Skirmish", overlay.ReturnToCampaignButton.GetComponentInChildren<TMP_Text>().text);

                string Value(string row) => content.Find("ChallengeResultsPanel/" + row + "Row/Value").GetComponent<TMP_Text>().text;
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }

        static string[] Screens() => AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/UI/Screens"})
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p=>p).ToArray();

        [TestCaseSource(nameof(Screens))]
        public void ScreenIsEditableAndIndependentOfReferenceImages(string path)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var view=asset.GetComponent<ScreenView>();
            Assert.NotNull(view);
            Assert.IsNotEmpty(asset.GetComponentsInChildren<TextMeshProUGUI>(true));
            Assert.AreEqual(view.references.Length,view.references.Select(p=>p.key).Distinct().Count());
            Assert.IsTrue(view.references.All(pair=>pair.target && pair.target.transform.IsChildOf(view.transform)));
            Assert.IsTrue(view.GetComponentsInChildren<MenuCommand>(true).All(c=>c.GetComponent<Button>()!=null));
            Assert.IsTrue(view.GetComponentsInChildren<WireframeShape>(true).All(g=>g.points.Length>=2 && g.GetComponent<CanvasRenderer>()!=null));
            Assert.IsFalse(AssetDatabase.GetDependencies(path).Any(p=>p.Contains("M1_UI_Reference_v2")));
        }

        [Test] public void AllPagesExistAndWindowsGameplayStartsAtMainMenu()
        {
            var pages=Screens().Select(path=>AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ScreenView>().page).OrderBy(x=>x).ToArray();
            CollectionAssert.AreEqual(Enum.GetValues(typeof(Page)),pages);
            const string profilePath = "Assets/Settings/Build Profiles/Windows_Gameplay.asset";
            var active = BuildProfile.GetActiveBuildProfile();
            var profile = AssetDatabase.GetAssetPath(active) == profilePath
                ? active : AssetDatabase.LoadAssetAtPath<BuildProfile>(profilePath);
            Assert.IsNotNull(profile);
            CollectionAssert.AreEqual(new[] {
                "Assets/Scenes/MainMenu.unity", "Assets/Gameplay/Scenes/Campaign_01.unity",
                "Assets/Gameplay/Scenes/Campaign_02.unity", "Assets/Gameplay/Scenes/Campaign_03.unity",
                "Assets/Gameplay/Scenes/Competitive_01.unity"
            }, profile.scenes.Where(s=>s.enabled).Select(s=>s.path));
            var steam = AssetDatabase.LoadAssetAtPath<SteamNetworkSettings>(
                "Assets/Networking/Configuration/SteamNetworkSettings.asset");
            Assert.IsNotNull(steam);
            Assert.IsTrue(steam.OfflineRelease, "The first Windows release is offline-only");
        }

        [Test] public void CampaignAssetsPreserveMapResolutionPivotAndBorders()
        {
            const string root = "Assets/UI/Art/Campaign/Sprites/";
            foreach (string name in new[] { "Campaign_WorldMap_Background", "Campaign_WorldMap_Route" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(root + name + ".png");
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(root + name + ".png");
                Assert.AreEqual(8192, importer.GetPlatformTextureSettings("Standalone").maxTextureSize);
                Assert.AreEqual(new Vector2(5760,2160), sprite.rect.size);
                Assert.AreEqual(new Vector2(2880,1080), sprite.pivot);
                Assert.AreEqual(100,sprite.pixelsPerUnit);
                Assert.IsFalse(importer.mipmapEnabled);
                Assert.IsFalse(importer.isReadable);
            }
            var ship = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Campaign_Ship.png");
            Assert.AreEqual(new Vector2(400,240),ship.rect.size);
            Assert.AreEqual(new Vector2(200,120),ship.pivot);
            Assert.AreEqual(400,ship.pixelsPerUnit);
            var panel = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Campaign_LevelPanel.png");
            Assert.AreEqual(Vector4.one * 24,panel.border);
            var track = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Campaign_Progress_Track.png");
            Assert.AreEqual(new Vector4(12,9,12,9),track.border);
            var fill = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Campaign_Progress_Fill.png");
            Assert.AreEqual(new Vector4(8,6,8,6),fill.border);
        }

        [Test] public void MainMenuUsesImportedKitAndAuthenticFontFacesWithTurkishGlyphs()
        {
            const string kit = "Assets/UI/Art/Design_System";
            var view = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Screens/02_MainMenu.prefab").GetComponent<ScreenView>();
            var style = AssetDatabase.LoadAssetAtPath<MenuKitStyle>(kit + "/MenuKitStyle.asset");
            foreach (Sprite sprite in new[] { style.normal, style.selected, style.pressed, style.disabled, style.secondaryFocus })
            {
                Assert.AreEqual(new Vector4(24, 24, 24, 24), sprite.border);
                Assert.AreEqual(100, sprite.pixelsPerUnit);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite));
                Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                Assert.IsTrue(importer.alphaIsTransparency);
                Assert.IsFalse(importer.mipmapEnabled);
            }
            foreach (string weight in new[] { "Regular", "SemiBold", "Bold", "ExtraBold" })
                CheckFace(kit + "/Fonts/Nunito/Nunito-" + weight, "Nunito", weight);
            var title = view.Item("menu").transform.Find("Game Title").GetComponent<TMP_Text>();
            Assert.AreSame(CheckFace(kit + "/Fonts/Grenze/Grenze-ExtraBold", "Grenze", "ExtraBold"), title.font);
            Assert.AreEqual("BOOM & BALLOON", title.text);
            foreach (string key in new[] { "campaign", "skirmish", "multiplayer", "settings", "credits", "quit" })
            {
                var item = view.Item(key);
                Assert.IsNotNull(item.GetComponent<MenuKitButton>());
                var label = item.GetComponentInChildren<TMP_Text>();
                Assert.AreEqual(FontStyles.Normal, label.fontStyle);
                Assert.AreEqual(label.fontSize == 43 ? "ExtraBold" : "Bold", label.font.faceInfo.styleName.Replace(" ", ""));
                Assert.AreEqual(Image.Type.Sliced, item.transform.Find("Visual/Surface").GetComponent<Image>().type);
            }

            static TMP_FontAsset CheckFace(string path, string family, string weight)
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path + " SDF.asset");
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<Font>(path + ".ttf"));
                Assert.IsNotNull(font);
                Assert.AreEqual(family, font.faceInfo.familyName);
                Assert.AreEqual(weight, font.faceInfo.styleName.Replace(" ", ""));
                Assert.IsTrue("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzÇĞİÖŞÜçğıöşü".All(letter => font.HasCharacter(letter)));
                return font;
            }
        }

        [Test] public void BattleHudHasNoPreviewWorldOrNavigationDependency()
        {
            const string path="Assets/UI/Components/BattleHud.prefab";
            var h=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<BattleHud>();
            Assert.AreEqual(5,h.slots.Length); Assert.AreEqual(3,h.objectives.Length);
            Assert.IsEmpty(h.GetComponentsInChildren<MenuCommand>(true));
            Assert.IsEmpty(h.GetComponentsInChildren<SpriteRenderer>(true));
            Assert.IsFalse(AssetDatabase.GetDependencies(path).Any(p=>p.StartsWith("Assets/Networking/") ||
                p.Contains("PreviewCatalog") || p.Contains("UI/Screens/")));
            foreach(var button in h.GetComponentsInChildren<Button>(true)) Assert.NotNull(button.GetComponent<ButtonFeedback>());
        }

        [Test] public void CampaignRequiresWinningTheRewardLevelAndResetsBetweenPreviews()
        {
            var progress=new CampaignPreviewProgress();
            Assert.IsFalse(progress.RecordPreviewWin(2));Assert.AreEqual(0,progress.LastVictory);
            Assert.IsTrue(progress.RecordPreviewWin(1));Assert.AreEqual(2,progress.AccessibleLevel);
            var hand=new PreviewLoadout();
            var catalog=AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            Assert.IsFalse(hand.Add(3,catalog,progress.LastVictory));
            Assert.IsTrue(progress.RecordPreviewWin(2));Assert.IsTrue(hand.Add(3,catalog,progress.LastVictory));
            Assert.IsFalse(progress.RecordPreviewWin(2));
            Assert.IsTrue(progress.RecordResult(new BattleMatchResult(MatchWinner.Blue, BattleMode.Campaign,
                TerritoryOwner.Blue, 3, true)));
            Assert.AreEqual(CampaignChallenge.Victory, progress.ChallengesFor(3));
            Assert.AreEqual(3, progress.AccessibleLevel);
            Assert.IsNull(BattleLaunchContext.CampaignScenePath(4));
            Assert.AreEqual(0,new CampaignPreviewProgress().LastVictory);
        }

        [Test] public void SlotsRejectDuplicatesAndLocksAndRespectCapacity()
        {
            var data=AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var hand=new PreviewLoadout();
            Assert.IsFalse(hand.Remove(0));
            Assert.IsFalse(hand.Add(1,data,1));
            Assert.IsFalse(hand.Add(3,data,1));
            Assert.IsTrue(hand.Add(3,data,2));
            Assert.IsTrue(hand.Add(4,data,4));
            Assert.IsFalse(hand.Add(5,data,8));
            Assert.IsTrue(hand.Remove(1));
            Assert.IsTrue(hand.Add(5,data,8,1));
            Assert.AreEqual(5,hand[1]);Assert.AreEqual(0,hand[0]);
        }
    }
}
