using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace PirateGame.UI.Editor
{
    public sealed class SettingsMenuVisualPreview : EditorWindow
    {
        public enum Scenario { MainMenu, Display, Graphics, Audio, FocusedValue, FromPauseMenu }

        const string Pending = "PirateGame.SettingsPreview.Pending";
        const string PreviousScene = "PirateGame.SettingsPreview.StartScene";
        const string OwnsScene = "PirateGame.SettingsPreview.OwnsScene";
        const string SampleScene = "Assets/Scenes/SampleScene.unity";
        const string Kit = "Assets/UI/Art/Design_System/";
        const string Components = "Assets/UI/Components/";
        static GameObject current;
        static SettingsMenuView view;
        [SerializeField] Scenario scenario;
        [MenuItem("Tools/UI/Preview Settings Menu")]
        static void Open() => GetWindow<SettingsMenuVisualPreview>("Settings Preview");

        [InitializeOnLoadMethod]
        static void Initialize() => EditorApplication.playModeStateChanged += PlayModeChanged;

        static void PlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) Clear();
            if (change == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(OwnsScene,false))
            {
                var path = SessionState.GetString(PreviousScene,"");
                EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.EraseBool(OwnsScene);
                SessionState.EraseString(PreviousScene);
                SessionState.EraseInt(Pending);
            }
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            int requested = SessionState.GetInt(Pending,-1);
            if (requested < 0) return;
            SessionState.EraseInt(Pending);
            Show((Scenario)requested);
        }

        void OnGUI()
        {
            var selection = (Scenario)EditorGUILayout.EnumPopup("Game View",scenario);
            if (selection != scenario)
            {
                scenario = selection;
                if (current) Show(scenario);
            }
            EditorGUILayout.HelpBox("Sample values are isolated from game settings. The pause scenario uses the Competitive map and the existing pause tint.",MessageType.Info);
            if (GUILayout.Button("Show in Game View"))
            {
                if (EditorApplication.isPlaying) Show(scenario);
                else
                {
                    SessionState.SetString(PreviousScene,AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                    SessionState.SetBool(OwnsScene,true);
                    SessionState.SetInt(Pending,(int)scenario);
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SampleScene);
                    EditorApplication.EnterPlaymode();
                }
            }
            using (new EditorGUI.DisabledScope(!current))
                if (GUILayout.Button("Close preview")) Clear();
        }

        public static void Show(Scenario scenario)
        {
            if (!EditorApplication.isPlaying) return;
            if (FindFirstObjectByType<ScreenRouter>())
            {
                Debug.LogWarning("Exit the current Play Mode session before starting the isolated Settings preview.");
                return;
            }
            Clear();
            current = new GameObject("Settings Visual Preview",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
            current.hideFlags = HideFlags.DontSave;
            var canvas = current.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = current.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080);
            scaler.matchWidthOrHeight = .5f;
            bool pause = scenario == Scenario.FromPauseMenu;
            Color? tint = pause
                ? AssetDatabase.LoadAssetAtPath<GameObject>(Components + "PauseMenu.prefab")
                    .transform.Find("BackgroundDimmer").GetComponent<Image>().color : null;
            var state = new SettingsState(new SamplePlatform());
            if (scenario == Scenario.FocusedValue) state.Change(1,1,1);
            int category = scenario switch
            {
                Scenario.Graphics or Scenario.FocusedValue => 1,
                Scenario.Audio or Scenario.FromPauseMenu => 2,
                _ => 0
            };
            view = new SettingsMenuView(current.transform,
                AssetDatabase.LoadAssetAtPath<GameObject>(Components + "ConfirmationDialog.prefab"),state,
                AssetDatabase.LoadAssetAtPath<Sprite>(pause
                    ? "Assets/UI/Art/Skirmish/Competitive_01_Thumbnail.png"
                    : Kit + "Sprites/MainMenu_Background.png"),tint,
                Font("Pirata_One/PirataOne-Regular"),Font("Nunito/Nunito-Bold"),Font("Nunito/Nunito-ExtraBold"),
                AssetDatabase.LoadAssetAtPath<MenuKitButton>(Components + "PrimaryMenuButton.prefab"),
                Clear,category,scenario == Scenario.MainMenu ? -1 : scenario == Scenario.FocusedValue ? 1 : 0);
            InputSystem.onAfterUpdate += ReadKeyboard;
            EditorApplication.update += CheckTime;
            var gameView = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (gameView != null) GetWindow(gameView).Focus();
        }

        static TMP_FontAsset Font(string path) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Kit + "Fonts/" + path + " SDF.asset");

        static void Clear()
        {
            InputSystem.onAfterUpdate -= ReadKeyboard;
            EditorApplication.update -= CheckTime;
            view?.Dispose();
            view = null;
            if (!current) return;
            current.SetActive(false);
            Destroy(current);
            current = null;
        }

        static void ReadKeyboard()
        {
            if (view == null || InputState.currentUpdateType != InputUpdateType.Dynamic ||
                EditorWindow.focusedWindow?.GetType().Name != "GameView") return;
            view.Tick(SettingsMenuView.ReadKeyboard(Keyboard.current),Time.realtimeSinceStartupAsDouble);
        }

        static void CheckTime()
        {
            if (view?.State.Confirming == true)
                view.Tick(default,Time.realtimeSinceStartupAsDouble);
        }

        private sealed class SamplePlatform : ISettingsPlatform
        {
            public DisplaySetting Display { get; private set; } = new(new Vector2Int(1920,1080),FullScreenMode.FullScreenWindow);
            public System.Collections.Generic.IReadOnlyList<Vector2Int> Resolutions { get; } =
                new[] { new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440) };
            public System.Collections.Generic.IReadOnlyList<FullScreenMode> Modes { get; } =
                new[] { FullScreenMode.Windowed,FullScreenMode.FullScreenWindow,FullScreenMode.ExclusiveFullScreen };
            public bool VSync { get; private set; }
            public int Fps { get; private set; } = 60;
            public Vector3Int Volume { get; private set; } = new(100,65,80);
            public void SetDisplay(DisplaySetting value) => Display = value;
            public void SetGraphics(bool vsync,int fps) => (VSync,Fps) = (vsync,fps);
            public void SetVolume(Vector3Int volume) => Volume = volume;
        }
    }
}