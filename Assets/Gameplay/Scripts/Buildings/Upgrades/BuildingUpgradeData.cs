
using System;
using UnityEngine;

namespace PirateGame.Gameplay.Buildings
{
    [CreateAssetMenu(
        fileName = "BuildingUpgradeData",
        menuName = "Pirate Game/Building Upgrade Data")]
    public sealed class BuildingUpgradeData : ScriptableObject
    {
        [Serializable]
        public sealed class LevelStats
        {
            [Min(0)] public int upgradeCost;
            [Min(1)] public int maxHealth = 15;
            [Min(0)] public int damage = 5;
            [Min(0.1f)] public float maxProjectileSpeed = 10f;
            [Min(0f)] public float explosionRadius = 0.65f;
            [Min(0.1f)] public float cooldown = 12f;
        }

        [SerializeField]
        private LevelStats[] levels =
        {
            new LevelStats
            {
                upgradeCost = 0,
                maxHealth = 15,
                damage = 5,
                maxProjectileSpeed = 10f,
                explosionRadius = 0.65f,
                cooldown = 12f
            },

            new LevelStats
            {
                upgradeCost = 60,
                maxHealth = 20,
                damage = 7,
                maxProjectileSpeed = 12f,
                explosionRadius = 0.85f,
                cooldown = 13f
            },

            new LevelStats
            {
                upgradeCost = 90,
                maxHealth = 25,
                damage = 10,
                maxProjectileSpeed = 14f,
                explosionRadius = 1.1f,
                cooldown = 14f
            }
        };

        public int MaxLevel =>
            levels != null ? levels.Length : 0;

        public LevelStats GetStats(int level)
        {
            if (level < 1 || level > MaxLevel)
                return null;

            return levels[level - 1];
        }
    }
}
