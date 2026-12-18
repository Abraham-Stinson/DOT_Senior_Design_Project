using System.Collections.Generic;
using UnityEngine;

namespace PirateGame.Audio
{
    [DefaultExecutionOrder(-500)]
    public sealed class GameAudio : MonoBehaviour
    {
        private const float BaseMusicGain = 0.58f;
        private const float WorldHalfWidth = 10.5f;
        private const float MaxStereoPan = 0.55f;
        private const int OneShotPoolSize = 14;
        private const int ProjectilePoolSize = 6;

        private static GameAudio instance;
        private static float musicVolume = 1f;
        private static float sfxVolume = 1f;
        private static int suppressUiSelectFrame = -1;
        private static bool shuttingDown;

        public static float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                if (instance) instance.ApplyMusicVolumes();
            }
        }

        public static float SfxVolume
        {
            get => sfxVolume;
            set => sfxVolume = Mathf.Clamp01(value);
        }

        public static GameAudioCatalog Catalog => GameAudioCatalog.Shared;

        private AudioSource musicActive;
        private AudioSource musicOutgoing;
        private AudioClip queuedLoopMusic;
        private float musicCrossfadeDuration;
        private float musicCrossfadeProgress = 1f;
        private float musicDuckCurrent = 1f;
        private float musicDuckTarget = 1f;

        private int battleMinimumTier = 1;
        private float nextBattleStemSwitchAt;

        private struct ManagedLoop
        {
            public AudioSource Source;
            public float CurrentGain;
            public float TargetGain;
            public float TargetPitch;
        }

        private ManagedLoop ambienceLoop;
        private ManagedLoop airshipLoop;
        private ManagedLoop shieldLoop;
        private ManagedLoop constructionLoop;
        private float lastBattleHeartbeat = -10f;

        private struct ProjectileLoop
        {
            public Transform Target;
            public AudioSource Source;
        }

        private readonly AudioSource[] oneShotSources = new AudioSource[OneShotPoolSize];
        private int oneShotCursor;
        private readonly ProjectileLoop[] projectileLoops = new ProjectileLoop[ProjectilePoolSize];
        private readonly Dictionary<AudioClip, float> lastClipPlayTime = new();
        private int gruntCycle;
        private int writeCycle;
        private int fireworkCycle;

        public static void SuppressUiSelectThisFrame()
        {
            suppressUiSelectFrame = Time.frameCount;
        }

        private static bool CanPlay => Application.isPlaying && !shuttingDown && Catalog != null;

        private static GameAudio Ensure()
        {
            if (!CanPlay) return null;
            if (instance) return instance;

            var host = new GameObject("GameAudio");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<GameAudio>();
            instance.InitializeSources();
            return instance;
        }

        private void InitializeSources()
        {
            var cat = Catalog;
            musicActive = CreateSource("Music_A", loop: true);
            musicOutgoing = CreateSource("Music_B", loop: true);

            ambienceLoop = CreateManagedLoop("Loop_Ambience", cat ? cat.battleAmbienceLoop : null);
            airshipLoop = CreateManagedLoop("Loop_AirshipHum", cat ? cat.airshipHumLoop : null);
            shieldLoop = CreateManagedLoop("Loop_ShieldHum", cat ? cat.shieldHumLoop : null);
            constructionLoop = CreateManagedLoop("Loop_Construction", cat ? cat.constructionLoop : null);

            for (int i = 0; i < oneShotSources.Length; i++)
                oneShotSources[i] = CreateSource($"SFX_{i}", loop: false);

            for (int i = 0; i < projectileLoops.Length; i++)
            {
                var src = CreateSource($"Whistle_{i}", loop: true);
                if (cat && cat.cannonWhistleLoop) src.clip = cat.cannonWhistleLoop;
                projectileLoops[i] = new ProjectileLoop { Source = src };
            }
        }

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private ManagedLoop CreateManagedLoop(string sourceName, AudioClip clip)
        {
            var src = CreateSource(sourceName, loop: true);
            src.clip = clip;
            return new ManagedLoop { Source = src, TargetPitch = 1f };
        }

        private void OnApplicationQuit() => shuttingDown = true;

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) dt = 0.016f;

            if (queuedLoopMusic && musicActive && !musicActive.isPlaying)
            {
                var followUp = queuedLoopMusic;
                queuedLoopMusic = null;
                TransitionMusic(followUp, loop: true, syncSamples: false, crossfadeSeconds: 0.35f);
            }

            musicDuckCurrent = Mathf.MoveTowards(musicDuckCurrent, musicDuckTarget, dt * 2.5f);
            if (musicCrossfadeProgress < 1f)
            {
                musicCrossfadeProgress = musicCrossfadeDuration <= 0.001f
                    ? 1f
                    : Mathf.MoveTowards(musicCrossfadeProgress, 1f, dt / musicCrossfadeDuration);
                if (musicCrossfadeProgress >= 1f && musicOutgoing && musicOutgoing.isPlaying)
                    musicOutgoing.Stop();
            }
            ApplyMusicVolumes();

            if (Time.unscaledTime - lastBattleHeartbeat > 0.25f)
            {
                ambienceLoop.TargetGain = 0f;
                airshipLoop.TargetGain = 0f;
                shieldLoop.TargetGain = 0f;
                constructionLoop.TargetGain = 0f;
            }

            StepManagedLoop(ref ambienceLoop, dt, fadeSpeed: 2.2f);
            StepManagedLoop(ref airshipLoop, dt, fadeSpeed: 5.5f);
            StepManagedLoop(ref shieldLoop, dt, fadeSpeed: 4.5f);
            StepManagedLoop(ref constructionLoop, dt, fadeSpeed: 5.0f);

            StepProjectileLoops();
        }

        private void ApplyMusicVolumes()
        {
            float ceiling = BaseMusicGain * musicVolume * musicDuckCurrent;
            if (musicActive)
                musicActive.volume = ceiling * Mathf.SmoothStep(0f, 1f, musicCrossfadeProgress);
            if (musicOutgoing)
                musicOutgoing.volume = musicCrossfadeProgress < 1f
                    ? ceiling * (1f - Mathf.SmoothStep(0f, 1f, musicCrossfadeProgress))
                    : 0f;
        }

        private static void StepManagedLoop(ref ManagedLoop loop, float dt, float fadeSpeed)
        {
            if (!loop.Source || !loop.Source.clip) return;

            loop.CurrentGain = Mathf.MoveTowards(loop.CurrentGain, loop.TargetGain, dt * fadeSpeed);
            if (loop.CurrentGain > 0.002f)
            {
                if (!loop.Source.isPlaying)
                {
                    loop.Source.timeSamples = Random.Range(0, Mathf.Max(1, loop.Source.clip.samples / 2));
                    loop.Source.Play();
                }
                loop.Source.volume = loop.CurrentGain * sfxVolume;
                loop.Source.pitch = Mathf.MoveTowards(loop.Source.pitch, loop.TargetPitch, dt * 3.5f);
            }
            else if (loop.Source.isPlaying)
            {
                loop.Source.volume = 0f;
                loop.Source.Stop();
            }
        }

        private void StepProjectileLoops()
        {
            bool paused = Time.timeScale <= 0.001f;
            for (int i = 0; i < projectileLoops.Length; i++)
            {
                var entry = projectileLoops[i];
                if (!entry.Source) continue;
                if (!entry.Target || !entry.Target.gameObject.activeInHierarchy)
                {
                    if (entry.Source.isPlaying) entry.Source.Stop();
                    projectileLoops[i].Target = null;
                    continue;
                }

                if (paused)
                {
                    entry.Source.volume = 0f;
                    continue;
                }

                entry.Source.panStereo = PanForWorldX(entry.Target.position.x);
                entry.Source.volume = 0.24f * sfxVolume;
            }
        }

        private void TransitionMusic(AudioClip clip, bool loop, bool syncSamples, float crossfadeSeconds)
        {
            if (!clip || !musicActive || !musicOutgoing) return;

            queuedLoopMusic = null;
            if (musicActive.clip == clip && musicActive.isPlaying && musicActive.loop == loop)
                return;

            int syncedSample = 0;
            if (syncSamples && musicActive.isPlaying && musicActive.clip && clip.samples > 0)
                syncedSample = musicActive.timeSamples % clip.samples;

            if (musicOutgoing.isPlaying)
                musicOutgoing.Stop();

            (musicActive, musicOutgoing) = (musicOutgoing, musicActive);
            musicActive.clip = clip;
            musicActive.loop = loop;
            musicActive.pitch = 1f;
            musicActive.panStereo = 0f;
            musicActive.timeSamples = Mathf.Clamp(syncedSample, 0, Mathf.Max(0, clip.samples - 1));
            musicActive.Play();

            bool hadOutgoing = musicOutgoing.isPlaying && crossfadeSeconds > 0.001f;
            musicCrossfadeDuration = hadOutgoing ? crossfadeSeconds : 0f;
            musicCrossfadeProgress = hadOutgoing ? 0f : 1f;
            if (!hadOutgoing && musicOutgoing.isPlaying)
                musicOutgoing.Stop();

            ApplyMusicVolumes();
        }

        private void PlayClipInternal(AudioClip clip, float gain, float pan, float pitchMin, float pitchMax, float minInterval)
        {
            if (!clip) return;
            float now = Time.unscaledTime;
            if (minInterval > 0f && lastClipPlayTime.TryGetValue(clip, out float previous) && now - previous < minInterval)
                return;
            lastClipPlayTime[clip] = now;

            AudioSource chosen = null;
            for (int i = 0; i < oneShotSources.Length; i++)
            {
                int idx = (oneShotCursor + i) % oneShotSources.Length;
                if (!oneShotSources[idx].isPlaying)
                {
                    chosen = oneShotSources[idx];
                    oneShotCursor = (idx + 1) % oneShotSources.Length;
                    break;
                }
            }

            if (!chosen)
            {
                chosen = oneShotSources[oneShotCursor];
                oneShotCursor = (oneShotCursor + 1) % oneShotSources.Length;
                chosen.Stop();
            }

            chosen.clip = clip;
            chosen.loop = false;
            chosen.panStereo = Mathf.Clamp(pan, -MaxStereoPan, MaxStereoPan);
            chosen.pitch = Mathf.Approximately(pitchMin, pitchMax) ? pitchMin : Random.Range(pitchMin, pitchMax);
            chosen.volume = Mathf.Clamp01(gain) * sfxVolume;
            chosen.Play();
        }

        private static float PanForWorldX(float worldX) =>
            Mathf.Clamp(worldX / WorldHalfWidth, -MaxStereoPan, MaxStereoPan);

        // --- Music API ---

        public static void PlayTitleMusic()
        {
            var audio = Ensure();
            if (!audio) return;
            audio.musicDuckTarget = 1f;
            audio.StopAllGameplayLoopsImmediate();
            audio.TransitionMusic(Catalog.titleMusic, loop: true, syncSamples: false, crossfadeSeconds: 0.5f);
        }

        public static void PlayCampaignMapMusic()
        {
            var audio = Ensure();
            if (!audio) return;
            audio.musicDuckTarget = 1f;
            audio.StopAllGameplayLoopsImmediate();
            audio.TransitionMusic(Catalog.campaignMapMusic, loop: true, syncSamples: false, crossfadeSeconds: 0.55f);
        }

        public static void PlaySkirmishMapMusic()
        {
            var audio = Ensure();
            if (!audio) return;
            audio.musicDuckTarget = 1f;
            audio.StopAllGameplayLoopsImmediate();
            audio.TransitionMusic(Catalog.skirmishMapMusic, loop: true, syncSamples: false, crossfadeSeconds: 0.55f);
        }

        public static void PlayArmySelectMusic(int equippedCards)
        {
            var audio = Ensure();
            var stems = Catalog ? Catalog.armySelectStems : null;
            if (!audio || stems == null || stems.Length == 0) return;

            audio.musicDuckTarget = 1f;
            audio.StopAllGameplayLoopsImmediate();
            int index = Mathf.Clamp(equippedCards, 0, stems.Length - 1);
            var target = stems[index];
            if (!target) return;

            bool alreadyInArmySet = false;
            if (audio.musicActive && audio.musicActive.isPlaying && audio.musicActive.clip)
            {
                for (int i = 0; i < stems.Length; i++)
                    if (stems[i] == audio.musicActive.clip) { alreadyInArmySet = true; break; }
            }

            audio.TransitionMusic(target, loop: true, syncSamples: alreadyInArmySet,
                crossfadeSeconds: alreadyInArmySet ? 0.35f : 0.5f);
        }

        public static void BeginBattleMusic(bool coastal, bool ducked = false)
        {
            var audio = Ensure();
            if (!audio) return;
            audio.battleMinimumTier = 1;
            audio.nextBattleStemSwitchAt = 0f;
            audio.musicDuckTarget = ducked ? 0.55f : 1f;
            var set = coastal ? Catalog.coastalBattleMusic : Catalog.competitiveBattleMusic;
            var initial = set.level1Both ? set.level1Both : Catalog.coastalBattleMusic.level1Both;
            audio.TransitionMusic(initial, loop: true, syncSamples: false, crossfadeSeconds: 0.6f);
        }

        public static void UpdateBattleState(
            bool coastal,
            float blueHpNormalized,
            float redHpNormalized,
            bool pausedOrIntro,
            bool anyFlyingZeppelin,
            float maxFlightActivity,
            bool anyActiveShield,
            bool anyConstructing)
        {
            var audio = Ensure();
            if (!audio) return;

            audio.lastBattleHeartbeat = Time.unscaledTime;
            audio.musicDuckTarget = pausedOrIntro ? 0.52f : 1f;

            var set = coastal ? Catalog.coastalBattleMusic : Catalog.competitiveBattleMusic;
            int candidateTier = audio.battleMinimumTier;
            var desiredTrack = set.Resolve(blueHpNormalized, redHpNormalized, ref candidateTier);
            if (desiredTrack)
            {
                bool activeInSameSet = audio.musicActive && audio.musicActive.isPlaying && IsClipInSet(audio.musicActive.clip, set);
                if (!activeInSameSet)
                {
                    audio.battleMinimumTier = candidateTier;
                    audio.TransitionMusic(desiredTrack, loop: true, syncSamples: false, crossfadeSeconds: 0.6f);
                }
                else if (audio.musicActive.clip != desiredTrack && Time.unscaledTime >= audio.nextBattleStemSwitchAt)
                {
                    audio.battleMinimumTier = candidateTier;
                    audio.nextBattleStemSwitchAt = Time.unscaledTime + 1.25f;
                    audio.TransitionMusic(desiredTrack, loop: true, syncSamples: true, crossfadeSeconds: 0.8f);
                }
            }

            audio.ambienceLoop.TargetGain = pausedOrIntro ? 0.10f : 0.24f;
            audio.airshipLoop.TargetGain = !pausedOrIntro && anyFlyingZeppelin
                ? Mathf.Lerp(0.18f, 0.34f, Mathf.Clamp01(maxFlightActivity))
                : 0f;
            audio.airshipLoop.TargetPitch = Mathf.Lerp(0.93f, 1.07f, Mathf.Clamp01(maxFlightActivity));
            audio.shieldLoop.TargetGain = !pausedOrIntro && anyActiveShield ? 0.28f : 0f;
            audio.constructionLoop.TargetGain = !pausedOrIntro && anyConstructing ? 0.34f : 0f;
        }

        private static bool IsClipInSet(AudioClip clip, DynamicBattleMusicSet set) =>
            clip && (clip == set.level1Both ||
                     clip == set.level2Both || clip == set.level2Blue || clip == set.level2Red ||
                     clip == set.level3Both || clip == set.level3Blue || clip == set.level3Red);

        public static void PlayMatchOutcome(bool won)
        {
            var audio = Ensure();
            if (!audio) return;

            audio.musicDuckTarget = 1f;
            audio.StopAllGameplayLoopsImmediate();

            if (won)
            {
                if (Catalog.victorySting)
                {
                    audio.TransitionMusic(Catalog.victorySting, loop: false, syncSamples: false, crossfadeSeconds: 0.2f);
                    audio.queuedLoopMusic = Catalog.victoryLoopMusic;
                }
                else if (Catalog.victoryLoopMusic)
                {
                    audio.TransitionMusic(Catalog.victoryLoopMusic, loop: true, syncSamples: false, crossfadeSeconds: 0.25f);
                }
            }
            else if (Catalog.defeatMusic)
            {
                audio.TransitionMusic(Catalog.defeatMusic, loop: false, syncSamples: false, crossfadeSeconds: 0.25f);
            }
        }

        public static void StopBattleLoops()
        {
            if (instance) instance.StopAllGameplayLoopsImmediate();
        }

        private void StopAllGameplayLoopsImmediate()
        {
            lastBattleHeartbeat = -10f;
            StopLoopImmediate(ref ambienceLoop);
            StopLoopImmediate(ref airshipLoop);
            StopLoopImmediate(ref shieldLoop);
            StopLoopImmediate(ref constructionLoop);

            for (int i = 0; i < projectileLoops.Length; i++)
            {
                projectileLoops[i].Target = null;
                if (projectileLoops[i].Source && projectileLoops[i].Source.isPlaying)
                    projectileLoops[i].Source.Stop();
            }
        }

        private static void StopLoopImmediate(ref ManagedLoop loop)
        {
            loop.TargetGain = 0f;
            loop.CurrentGain = 0f;
            if (loop.Source && loop.Source.isPlaying)
            {
                loop.Source.volume = 0f;
                loop.Source.Stop();
            }
        }

        // --- Projectile Whistle Tracking ---

        public static void TrackProjectile(Transform projectile)
        {
            var audio = Ensure();
            if (!audio || !projectile || !Catalog.cannonWhistleLoop) return;

            for (int i = 0; i < audio.projectileLoops.Length; i++)
            {
                if (audio.projectileLoops[i].Target == projectile)
                    return;
            }

            for (int i = 0; i < audio.projectileLoops.Length; i++)
            {
                if (audio.projectileLoops[i].Target != null &&
                    audio.projectileLoops[i].Target.gameObject.activeInHierarchy)
                    continue;

                var src = audio.projectileLoops[i].Source;
                audio.projectileLoops[i].Target = projectile;
                src.clip = Catalog.cannonWhistleLoop;
                src.panStereo = PanForWorldX(projectile.position.x);
                src.pitch = Random.Range(0.95f, 1.06f);
                src.volume = 0.24f * sfxVolume;
                src.timeSamples = 0;
                src.Play();
                return;
            }
        }

        public static void StopProjectile(Transform projectile)
        {
            if (!instance || !projectile) return;
            for (int i = 0; i < instance.projectileLoops.Length; i++)
            {
                if (instance.projectileLoops[i].Target != projectile) continue;
                instance.projectileLoops[i].Target = null;
                if (instance.projectileLoops[i].Source && instance.projectileLoops[i].Source.isPlaying)
                    instance.projectileLoops[i].Source.Stop();
            }
        }

        // --- UI & Presentation SFX ---

        public static void PlayUiSelect()
        {
            if (Time.frameCount <= 2 || Time.frameCount == suppressUiSelectFrame) return;
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.uiSelect, 0.48f, 0f, 0.98f, 1.03f, 0.035f);
        }

        public static void PlayUiClick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.uiClick, 0.65f, 0f, 0.98f, 1.03f, 0.03f);
        }

        public static void PlayUiBuzzer()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.uiBuzzer, 0.58f, 0f, 0.98f, 1.02f, 0.08f);
        }

        public static void PlayUiSlide()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.uiSlide, 0.52f, 0f, 0.97f, 1.04f, 0.06f);
        }

        public static void PlayUiWhoosh()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.uiWhoosh, 0.60f, 0f, 0.96f, 1.04f, 0.06f);
        }

        public static void PlayCardPick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.cardPick, 0.62f, 0f, 0.98f, 1.04f, 0.035f);
        }

        public static void PlayCardUnpick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.cardUnpick, 0.58f, 0f, 0.97f, 1.03f, 0.035f);
        }

        public static void PlayArmyReady()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.armyReady, 0.68f, 0f, 1f, 1f, 0.08f);
        }

        public static void PlayVersusDrumroll()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.versusDrumroll, 0.55f, 0f, 1f, 1f, 0.25f);
        }

        public static void PlayBattleFoghorn()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.battleFoghorn, 0.56f, 0f, 0.98f, 1.02f, 0.35f);
        }

        public static void PlayDialogueBubble(bool withVoiceGrunt = true)
        {
            var audio = Ensure();
            if (!audio) return;
            audio.PlayClipInternal(Catalog.dialogueBubble, 0.55f, 0f, 0.97f, 1.04f, 0.05f);
            if (withVoiceGrunt && Catalog.dialogueGrunts != null && Catalog.dialogueGrunts.Length > 0)
            {
                var grunt = Catalog.dialogueGrunts[audio.gruntCycle++ % Catalog.dialogueGrunts.Length];
                audio.PlayClipInternal(grunt, 0.45f, 0f, 0.95f, 1.06f, 0.08f);
            }
        }

        public static void PlayDialogueTick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.dialogueTick, 0.22f, 0f, 0.95f, 1.08f, 0.055f);
        }

        public static void PlayParchmentWrite()
        {
            var audio = Ensure();
            if (!audio || Catalog.parchmentWrites == null || Catalog.parchmentWrites.Length == 0) return;
            var clip = Catalog.parchmentWrites[audio.writeCycle++ % Catalog.parchmentWrites.Length];
            audio.PlayClipInternal(clip, 0.52f, 0f, 0.97f, 1.04f, 0.08f);
        }

        public static void PlayParchmentCheckmark()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.parchmentCheckmark, 0.62f, 0f, 0.98f, 1.04f, 0.06f);
        }

        public static void PlayStarTwinkle(float pitch = 1f)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.starTwinkle, 0.68f, 0f, pitch, pitch, 0.04f);
        }

        public static void PlayVictoryFirework()
        {
            var audio = Ensure();
            if (!audio || Catalog.victoryFireworks == null || Catalog.victoryFireworks.Length == 0) return;
            var clip = Catalog.victoryFireworks[audio.fireworkCycle++ % Catalog.victoryFireworks.Length];
            float pan = Random.Range(-0.4f, 0.4f);
            audio.PlayClipInternal(clip, 0.52f, pan, 0.95f, 1.06f, 0.08f);
        }

        public static void PlaySellTick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.warningTick, 0.36f, 0f, 0.98f, 1.06f, 0.22f);
        }

        public static void PlayChallengeTimerTick()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.timerTick, 0.30f, 0f, 0.99f, 1.02f, 0.45f);
        }

        // --- Gameplay & World SFX ---

        public static void PlayTargetHighlight(bool isShip, Vector3 worldPos)
        {
            var audio = Ensure();
            if (!audio) return;
            var clip = isShip ? Catalog.shipHighlight : Catalog.buildingHighlight;
            audio.PlayClipInternal(clip, isShip ? 0.46f : 0.42f, PanForWorldX(worldPos.x), 0.98f, 1.03f, 0.12f);
        }

        public static void PlayDock(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.dockLock, 0.62f, PanForWorldX(worldPos.x), 0.97f, 1.03f, 0.05f);
        }

        public static void PlayUndock(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.dockUnlock, 0.56f, PanForWorldX(worldPos.x), 0.97f, 1.03f, 0.05f);
        }

        public static void PlayHqDamaged(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.hqDamageSting, 0.72f, PanForWorldX(worldPos.x), 0.98f, 1.02f, 0.15f);
        }

        public static void PlayBuildingPurchased(Vector3 worldPos)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.goldChaChing, 0.62f, pan, 0.98f, 1.03f, 0.04f);
            audio.PlayClipInternal(Catalog.cargoPickup, 0.58f, pan, 0.96f, 1.04f, 0.04f);
        }

        public static void PlayCargoCancelled(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.cargoCancel, 0.60f, PanForWorldX(worldPos.x), 0.97f, 1.03f, 0.04f);
        }

        public static void PlayBalloonPlaced(Vector3 worldPos)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.balloonDrop, 0.65f, pan, 0.96f, 1.04f, 0.04f);
            audio.PlayClipInternal(Catalog.balloonInflate, 0.42f, pan, 0.97f, 1.03f, 0.08f);
        }

        public static void PlayMinePlaced(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.minePlace, 0.66f, PanForWorldX(worldPos.x), 0.97f, 1.03f, 0.05f);
        }

        public static void PlayGroundStructurePlaced(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.structureSettle, 0.58f, PanForWorldX(worldPos.x), 0.96f, 1.04f, 0.05f);
        }

        public static void PlayStructureReady(Vector3 worldPos, bool grantsTerritory)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.structureReady, 0.62f, pan, 0.98f, 1.04f, 0.05f);
            if (grantsTerritory)
                audio.PlayClipInternal(Catalog.territoryGain, 0.48f, pan, 0.98f, 1.04f, 0.08f);
        }

        public static void PlayStructureUpgraded(Vector3 worldPos, int newLevel)
        {
            var audio = Ensure();
            if (!audio) return;
            float pitch = newLevel >= 3 ? 1.06f : 1.0f;
            audio.PlayClipInternal(Catalog.structureUpgrade, 0.70f, PanForWorldX(worldPos.x), pitch, pitch + 0.03f, 0.06f);
        }

        public static void PlayStructureSold(Vector3 worldPos)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.goldChaChing, 0.66f, pan, 0.96f, 1.02f, 0.04f);
            audio.PlayClipInternal(Catalog.cargoCancel, 0.50f, pan, 0.92f, 0.98f, 0.04f);
        }

        public static void PlayStructureFalling(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.structureFall, 0.58f, PanForWorldX(worldPos.x), 0.95f, 1.05f, 0.08f);
        }

        public static void PlayStructureSettled(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.structureSettle, 0.50f, PanForWorldX(worldPos.x), 0.95f, 1.05f, 0.08f);
        }

        public static void PlayStructureDestroyed(Vector3 worldPos, bool waterDeath)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            if (waterDeath)
            {
                audio.PlayClipInternal(Catalog.waterSplash, 0.68f, pan, 0.95f, 1.05f, 0.06f);
            }
            else
            {
                audio.PlayClipInternal(Catalog.structureExplode, 0.68f, pan, 0.94f, 1.05f, 0.05f);
                audio.PlayClipInternal(Catalog.structureFall, 0.45f, pan, 0.94f, 1.04f, 0.06f);
            }
        }

        public static void PlayWaterSplash(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.waterSplash, 0.64f, PanForWorldX(worldPos.x), 0.95f, 1.05f, 0.06f);
        }

        public static void PlayMinePayout(Vector3 worldPos)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.mineClink, 0.52f, pan, 0.96f, 1.05f, 0.06f);
            audio.PlayClipInternal(Catalog.mineDrill, 0.30f, pan, 0.96f, 1.04f, 0.12f);
        }

        public static void PlayCoinCollected()
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.goldChaChing, 0.40f, 0f, 1.02f, 1.08f, 0.08f);
        }

        public static void PlayDepositEnteredTerritory(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.mineInTerritory, 0.52f, PanForWorldX(worldPos.x), 0.98f, 1.02f, 0.35f);
        }

        public static void PlayAimAdjust(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.cannonAim, 0.36f, PanForWorldX(worldPos.x), 0.95f, 1.06f, 0.11f);
        }

        public static void PlayTowerCooldownReady(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.cannonReady, 0.52f, PanForWorldX(worldPos.x), 0.98f, 1.03f, 0.08f);
        }

        public static void PlayCannonFired(Vector3 worldPos, int level)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            float pitch = level >= 3 ? 0.90f : level == 2 ? 0.96f : 1.02f;
            float gain = level >= 3 ? 0.80f : level == 2 ? 0.74f : 0.68f;
            audio.PlayClipInternal(Catalog.cannonFire, gain, pan, pitch - 0.02f, pitch + 0.02f, 0.03f);
            if (level >= 2 && Catalog.cannonFireAlt)
                audio.PlayClipInternal(Catalog.cannonFireAlt, 0.45f, pan, pitch, pitch + 0.03f, 0.03f);
        }

        public static void PlayCannonDirectHit(Vector3 worldPos, int level)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            audio.PlayClipInternal(Catalog.cannonDirectHit, 0.72f, pan, 0.95f, 1.04f, 0.03f);
            if (level >= 2)
                audio.PlayClipInternal(Catalog.terrainImpactHeavy, 0.44f, pan, 0.95f, 1.03f, 0.04f);
        }

        public static void PlayCannonTerrainImpact(Vector3 worldPos, int level)
        {
            var audio = Ensure();
            if (!audio) return;
            float pan = PanForWorldX(worldPos.x);
            var primary = level >= 2 && Catalog.terrainImpactHeavy ? Catalog.terrainImpactHeavy : Catalog.terrainImpact;
            audio.PlayClipInternal(primary, level >= 3 ? 0.76f : 0.66f, pan, 0.94f, 1.04f, 0.03f);
            if (level >= 2 && Catalog.terrainRumble)
                audio.PlayClipInternal(Catalog.terrainRumble, level >= 3 ? 0.54f : 0.38f, pan, 0.92f, 1.0f, 0.05f);
        }

        public static void PlayShieldDeployed(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.shieldDeploy, 0.70f, PanForWorldX(worldPos.x), 0.98f, 1.03f, 0.05f);
        }

        public static void PlayShieldAbsorbed(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.shieldAbsorb, 0.66f, PanForWorldX(worldPos.x), 0.96f, 1.05f, 0.03f);
        }

        public static void PlayShieldLayerBroken(Vector3 worldPos)
        {
            var audio = Ensure();
            if (audio) audio.PlayClipInternal(Catalog.shieldBreak, 0.64f, PanForWorldX(worldPos.x), 0.95f, 1.06f, 0.03f);
        }
    }
}
