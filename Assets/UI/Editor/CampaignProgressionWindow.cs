using System;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using PirateGame.Gameplay;
using UnityEditor;
using UnityEngine;

[assembly: InternalsVisibleTo("PirateGame.UI.EditMode.Tests")]

namespace PirateGame.UI.Editor
{
    internal sealed class CampaignProgressionWindow : EditorWindow
    {
        private const string BackupFolder = "CampaignProgressionBackups";
        private CampaignMapGeometry geometry;
        private PreviewCatalog catalog;
        private Vector2 scroll;
        private string lastBackup;

        [MenuItem("Tools/Boom & Balloon/Campaign Progression")]
        private static void Open() => GetWindow<CampaignProgressionWindow>("Campaign Progression");

        private void OnEnable()
        {
            minSize = new Vector2(460, 300);
            geometry = AssetDatabase.LoadAssetAtPath<CampaignMapGeometry>("Assets/UI/Art/Campaign/CampaignMapGeometry.asset");
            catalog = AssetDatabase.LoadAssetAtPath<PreviewCatalog>("Assets/UI/PreviewCatalog.asset");
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            if (!geometry || !catalog || catalog.cards == null)
            {
                EditorGUILayout.HelpBox("Campaign map or card catalog is missing.", MessageType.Error);
                return;
            }

            string key = CampaignPreviewProgress.SaveKey;
            int record = PlayerPrefs.GetInt(key);
            var progress = new CampaignPreviewProgress(key);
            var levels = geometry.Levels;
            int last = progress.LastVictory;
            string levelName = LevelName(levels.FirstOrDefault(level => level.sequence == last), last);
            string rewards = CardNames(catalog, last, last - 1);
            EditorGUILayout.LabelField("Completed levels", levels.Count(level => progress.IsCompleted(level.sequence)).ToString());
            EditorGUILayout.LabelField("Unlocked Campaign cards", CardNames(catalog, last, 0), EditorStyles.wordWrappedLabel);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var level in levels)
            {
                bool completed = progress.IsCompleted(level.sequence);
                string access = level.sequence > progress.AccessibleLevel ? "Locked" :
                    level.Playable ? "Unlocked" : "Unavailable";
                int stars = Stars(progress.ChallengesFor(level.sequence));
                EditorGUILayout.LabelField(LevelName(level, level.sequence),
                    $"{(completed ? "Completed" : "Incomplete")} / {access} / {stars} of 3 stars");
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.LabelField("Last completed level", last == 0 ? "None" : levelName);
            EditorGUILayout.LabelField("Rewards to remove", rewards, EditorStyles.wordWrappedLabel);
            bool playMode = EditorApplication.isPlayingOrWillChangePlaymode;
            if (playMode)
                EditorGUILayout.HelpBox("Exit Play Mode to roll back progression.", MessageType.Info);
            using (new EditorGUI.DisabledScope(last == 0 || playMode))
                if (GUILayout.Button("Rollback Last Completed Level")) ConfirmRollback(key, record, last, levelName, rewards);

            if (!string.IsNullOrEmpty(lastBackup) && GUILayout.Button("Show Last Backup"))
                EditorUtility.RevealInFinder(lastBackup);
        }

        private void ConfirmRollback(string key, int record, int level, string levelName, string rewards)
        {
            if (!EditorUtility.DisplayDialog("Rollback Campaign Progress",
                $"Reset {levelName} and its stars? Its first-victory reward can be earned again.\n\nCard rewards to remove: {rewards}\n\nA backup will be saved before the change.",
                "Rollback", "Cancel")) return;

            try
            {
                lastBackup = Rollback(key, record, level, Path.Combine(Application.persistentDataPath, BackupFolder));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                EditorUtility.DisplayDialog("Campaign Rollback Failed", error.Message, "OK");
            }
        }

        internal static string Rollback(string key, int record, int level, string backupDirectory)
        {
            var progress = new CampaignPreviewProgress(key);
            string path = Path.Combine(backupDirectory, $"{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.json");
            progress.RollbackLastCompletedLevel(level, record, previous =>
            {
                Directory.CreateDirectory(backupDirectory);
                File.WriteAllText(path, JsonUtility.ToJson(new Backup { key = key, packedRecord = previous, level = level }, true));
            });
            return path;
        }

        internal static string CardNames(PreviewCatalog catalog, int maximum, int minimumExclusive)
        {
            string names = string.Join(", ", catalog.cards.Where(card => card != null &&
                card.requiredVictory > Mathf.Max(0, minimumExclusive) && card.requiredVictory <= maximum)
                .Select(card => card.title));
            return names.Length == 0 ? "None" : names;
        }

        private static int Stars(CampaignChallenge challenges) =>
            ((challenges & CampaignChallenge.Victory) != 0 ? 1 : 0) +
            ((challenges & CampaignChallenge.Speed) != 0 ? 1 : 0) +
            ((challenges & CampaignChallenge.Survival) != 0 ? 1 : 0);

        private static string LevelName(CampaignMapGeometry.Level level, int sequence) =>
            level == null ? $"Campaign_{sequence:D2}" : $"Campaign_{sequence:D2} — {level.name}";

        [Serializable]
        private sealed class Backup
        {
            public string key;
            public int packedRecord;
            public int level;
        }
    }
}
