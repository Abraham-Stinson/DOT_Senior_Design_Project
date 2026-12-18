#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using PirateGame.Gameplay.Territory;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PirateGame.UI.Tests
{
    public sealed class BuildingCardViewPlayTests
    {
        [UnityTest]
        public IEnumerator PressUsesUnscaledTimeAndLeavesSlotLayoutUntouched()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<BuildingCardView>("Assets/UI/Components/BuildingCardCompact.prefab");
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var canvas = new GameObject("Card test canvas", typeof(Canvas));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var card = Object.Instantiate(prefab, canvas.transform);
            var slot = (RectTransform)card.transform;
            slot.sizeDelta = new Vector2(62, 70);
            var visual = slot.Find("Visual");
            float timeScale = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                card.Show(catalog, 2, TerritoryOwner.Blue, BuildingCardContext.HqShop, BuildingCardState.Pressed);
                Assert.That(visual.Find("Focus or pressed").GetComponent<Image>().color,
                    Is.EqualTo((Color)new Color32(201, 155, 66, 255)));
                yield return null;
                var price = visual.Find("Card face/Price row/Gold cost").GetComponent<TMP_Text>();
                Canvas.ForceUpdateCanvases();
                price.ForceMeshUpdate();
                Assert.That(price.isTextTruncated, Is.False);
                Assert.That(price.textInfo.characterCount, Is.EqualTo(price.text.Length));
                Assert.That(slot.sizeDelta, Is.EqualTo(new Vector2(62, 70)));
                Assert.That(slot.localScale, Is.EqualTo(Vector3.one));
                yield return new WaitForSecondsRealtime(.22f);
                Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
                card.Show(catalog, -1, TerritoryOwner.Blue, BuildingCardContext.HqShop, BuildingCardState.EmptySlot);
                Assert.That(visual.Find("Focus or pressed").GetComponent<Image>().enabled, Is.False);
                Assert.That(visual.Find("Card face/Price row/Gold cost").GetComponent<TMP_Text>().text, Is.Empty);
                LogAssert.NoUnexpectedReceived();
            }
            finally
            {
                Time.timeScale = timeScale;
                Object.Destroy(canvas);
            }
        }
    }
}
#endif
