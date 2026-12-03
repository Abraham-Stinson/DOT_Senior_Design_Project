
using System;
using UnityEngine;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    [RequireComponent(typeof(BuildingFootprint))]
    public sealed class BuildingUpgrade : MonoBehaviour
    {
        [Header("Upgrade Configuration")]
        [SerializeField]
        private BuildingUpgradeData upgradeData;

        [Header("Runtime State")]
        [SerializeField]
        private int currentLevel = 1;

        public event Action<int, int> LevelChanged;

        public int CurrentLevel => currentLevel;

        public int MaxLevel =>
            upgradeData != null
                ? upgradeData.MaxLevel
                : 1;

        public bool IsMaxLevel =>
            currentLevel >= MaxLevel;

        public BuildingUpgradeData.LevelStats CurrentStats =>
            upgradeData != null
                ? upgradeData.GetStats(currentLevel)
                : null;

        public BuildingUpgradeData.LevelStats NextStats =>
            upgradeData != null
                ? upgradeData.GetStats(currentLevel + 1)
                : null;

        public int NextUpgradeCost =>
            NextStats != null
                ? NextStats.upgradeCost
                : 0;

        public bool TryUpgrade(
            TerritoryOwner playerOwner,
            GoldEconomy economy)
        {
            if (!BattleSessionBootstrap.CanControl(gameObject.scene,playerOwner) || !isActiveAndEnabled ||
                economy == null ||
                economy.gameObject.scene != gameObject.scene ||
                upgradeData == null ||
                IsMaxLevel)
            {
                return false;
            }

            BuildingFootprint footprint =
                GetComponent<BuildingFootprint>();

            if (playerOwner == TerritoryOwner.None ||
                footprint.Owner != playerOwner)
            {
                return false;
            }

            var next = NextStats;

            if (next == null || next.upgradeCost < 0)
                return false;

            if (!economy.TrySpendGold(
                playerOwner, next.upgradeCost))
            {
                Debug.Log("[Upgrade] Not enough gold.");
                return false;
            }

            int previousLevel = currentLevel;

            currentLevel++;

            LevelChanged?.Invoke(
                previousLevel,
                currentLevel);

            Debug.Log(
                $"[Upgrade] {gameObject.name}: " +
                $"Lv.{previousLevel} -> Lv.{currentLevel}. " +
                $"Cost: {next.upgradeCost}");

            return true;
        }
    }
}
