using System;
using System.Collections.Generic;
using PirateGame.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PirateGame.UI
{
    [RequireComponent(typeof(ScreenView))]
    public sealed class SkirmishMapSelection : MonoBehaviour
    {
        [Serializable]
        public sealed class MapEntry
        {
            public string scene;
            public string displayName;
            public Sprite thumbnail;
            public bool selectable = true;
            public bool localPvP = true;
            public bool battleVsAI = true;
        }

        [SerializeField] private MapEntry[] maps = Array.Empty<MapEntry>();
        [SerializeField] private GameObject onlineContent, randomPreview, previousArrow, nextArrow;
        [SerializeField] private Image thumbnail;
        [SerializeField] private TMP_Text mapName, counter;
        [SerializeField] private Selectable continueButton;
        private readonly List<MapEntry> available = new();
        private int selection;
        private int OptionCount => available.Count == 0 ? 0 : available.Count + 1;
        private bool IsRandom => OptionCount > 0 && selection == available.Count;

        internal void Show(bool offline)
        {
            onlineContent.SetActive(!offline);
            gameObject.SetActive(offline);
            if (offline) Present();
        }

        internal void Begin(PreviewMode mode)
        {
            selection = 0;
            available.Clear();
            var scenes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in maps)
            {
                if (entry == null || !entry.selectable || !(mode == PreviewMode.Local ? entry.localPvP : entry.battleVsAI) ||
                    !BattleLaunchContext.IsCompetitiveScene(entry.scene) ||
                    !Application.CanStreamedLevelBeLoaded(entry.scene) || !scenes.Add(entry.scene)) continue;
                available.Add(entry);
            }
        }

        internal void ReadDirection(Keyboard keys)
        {
            if (keys == null || OptionCount < 2) return;
            bool previous = keys.aKey.wasPressedThisFrame || keys.leftArrowKey.wasPressedThisFrame;
            bool next = keys.dKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame;
            if (previous == next) return;
            selection = (selection + (next ? 1 : -1) + OptionCount) % OptionCount;
            Present();
        }

        internal string Resolve()
        {
            if (available.Count == 0) return null;
            return available[IsRandom ? UnityEngine.Random.Range(0, available.Count) : selection].scene;
        }

        public MapEntry FindMap(string scene) => Array.Find(maps,entry => entry != null &&
            string.Equals(entry.scene,scene,StringComparison.Ordinal));

        private void Present()
        {
            var entry = OptionCount > 0 && !IsRandom ? available[selection] : null;
            thumbnail.sprite = entry?.thumbnail;
            thumbnail.enabled = thumbnail.sprite;
            randomPreview.SetActive(IsRandom);
            mapName.text = IsRandom ? "RANDOM MAP" : entry == null ? "NO MAPS AVAILABLE" :
                (string.IsNullOrWhiteSpace(entry.displayName) ? entry.scene.Replace('_', ' ') : entry.displayName).ToUpperInvariant();
            counter.text = OptionCount == 0 ? "0 / 0" : $"{selection + 1} / {OptionCount}";
            previousArrow.SetActive(OptionCount > 1);
            nextArrow.SetActive(OptionCount > 1);
            continueButton.interactable = OptionCount > 0;
        }
    }
}
