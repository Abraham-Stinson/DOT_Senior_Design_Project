using PirateGame.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PirateGame.UI.Editor
{
    internal static class BattleResultVisualPreview
    {
        private const string VictoryMenu = "Tools/UI/Preview Campaign Victory";
        private const string DefeatMenu = "Tools/UI/Preview Campaign Defeat";
        private const string CloseMenu = "Tools/UI/Close Campaign Result Preview";
        private const string PrefabPath = "Assets/UI/Components/BattleResultOverlay.prefab";
        private static BattleResultOverlay preview;
        private static CanvasGroup liveMask;
        private static bool addedMask;
        private static float originalAlpha;
        private static bool originalInteractable, originalRaycasts;
        private static ScreenRouter router;
        private static EventSystem events;
        private static bool restoreNavigation;
        private static GameObject previousSelection;

        [MenuItem(VictoryMenu, true)]
        [MenuItem(DefeatMenu, true)]
        private static bool CanPreview() => FindResult();

        [MenuItem(VictoryMenu)]
        private static void Victory() => Show(true);

        [MenuItem(DefeatMenu)]
        private static void Defeat() => Show(false);

        [MenuItem(CloseMenu, true)]
        private static bool CanClose() => preview;

        [MenuItem(CloseMenu)]
        private static void Close()
        {
            EditorApplication.update -= TrackResult;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            if (preview)
            {
                preview.gameObject.SetActive(false);
                Object.Destroy(preview.gameObject);
            }
            if (liveMask)
            {
                liveMask.alpha = originalAlpha;
                liveMask.interactable = originalInteractable;
                liveMask.blocksRaycasts = originalRaycasts;
                if (addedMask) Object.Destroy(liveMask);
            }
            if (events && router && router.launch.Busy && router.Current is Page.Victory or Page.Defeat)
            {
                events.sendNavigationEvents = restoreNavigation;
                if (previousSelection && previousSelection.activeInHierarchy) events.SetSelectedGameObject(previousSelection);
            }
            preview = null;
            liveMask = null;
            router = null;
            events = null;
            previousSelection = null;
        }

        private static ScreenRouter FindResult()
        {
            if (!EditorApplication.isPlaying) return null;
            var screen = Object.FindFirstObjectByType<ScreenRouter>();
            return screen && screen.launch && screen.launch.Result is { Mode: BattleMode.Campaign, Winner: not MatchWinner.Draw } &&
                screen.Current is Page.Victory or Page.Defeat &&
                (screen.CampaignResult ? screen.CampaignResult.InputReady : screen.View.gameObject.activeInHierarchy) ? screen : null;
        }

        private static void Show(bool victory)
        {
            if (!preview)
            {
                router = FindResult();
                var prefab = AssetDatabase.LoadAssetAtPath<BattleResultOverlay>(PrefabPath);
                var canvas = router ? router.GetComponentInParent<Canvas>() : null;
                if (!canvas || !prefab) return;

                events = EventSystem.current;
                if (events)
                {
                    restoreNavigation = events.sendNavigationEvents;
                    previousSelection = events.currentSelectedGameObject;
                    events.SetSelectedGameObject(null);
                    events.sendNavigationEvents = false;
                }
                preview = Object.Instantiate(prefab, canvas.rootCanvas.transform, false);
                preview.name = prefab.name;
                preview.transform.SetAsLastSibling();
                var liveView = router.CampaignResult ? router.CampaignResult.gameObject : router.View.gameObject;
                addedMask = !liveView.TryGetComponent(out liveMask);
                if (addedMask) liveMask = liveView.AddComponent<CanvasGroup>();
                originalAlpha = liveMask.alpha;
                originalInteractable = liveMask.interactable;
                originalRaycasts = liveMask.blocksRaycasts;
                liveMask.alpha = 0;
                liveMask.interactable = false;
                liveMask.blocksRaycasts = false;
                EditorApplication.update += TrackResult;
                EditorApplication.playModeStateChanged += OnPlayModeChanged;
            }

            var earned = victory ? CampaignChallenge.Victory | CampaignChallenge.Speed : CampaignChallenge.None;
            preview.Present(victory, earned, victory ? 222d : 374d, victory ? .38f : 0f);
            // Display focus without delivering submit input to the preview or its buttons.
            preview.ReplayButton.OnSelect(new BaseEventData(events));
        }

        private static void TrackResult()
        {
            if (!preview || !liveMask || !liveMask.gameObject.activeInHierarchy || !FindResult()) Close();
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Close();
        }
    }
}
