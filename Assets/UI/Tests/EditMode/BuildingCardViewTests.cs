using NUnit.Framework;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public sealed class BuildingCardViewTests
    {
        PreviewCatalog catalog;
        BuildingCardView standard, compact;

        [SetUp]
        public void SetUp()
        {
            catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            standard = Create("Standard");
            compact = Create("Compact");
        }

        [TearDown]
        public void TearDown()
        {
            if (standard) Object.DestroyImmediate(standard.gameObject);
            if (compact) Object.DestroyImmediate(compact.gameObject);
        }

        static BuildingCardView Create(string format) => Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<BuildingCardView>($"Assets/UI/Components/BuildingCard{format}.prefab"));

        static Transform Find(BuildingCardView view, string path) => view.transform.Find("Visual/" + path);
        static TMP_Text Text(BuildingCardView view, string path) => Find(view, "Card face/" + path).GetComponent<TMP_Text>();
        static Image Image(BuildingCardView view, string path) => Find(view, path).GetComponent<Image>();

        [Test]
        public void SharedThemeReferencesTheApprovedCompactPrefab()
        {
            var expected = AssetDatabase.LoadAssetAtPath<BuildingCardView>("Assets/UI/Components/BuildingCardCompact.prefab");
            Assert.That(GameplayPresentationTheme.Shared.compactShopCard, Is.SameAs(expected));
            Assert.That(GameplayPresentationTheme.Shared.compactShopCard.GetComponent<RectTransform>().sizeDelta,
                Is.EqualTo(new Vector2(93, 105)));
        }

        [Test]
        public void RandomChoiceDoesNotRepresentInventoryOrHaveAPrice()
        {
            standard.ShowChoiceAction("Random", BuildingCardState.Disabled | BuildingCardState.Focused);
            Assert.That(Text(standard,"Building name").text,Is.EqualTo("Random"));
            Assert.That(Text(standard,"Price row/Gold cost").gameObject.activeSelf,Is.False);
            Assert.That(Image(standard,"Focus or pressed").enabled,Is.True);
            Assert.That(Find(standard,"Empty slot").gameObject.activeSelf,Is.False);
            standard.Show(catalog,-1,TerritoryOwner.Blue,BuildingCardContext.Selected,BuildingCardState.EmptySlot);
            Assert.That(Find(standard,"Empty slot").gameObject.activeSelf,Is.True);
        }

        [Test]
        public void RandomChoiceRejectsAnEmptyPoolAndAFullDeck()
        {
            var production = new LoadoutPresenter(catalog);
            Assert.That(production.HasRandomChoice(0,0),Is.False);
            Assert.That(production.TryRandomChoice(0,0),Is.False);
            int victory = catalog.cards[3].requiredVictory;
            Assert.That(production.TryRandomChoice(0,victory),Is.True);
            Assert.That(production.Equipped(0,3),Is.EqualTo(3));
            Assert.That(production.TryRandomChoice(0,victory),Is.False);
            Assert.That(production.Equipped(1,3),Is.EqualTo(-1));

            var fixture = Object.Instantiate(catalog);
            var cards = Object.Instantiate(catalog.gameplayCards);
            try
            {
                fixture.gameplayCards = cards;
                fixture.cards = (PreviewCard[])catalog.cards.Clone();
                var serialized = new SerializedObject(cards);
                var entries = serialized.FindProperty("cards");
                entries.arraySize = 6;
                for (int id = 4; id <= 5; id++)
                {
                    fixture.cards[id] = new PreviewCard { title = $"Fixture {id}" };
                    entries.GetArrayElementAtIndex(id).FindPropertyRelative("prefab").objectReferenceValue =
                        catalog.gameplayCards.Get(3).prefab;
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var loadout = new LoadoutPresenter(fixture);
                Assert.That(loadout.Choice(0,3,victory,out _),Is.True);
                Assert.That(loadout.Choice(0,4,victory,out _),Is.True);
                Assert.That(loadout.IsAvailable(5,victory),Is.True);
                Assert.That(loadout.HasRandomChoice(0,victory),Is.False);
                Assert.That(loadout.TryRandomChoice(0,victory),Is.False);
                Assert.That(loadout.Equipped(0,0),Is.Zero);
                Assert.That(loadout.EquippedSlot(0,5),Is.EqualTo(-1));
            }
            finally
            {
                Object.DestroyImmediate(cards);
                Object.DestroyImmediate(fixture);
            }
        }

        [TestCase(0, "TerritoryBalloon_Lv1", 66)]
        [TestCase(1, "MiningCamp", 98)]
        [TestCase(2, "CannonTower_Lv1", 60)]
        [TestCase(3, "ShieldTower_Lv1", 43)]
        public void BothTeamsUseTheirOwnCroppedPortraitAndCatalogPrice(int id, string family, int width)
        {
            foreach (var team in new[] { TerritoryOwner.Blue, TerritoryOwner.Red })
            {
                compact.Show(catalog, id, team, BuildingCardContext.HqShop, BuildingCardState.Normal);
                var sprite = Image(compact, "Card face/Portrait").sprite;
                Assert.That(sprite.name, Is.EqualTo($"Card_Art_{family}_{team}"));
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(width, 96)));
                Assert.That(Text(compact, "Price row/Gold cost").text, Is.EqualTo(catalog.gameplayCards.Get(id).cost.ToString()));
                Assert.That(Find(compact, "Card face/Building name"), Is.Null);
            }
        }

        [Test]
        public void ContextAndTransientStatesClearWhenRebound()
        {
            standard.Show(catalog, 0, TerritoryOwner.Blue, BuildingCardContext.Selected, BuildingCardState.Fixed);
            Assert.That(Text(standard, "Price row/Gold cost").text, Is.EqualTo($"{catalog.gameplayCards.Get(0).cost} G / FIXED"));
            Assert.That(Text(standard, "Building name").text, Is.EqualTo(catalog.cards[0].title));
            standard.Show(catalog, 2, TerritoryOwner.Blue, BuildingCardContext.Choices,
                BuildingCardState.Equipped | BuildingCardState.Focused);
            Assert.That(Text(standard, "Status plate/Status text").text, Is.EqualTo("EQUIPPED"));
            Assert.That(Text(standard, "Price row/Gold cost").gameObject.activeSelf, Is.False);
            Assert.That(Image(standard, "Focus or pressed").enabled, Is.True);

            int shield = 3;
            standard.Show(catalog, shield, TerritoryOwner.Red, BuildingCardContext.Choices,
                BuildingCardState.Locked | BuildingCardState.Focused | BuildingCardState.Pressed);
            Assert.That(Text(standard, "Status plate/Status text").text, Is.EqualTo($"WIN L{catalog.cards[shield].requiredVictory}"));
            Assert.That(Image(standard, "Card face/Lock icon").enabled, Is.True);
            Assert.That(Image(standard, "Card face/Portrait shade").enabled, Is.True);
            Assert.That(Image(standard, "Focus or pressed").color, Is.EqualTo((Color)new Color32(244, 202, 112, 255)));

            standard.Show(catalog, -1, TerritoryOwner.Blue, BuildingCardContext.Selected, BuildingCardState.EmptySlot);
            Assert.That(Find(standard, "Empty slot").gameObject.activeSelf, Is.True);
            Assert.That(Image(standard, "Card face/Portrait").sprite, Is.Null);
            Assert.That(Text(standard, "Status plate/Status text").text, Is.Empty);
            Assert.That(Image(standard, "Card face/Lock icon").enabled, Is.False);
            Assert.That(Image(standard, "Card face/Portrait shade").enabled, Is.False);
            Assert.That(Image(standard, "Focus or pressed").enabled, Is.False);

            standard.Show(catalog, 1, TerritoryOwner.Red, BuildingCardContext.Selected, BuildingCardState.Disabled);
            Assert.That(Image(standard, "Card face/Disabled tint").enabled, Is.True);
            standard.Show(catalog, 1, TerritoryOwner.Red, BuildingCardContext.Selected, BuildingCardState.Normal);
            Assert.That(Image(standard, "Card face/Disabled tint").enabled, Is.False);
            Assert.That(Find(standard, "Empty slot").gameObject.activeSelf, Is.False);

            compact.Show(catalog, 1, TerritoryOwner.Red, BuildingCardContext.HqShop, BuildingCardState.Unaffordable);
            Assert.That(Image(compact, "Card face/Portrait shade").enabled, Is.True);
            Assert.That(Image(compact, "Card face/Lock icon").enabled, Is.False);
            Assert.That(Text(compact, "Price row/Gold cost").color, Is.EqualTo((Color)new Color32(255, 183, 150, 255)));
        }

        [Test]
        public void MissingDataAndPortraitsAreSafeAndCardsDoNotConsumeMouseInput()
        {
            standard.Show(null, 500, TerritoryOwner.Red, BuildingCardContext.Selected, BuildingCardState.Normal);
            Assert.That(Find(standard, "Empty slot").gameObject.activeSelf, Is.True);
            var card = catalog.gameplayCards.Get(1);
            var original = card.redCardPortrait;
            try
            {
                card.redCardPortrait = null;
                standard.Show(catalog, 1, TerritoryOwner.Red, BuildingCardContext.Selected, BuildingCardState.Normal);
                Assert.That(Image(standard, "Card face/Portrait").sprite, Is.SameAs(card.icon));
            }
            finally { card.redCardPortrait = original; }
            foreach (var view in new[] { standard, compact })
            {
                Assert.That(view.GetComponentsInChildren<Selectable>(true), Is.Empty);
                foreach (var graphic in view.GetComponentsInChildren<Graphic>(true)) Assert.That(graphic.raycastTarget, Is.False);
            }
        }
    }
}
