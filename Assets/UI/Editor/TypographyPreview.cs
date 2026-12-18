using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace PirateGame.UI.Editor
{
    [InitializeOnLoad]
    internal static class TypographyPreview
    {
        private const string Menu = "Tools/UI/Preview Typography/";
        private const string Folder = "Assets/UI/Editor/TypographyComparison/";
        private const string OriginalPath =
            "Assets/UI/Art/Design_System/Fonts/Pirata_One/PirataOne-Regular SDF.asset";

        private static readonly List<OriginalTitle> Changed = new();
        private static TMP_FontAsset original, candidate;
        private static double nextRefresh;

        private sealed class OriginalTitle
        {
            public readonly TMP_Text Label;
            public readonly Material Material;
            public readonly float Size;
            private string lastText;
            private float lastWidth;

            public OriginalTitle(TMP_Text label)
            {
                Label = label;
                Material = label.fontSharedMaterial;
                Size = label.fontSize;
            }

            public void Fit()
            {
                if (Label.enableAutoSizing || string.IsNullOrEmpty(Label.text)) return;
                float available = Label.rectTransform.rect.width - Label.margin.x - Label.margin.z;
                // Keep the existing gap from the thumbnail when the level title is wider than Pirata One.
                if (Label.GetComponentInParent<CampaignLevelPanel>(true)) available -= 24f;
                if (available <= 0f || lastText == Label.text && Mathf.Approximately(lastWidth, available)) return;
                lastText = Label.text;
                lastWidth = available;
                Label.fontSize = Size;
                float width = Label.GetPreferredValues(lastText, float.PositiveInfinity, float.PositiveInfinity).x;
                if (width > available) Label.fontSize = Mathf.Floor(Size * available / width);
            }
        }

        static TypographyPreview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) RestoreOriginal();
            };
            AssemblyReloadEvents.beforeAssemblyReload += RestoreOriginal;
        }

        [MenuItem(Menu + "Pirata One", false, 100)] private static void Pirata() => RestoreOriginal();
        [MenuItem(Menu + "Lilita One", false, 101)] private static void Lilita() => Select("lilitaone/LilitaOne-Regular");
        [MenuItem(Menu + "Fredoka Bold", false, 102)] private static void Fredoka() => Select("fredoka/Fredoka-Bold");
        [MenuItem(Menu + "Patua One", false, 103)] private static void Patua() => Select("patuaone/PatuaOne-Regular");
        [MenuItem(Menu + "Restore Original", false, 114)]
        private static void RestoreOriginal()
        {
            EditorApplication.update -= TrackTitles;
            foreach (var saved in Changed)
            {
                if (!saved.Label) continue;
                saved.Label.font = original;
                saved.Label.fontSharedMaterial = saved.Material;
                if (!saved.Label.enableAutoSizing) saved.Label.fontSize = saved.Size;
            }
            Changed.Clear();
            candidate = null;
        }

        [MenuItem(Menu + "Pirata One", true)]
        [MenuItem(Menu + "Lilita One", true)]
        [MenuItem(Menu + "Fredoka Bold", true)]
        [MenuItem(Menu + "Patua One", true)]
        private static bool InPlayMode() => EditorApplication.isPlaying;

        [MenuItem(Menu + "Restore Original", true)]
        private static bool HasPreview() => EditorApplication.isPlaying && candidate;

        private static void Select(string path)
        {
            RestoreOriginal();
            original = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OriginalPath);
            candidate = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + path + " SDF.asset");
            if (!original || !candidate)
            {
                Debug.LogError("Typography Preview could not load the heading font assets.");
                return;
            }
            ApplyToTitles();
            EditorApplication.update += TrackTitles;
        }

        private static void TrackTitles()
        {
            if (EditorApplication.timeSinceStartup < nextRefresh) return;
            nextRefresh = EditorApplication.timeSinceStartup + .1d;
            ApplyToTitles();
        }

        private static void ApplyToTitles()
        {
            Changed.RemoveAll(saved => !saved.Label);
            foreach (var title in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (title.font != original || EditorUtility.IsPersistent(title) || !title.gameObject.scene.isLoaded) continue;
                Changed.Add(new OriginalTitle(title));
                title.font = candidate;
                title.fontSharedMaterial = candidate.material;
            }
            foreach (var saved in Changed) saved.Fit();
        }
    }
}
