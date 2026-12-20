using System;
using UnityEngine;
using UnityEngine.Audio;

namespace PirateGame.UI
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class SettingsAudioRoute : MonoBehaviour
    {
        public enum Channel { Music, SFX }
        [SerializeField] private Channel channel;
        private AudioSource source;
        private bool initialMute;
        private AudioMixerGroup initialGroup;
        internal static int MusicVolume { get; private set; } = 100;
        internal static int SfxVolume { get; private set; } = 100;
        internal static AudioMixer Mixer => Resources.Load<AudioMixer>("SettingsAudioMixer");
        private static event Action LevelsChanged;

        private void OnEnable()
        {
            source = GetComponent<AudioSource>();
            initialMute = source.mute;
            initialGroup = source.outputAudioMixerGroup;
            if (Mixer && Mixer.FindMatchingGroups("Master/" + channel) is { Length: > 0 } groups)
                source.outputAudioMixerGroup = groups[0];
            LevelsChanged += UpdateMute;
            UpdateMute();
        }

        private void OnDisable()
        {
            LevelsChanged -= UpdateMute;
            if (!source) return;
            source.mute = initialMute;
            source.outputAudioMixerGroup = initialGroup;
        }

        private void UpdateMute() => source.mute = initialMute || (channel == Channel.Music ? MusicVolume : SfxVolume) == 0;

        internal static void SetVolumes(int music, int sfx)
        {
            MusicVolume = Mathf.Clamp(music,0,100);
            SfxVolume = Mathf.Clamp(sfx,0,100);
            if (Mixer)
            {
                Mixer.SetFloat("MusicVolume",ToDecibels(MusicVolume));
                Mixer.SetFloat("SfxVolume",ToDecibels(SfxVolume));
            }
            LevelsChanged?.Invoke();
        }

        internal static float ToDecibels(int volume) => volume <= 0 ? -80f : 20f * Mathf.Log10(Mathf.Min(volume,100) / 100f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            MusicVolume = SfxVolume = 100;
            LevelsChanged = null;
        }
    }
}
