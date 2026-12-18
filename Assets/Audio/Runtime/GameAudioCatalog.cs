using System;
using UnityEngine;

namespace PirateGame.Audio
{
    [Serializable]
    public struct DynamicBattleMusicSet
    {
        public AudioClip level1Both;
        public AudioClip level2Both;
        public AudioClip level2Blue;
        public AudioClip level2Red;
        public AudioClip level3Both;
        public AudioClip level3Blue;
        public AudioClip level3Red;

        public bool IsComplete =>
            level1Both && level2Both && level2Blue && level2Red &&
            level3Both && level3Blue && level3Red;

        public AudioClip Resolve(float blueHealthNormalized, float redHealthNormalized, ref int minimumTier)
        {
            float blue = Mathf.Clamp01(blueHealthNormalized);
            float red = Mathf.Clamp01(redHealthNormalized);
            float lowest = Mathf.Min(blue, red);

            int rawTier = lowest <= 0.35f ? 3 : lowest <= 0.70f ? 2 : 1;
            minimumTier = Mathf.Clamp(Mathf.Max(minimumTier, rawTier), 1, 3);

            if (minimumTier == 1)
                return level1Both;

            float lead = blue - red;
            if (minimumTier == 2)
            {
                if (lead >= 0.15f && level2Blue) return level2Blue;
                if (lead <= -0.15f && level2Red) return level2Red;
                return level2Both ? level2Both : level1Both;
            }

            if (lead >= 0.15f && level3Blue) return level3Blue;
            if (lead <= -0.15f && level3Red) return level3Red;
            return level3Both ? level3Both : level2Both ? level2Both : level1Both;
        }
    }

    [CreateAssetMenu(menuName = "Pirate Game/Game Audio Catalog")]
    public sealed class GameAudioCatalog : ScriptableObject
    {
        private static GameAudioCatalog cached;
        public static GameAudioCatalog Shared => cached ? cached :
            cached = Resources.Load<GameAudioCatalog>("GameAudioCatalog");

        [Header("Menu, Map & Preparation Music")]
        public AudioClip titleMusic;
        public AudioClip campaignMapMusic;
        public AudioClip skirmishMapMusic;
        public AudioClip[] armySelectStems;

        [Header("Dynamic Battle Music")]
        public DynamicBattleMusicSet coastalBattleMusic;
        public DynamicBattleMusicSet competitiveBattleMusic;

        [Header("Match Result Music")]
        public AudioClip victorySting;
        public AudioClip victoryLoopMusic;
        public AudioClip defeatMusic;

        [Header("UI & Navigation SFX")]
        public AudioClip uiSelect;
        public AudioClip uiClick;
        public AudioClip uiBuzzer;
        public AudioClip uiSlide;
        public AudioClip uiWhoosh;
        public AudioClip cardPick;
        public AudioClip cardUnpick;
        public AudioClip armyReady;

        [Header("Intro, Dialogue, Objective & Result SFX")]
        public AudioClip versusDrumroll;
        public AudioClip battleFoghorn;
        public AudioClip dialogueBubble;
        public AudioClip dialogueTick;
        public AudioClip[] dialogueGrunts;
        public AudioClip[] parchmentWrites;
        public AudioClip parchmentCheckmark;
        public AudioClip starTwinkle;
        public AudioClip[] victoryFireworks;
        public AudioClip timerTick;
        public AudioClip warningTick;

        [Header("Zeppelin, Ship & Ambience SFX")]
        public AudioClip battleAmbienceLoop;
        public AudioClip airshipHumLoop;
        public AudioClip shipHighlight;
        public AudioClip buildingHighlight;
        public AudioClip dockLock;
        public AudioClip dockUnlock;
        public AudioClip hqDamageSting;

        [Header("Buildings, Territory & Economy SFX")]
        public AudioClip goldChaChing;
        public AudioClip cargoPickup;
        public AudioClip cargoCancel;
        public AudioClip constructionLoop;
        public AudioClip structureReady;
        public AudioClip structureUpgrade;
        public AudioClip structureRepair;
        public AudioClip structureFall;
        public AudioClip structureSettle;
        public AudioClip structureExplode;
        public AudioClip waterSplash;
        public AudioClip balloonDrop;
        public AudioClip balloonInflate;
        public AudioClip territoryGain;
        public AudioClip minePlace;
        public AudioClip mineInTerritory;
        public AudioClip mineDrill;
        public AudioClip mineClink;

        [Header("Cannon & Projectile SFX")]
        public AudioClip cannonAim;
        public AudioClip cannonReady;
        public AudioClip cannonFire;
        public AudioClip cannonFireAlt;
        public AudioClip cannonWhistleLoop;
        public AudioClip cannonDirectHit;
        public AudioClip terrainImpact;
        public AudioClip terrainImpactHeavy;
        public AudioClip terrainRumble;

        [Header("Shield Tower SFX")]
        public AudioClip shieldDeploy;
        public AudioClip shieldHumLoop;
        public AudioClip shieldAbsorb;
        public AudioClip shieldBreak;
    }
}
