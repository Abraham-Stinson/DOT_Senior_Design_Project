using System.Linq;
using PirateGame.Gameplay;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace PirateGame.UI.Editor
{
    public sealed class BattlePreparationVisualPreview : EditorWindow
    {
        public enum State
        {
            PlayerTwoWaiting, AvailableFocused, EquippedFocused, LockedFocused, BothSelecting, BothReady, AiSelecting, SelectedMap,
            SharedKeyboard, ReadyConfirmation, AiReadyConfirmation, AiNormal, AiHard
        }

        const string Pending = "PirateGame.BattlePreparationPreview.Pending";
        const string PreviousStartScene = "PirateGame.BattlePreparationPreview.StartScene";
        const string OwnsStartScene = "PirateGame.BattlePreparationPreview.OwnsStartScene";
        [SerializeField] State state;
        static GameObject current;
        static State displayed;
        static bool mapHeld;
        static int blueFocus = -1, redFocus = -1;

        [MenuItem("Tools/UI/Preview Battle Preparation")]
        static void Open() => GetWindow<BattlePreparationVisualPreview>("Battle Preparation");

        [InitializeOnLoadMethod]
        static void WatchPlayMode()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingPlayMode) Clear();
                if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(OwnsStartScene,false))
                {
                    var previous = SessionState.GetString(PreviousStartScene,"");
                    EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
                    SessionState.EraseBool(OwnsStartScene);
                    SessionState.EraseString(PreviousStartScene);
                    SessionState.EraseInt(Pending);
                }
                if (change != PlayModeStateChange.EnteredPlayMode) return;
                int pending = SessionState.GetInt(Pending, -1);
                if (pending < 0) return;
                SessionState.EraseInt(Pending);
                Show((State)pending);
            };
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Battle Preparation", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Visual scenarios use the live Battle Preparation view with temporary loadouts.", MessageType.Info);
            var selected = (State)EditorGUILayout.EnumPopup("Game View scenario", state);
            if (selected != state)
            {
                state = selected;
                if (EditorApplication.isPlaying) Show(state);
            }
            if (current && state != State.SelectedMap)
            {
                var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
                string[] labels = new[] { "Scenario default", "Random" }.Concat(catalog.cards.Skip(1).Select(entry => entry.title)).ToArray();
                int blue = EditorGUILayout.Popup("Player 1 detail", blueFocus + 1, labels) - 1;
                int red = EditorGUILayout.Popup("Player 2 detail", redFocus + 1, labels) - 1;
                if (blue != blueFocus || red != redFocus)
                {
                    blueFocus = blue;
                    redFocus = red;
                    Rebuild(displayed);
                }
            }
            if (GUILayout.Button("Show in Game View"))
            {
                if (EditorApplication.isPlaying) Show(state);
                else
                {
                    SessionState.SetString(PreviousStartScene,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                    SessionState.SetBool(OwnsStartScene,true);
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity");
                    SessionState.SetInt(Pending, (int)state);
                    EditorApplication.EnterPlaymode();
                }
            }
            using (new EditorGUI.DisabledScope(!current))
                if (GUILayout.Button("Close preview")) Clear();
            if (current) EditorGUILayout.LabelField("Showing", ObjectNames.NicifyVariableName(displayed.ToString()));
        }

        static void Clear()
        {
            InputSystem.onEvent -= ReadMapKey;
            DestroyView();
        }

        static void DestroyView()
        {
            if (!current) return;
            current.SetActive(false);
            Destroy(current);
            current = null;
        }

        public static void Show(State state)
        {
            if (!EditorApplication.isPlaying) return;
            var router = FindFirstObjectByType<ScreenRouter>();
            if (router && router.launch && router.launch.Busy)
            {
                Debug.LogWarning("Close the current battle before opening the static Battle Preparation preview.");
                return;
            }
            Clear();
            displayed = state;
            mapHeld = false;
            blueFocus = redFocus = -1;
            Rebuild(state);
            InputSystem.onEvent += ReadMapKey;
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) GetWindow(gameView).Focus();
        }

        static void Rebuild(State state)
        {
            DestroyView();
            const string fonts = "Assets/UI/Art/Design_System/Fonts/";
            var art = new BattlePreparationView.Artwork
            {
                key = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Art/Design_System/Sprites/UI_Button_Selected.png"),
                lockIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Art/BuildingCards/Common/Card_Lock_Icon.png"),
                title = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fonts + "Pirata_One/PirataOne-Regular SDF.asset"),
                bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fonts + "Nunito/Nunito-Bold SDF.asset"),
                extra = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fonts + "Nunito/Nunito-ExtraBold SDF.asset"),
                card = AssetDatabase.LoadAssetAtPath<BuildingCardView>("Assets/UI/Components/BuildingCardStandard.prefab"),
                button = AssetDatabase.LoadAssetAtPath<MenuKitButton>("Assets/UI/Components/PrimaryMenuButton.prefab")
            };
            var catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
            var maps = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UI/Screens/05_MapSelection.prefab")
                .GetComponentInChildren<SkirmishMapSelection>(true);
            var loadout = new LoadoutPresenter(catalog);
            bool solo = state is State.AiSelecting or State.AiReadyConfirmation or State.AiNormal or State.AiHard;
            bool ready = state == State.BothReady;
            bool shared = state == State.SharedKeyboard;
            bool joined = state is State.BothSelecting or State.BothReady or State.ReadyConfirmation;
            int victory = state == State.BothSelecting ? catalog.cards[BattleCards.Shield].requiredVictory : 0;
            if (victory > 0) loadout.Choice(1,BattleCards.Shield,victory,out _);
            if (state == State.AvailableFocused) loadout.Slot(0,2);
            int blue = blueFocus >= 0 ? blueFocus : state switch
            {
                State.PlayerTwoWaiting or State.SharedKeyboard => 0,
                State.LockedFocused => BattleCards.Shield,
                State.AiSelecting => 1,
                _ => 2
            };
            int red = redFocus >= 0 ? redFocus : victory > 0 ? BattleCards.Shield : 1;
            var view = new BattlePreparationView(null,art,catalog,loadout,solo);
            var router = FindFirstObjectByType<ScreenRouter>();
            view.SetMap(maps.FindMap(router && !string.IsNullOrEmpty(router.SkirmishMap)
                ? router.SkirmishMap : BattleLaunchContext.CompetitiveMap));
            int difficulty = state == State.AiNormal ? 1 : state == State.AiHard ? 2 : 0;
            view.Present(Seat(0,blue,true),Seat(1,red,joined),victory,shared,ready,difficulty,state != State.AiReadyConfirmation);
            view.ShowMap(state == State.SelectedMap);
            current = view.Root;

            BattlePreparationView.Seat Seat(int player, int id, bool connected)
            {
                var hint = BattlePreparationView.ActionHint.None;
                if (!ready && id == 0 && loadout.HasRandomChoice(player,victory))
                    hint = BattlePreparationView.ActionHint.Pick;
                else if (!ready && id > 0)
                {
                    if (loadout.EquippedSlot(player,id) > 0) hint = BattlePreparationView.ActionHint.Unpick;
                    else if (loadout.IsAvailable(id,victory)) hint = BattlePreparationView.ActionHint.Pick;
                }
                var phase = ready ? BattlePreparationView.ReadyPhase.Ready :
                    player == 0 && state is State.ReadyConfirmation or State.AiReadyConfirmation
                        ? BattlePreparationView.ReadyPhase.Confirmation : BattlePreparationView.ReadyPhase.Selecting;
                return new BattlePreparationView.Seat(id,connected,phase,false,loadout.CanConfirm(player,victory),
                    player == 0 ? "KEYBOARD" : "CONTROLLER",player == 0 ? "SPACE" : "A",
                    player == 0 ? "X" : "B",player == 0 ? "Z" : "LB",hint,loadout.HasRandomChoice(player,victory),0);
            }
        }

        static void ReadMapKey(InputEventPtr input, InputDevice device)
        {
            if (!current || displayed == State.SelectedMap || device is not Keyboard keyboard ||
                (!input.IsA<StateEvent>() && !input.IsA<DeltaStateEvent>()) ||
                !keyboard.zKey.ReadValueFromEvent(input, out float pressed)) return;
            bool held = pressed >= .5f;
            if (held == mapHeld) return;
            mapHeld = held;
            EditorApplication.delayCall += () =>
            {
                if (current && EditorApplication.isPlaying && mapHeld == held)
                    Rebuild(held ? State.SelectedMap : displayed);
            };
        }

    }
}
