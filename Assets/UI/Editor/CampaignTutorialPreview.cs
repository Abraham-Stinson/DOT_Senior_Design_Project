using System;
using System.Linq;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Economy;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.UI.Editor
{
    public sealed class CampaignTutorialPreview : EditorWindow
    {
        [Serializable] private sealed class CueList { public Cue[] steps; }
        [Serializable] private sealed class Cue
        {
            public string id, text, note, target;
            public string[] keys;
            public int card;
            public Vector2 point;
        }

        private const string Components = "Assets/UI/Components/";
        private static CueList catalog;
        private static Cue cue;
        private static TutorialHUD hud;
        private static TutorialReplayChoice replay;
        private static LevelObjectiveOverlay replayOwner;
        private static CanvasGroup continueHint;
        private static BattlePresentation presentation;
        private static Transform tracked;
        private static bool waiting, replayRequested, cargoCancel, currentShop;
        private static string shown;
        private int index;

        [MenuItem("Tools/UI/Preview Campaign Tutorial")]
        private static void Open() => GetWindow<CampaignTutorialPreview>("Campaign Tutorial");

        private static CueList Catalog => catalog ??= JsonUtility.FromJson<CueList>(
            AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/UI/CampaignTutorialPresentation.json").text);

        private void OnGUI()
        {
            if (!EditorApplication.isPlaying)
            {
                EditorGUILayout.HelpBox("Open Campaign → First Voyage in Play Mode.", MessageType.Info);
                return;
            }
            index = EditorGUILayout.Popup("Tutorial view", index, Catalog.steps.Select(step => step.id + "  " + step.text).ToArray());
            bool pausePreview = EditorGUILayout.Toggle("Preview Speed waiting", waiting);
            bool showCancel = EditorGUILayout.Toggle("Show cargo cancel", cargoCancel);
            if (pausePreview != waiting || showCancel != cargoCancel)
            {
                waiting = pausePreview;
                cargoCancel = showCancel;
                shown = null;
                if (presentation) presentation.SetTutorialSpeedWaitingVisual(waiting);
            }
            if (GUILayout.Button("Show tutorial view")) Show(Catalog.steps[index].id, waiting);
            if (GUILayout.Button("Show Objective replay choices")) ShowReplay();
            if (GUILayout.Button("Close preview")) Hide();
            EditorGUILayout.HelpBox("Use the game's controls to open the shop, carry a card or build a tower. A target appears only while its real view is available. Preview Objective choices before confirming the Objective.", MessageType.Info);
        }

        private void OnDisable() => Hide();

        public static void Show(string id, bool speedWaiting = true)
        {
            CloseReplay();
            replayRequested = false;
            cue = Catalog.steps.Single(step => step.id == id);
            waiting = speedWaiting;
            shown = null;
            StartPreview();
        }

        public static void ShowReplay()
        {
            CloseHud();
            cue = null;
            replayRequested = true;
            StartPreview();
        }

        private static void StartPreview()
        {
            EditorApplication.update -= Refresh;
            EditorApplication.update += Refresh;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            Refresh();
        }

        private static void Refresh()
        {
            if (!EditorApplication.isPlaying) return;
            var launch = Object.FindFirstObjectByType<BattleLaunchService>();
            if (!launch || launch.Context is not { Mode: BattleMode.Campaign, CampaignLevelId: 1 } || launch.Result.HasValue)
            {
                CloseHud();
                CloseReplay();
                return;
            }
            if (replayRequested)
            {
                var objective = Object.FindFirstObjectByType<LevelObjectiveOverlay>();
                if (!objective || !objective.CanContinue) { CloseReplay(); return; }
                if (replay && replayOwner == objective) return;
                CloseReplay();
                if (objective.GetComponentInChildren<TutorialReplayChoice>(true)) return;
                replayOwner = objective;
                var content = objective.transform.Find("ReferenceFrame/Content");
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Components + "TutorialReplayChoice.prefab");
                replay = Object.Instantiate(asset, content, false).GetComponent<TutorialReplayChoice>();
                replay.name = asset.name;
                continueHint = content.Find("ContinueHint").GetComponent<CanvasGroup>();
                continueHint.gameObject.SetActive(false);
                replay.PresentFocus(false);
                return;
            }
            if (!launch.IsActive || cue == null ||
                Object.FindFirstObjectByType<BattleMatch>() is { SpeedChallengeSeconds: null }) { CloseHud(); return; }
            var field = Object.FindFirstObjectByType<BattleFieldHud>();
            if (!field) return;
            if (!hud)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Components + "TutorialHUD.prefab");
                hud = Object.Instantiate(asset, field.GetComponentInParent<Canvas>().rootCanvas.transform, false).GetComponent<TutorialHUD>();
                hud.name = asset.name;
                presentation = field.GetComponent<BattlePresentation>();
                shown = null;
            }
            if (!presentation) presentation = field.GetComponent<BattlePresentation>();
            var card = cue.target == "card" && presentation ? presentation.VisibleTutorialBuildingCard(launch.Context.LocalTeam, cue.card) : null;
            bool shopOpen = card;
            if (presentation) presentation.SetTutorialSpeedWaitingVisual(waiting);
            hud.SetSuspended(Time.timeScale == 0f);
            if (shown != cue.id || cue.target == "card" && currentShop != shopOpen)
            {
                shown = cue.id;
                currentShop = shopOpen;
                var controls = cue.target == "card" && !shopOpen ? new[] { "SPACE" } : cue.keys;
                bool showCancel = cargoCancel && cue.target is "placement" or "gold";
                string note = showCancel ? "Press X to cancel the carried building." : cue.note;
                if (showCancel) controls = new[] { "SPACE", "X" };
                hud.Show(cue.text, controls, note);
                tracked = null;
            }
            if (cue.id == "T14") { hud.Hide(); return; }
            PositionTarget(field, launch.Context, card);
        }

        private static void PositionTarget(BattleFieldHud field, BattleLaunchContext context, RectTransform cardTarget)
        {
            var match = Object.FindFirstObjectByType<BattleMatch>();
            Transform target = null;
            Vector3 offset = default;
            Func<bool> valid = null;
            switch (cue.target)
            {
                case "card" when cardTarget:
                    target = cardTarget;
                    break;
                case "card":
                case "hq":
                    var ship = match ? match.PlayerHeadquarters : null;
                    if (ship && !ship.IsDead)
                    {
                        target = ship.transform;
                        if (ship.TryGetComponent<ClassicPirateArt>(out var art) && art.TryGetVisualBounds(out var bounds))
                            offset = new Vector3(bounds.center.x, bounds.max.y) - target.position;
                        valid = () => ship && !ship.IsDead;
                    }
                    break;
                case "placement":
                    target = PlacementMarker(field, context, cue.point, .1f,
                        cue.id == "T09" ? "groundNodeSprite" : "airNodeSprite", out valid);
                    offset = Vector3.up * .22f;
                    break;
                case "gold":
                    var deposit = GoldDeposit.ActiveDeposits.FirstOrDefault(d => d.gameObject.scene == field.gameObject.scene && d.DepositId == 1);
                    if (deposit && deposit.IsAvailable)
                    {
                        target = PlacementMarker(field, context, deposit.Position, .45f, "goldNodeSprite", out valid);
                        if (target) offset = Vector3.up * .22f;
                        else
                        {
                            target = deposit.transform;
                            offset = Vector3.up * .38f;
                            valid = () => deposit && deposit.IsAvailable;
                        }
                    }
                    break;
                case "tower":
                    var tower = CannonTower.ActiveTowers.FirstOrDefault(t => t.gameObject.scene == field.gameObject.scene && t.Owner == context.LocalTeam);
                    if (tower && tower.TryGetComponent<BuildingConstruction>(out var build) && build.Completed)
                    {
                        target = tower.DockPoint;
                        offset = Vector3.up * .45f;
                    }
                    break;
            }
            if (target == tracked) return;
            tracked = target;
            if (!target) hud.Targets.Clear();
            else if (target is RectTransform card) hud.Targets.FollowCard(card);
            else hud.Targets.FollowWorld(target, Camera.main, offset, valid);
        }

        private static Transform PlacementMarker(BattleFieldHud field, BattleLaunchContext context, Vector2 point,
            float columnTolerance, string spriteField, out Func<bool> valid)
        {
            valid = null;
            var placement = Object.FindObjectsByType<BuildingPlacementController>(FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == field.gameObject.scene && value.name == context.LocalTeam + "BuildingPlacement");
            if (!placement || !placement.IsCarrying) return null;
            var sprite = new SerializedObject(placement).FindProperty(spriteField).objectReferenceValue;
            var node = placement.transform.Cast<Transform>()
                .Where(t => t.name == "PlacementNode" && t.gameObject.activeInHierarchy && Mathf.Abs(t.position.x - point.x) < columnTolerance)
                .Select(t => t.GetComponentInChildren<SpriteRenderer>())
                .Where(marker => marker && marker.enabled && marker.sprite && marker.sprite == sprite)
                .OrderBy(marker => Vector2.SqrMagnitude((Vector2)marker.transform.parent.position - point)).FirstOrDefault();
            if (!node) return null;
            valid = () => node && placement && placement.IsCarrying && node.enabled && node.sprite == sprite;
            return node.transform;
        }

        public static void Hide()
        {
            EditorApplication.update -= Refresh;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            cue = null;
            replayRequested = false;
            CloseReplay();
            CloseHud();
        }

        private static void CloseHud()
        {
            if (presentation) presentation.SetTutorialSpeedWaitingVisual(false);
            if (hud) { hud.gameObject.SetActive(false); Object.Destroy(hud.gameObject); }
            hud = null;
            presentation = null;
            tracked = null;
        }

        private static void CloseReplay()
        {
            if (continueHint) continueHint.gameObject.SetActive(true);
            if (replay) { replay.gameObject.SetActive(false); Object.Destroy(replay.gameObject); }
            continueHint = null;
            replay = null;
            replayOwner = null;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) Hide();
        }
    }
}
