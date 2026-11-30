
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Economy
{
    public sealed class GoldEconomy : MonoBehaviour
    {
        [Header("Starting Gold")]

        [SerializeField, Min(0)]
        private int blueStartingGold = 100;

        [SerializeField, Min(0)]
        private int redStartingGold = 100;

        [Header("Passive Ship Income")]

        [SerializeField]
        private bool enablePassiveIncome = true;

        [SerializeField, Min(0)]
        private int goldPerSecond = 1;

        [Header("Runtime Gold")]

        [SerializeField] private int blueGold;
        [SerializeField] private int redGold;

        private float incomeTimer;

        public event Action<TerritoryOwner, int>
            GoldChanged;

        private void Awake()
        {
            ResetEconomy();
        }

        private void Update()
        {
            if (!enablePassiveIncome ||
                goldPerSecond <= 0 ||
                !Application.isEditor ||
                SceneManager.sceneCount != 1 ||
                gameObject.scene !=
                    SceneManager.GetActiveScene() ||
                gameObject.scene.name != "Level_01")
            {
                return;
            }

            incomeTimer += Time.deltaTime;

            while (incomeTimer >= 1f)
            {
                incomeTimer -= 1f;

                AddGold(
                    TerritoryOwner.Blue,
                    goldPerSecond);

                AddGold(
                    TerritoryOwner.Red,
                    goldPerSecond);
            }
        }

        public int GetGold(TerritoryOwner owner)
        {
            switch (owner)
            {
                case TerritoryOwner.Blue:
                    return blueGold;

                case TerritoryOwner.Red:
                    return redGold;

                default:
                    return 0;
            }
        }

        public bool CanAfford(
            TerritoryOwner owner,
            int amount)
        {
            return IsValidOwner(owner) &&
                   amount >= 0 &&
                   GetGold(owner) >= amount;
        }

        public bool TrySpendGold(
            TerritoryOwner owner,
            int amount)
        {
            if (!CanAfford(owner, amount))
                return false;

            SetGold(
                owner,
                GetGold(owner) - amount);

            return true;
        }

        public bool AddGold(
            TerritoryOwner owner,
            int amount)
        {
            if (!IsValidOwner(owner) || amount < 0)
                return false;

            long result =
                (long)GetGold(owner) + amount;

            SetGold(
                owner,
                (int)Math.Min(
                    result,
                    int.MaxValue));

            return true;
        }

        public void ResetEconomy()
        {
            incomeTimer = 0f;

            SetGold(
                TerritoryOwner.Blue,
                blueStartingGold);

            SetGold(
                TerritoryOwner.Red,
                redStartingGold);
        }

        private void SetGold(
            TerritoryOwner owner,
            int amount)
        {
            amount = Mathf.Max(0, amount);

            switch (owner)
            {
                case TerritoryOwner.Blue:

                    if (blueGold == amount)
                        return;

                    blueGold = amount;
                    break;

                case TerritoryOwner.Red:

                    if (redGold == amount)
                        return;

                    redGold = amount;
                    break;

                default:
                    return;
            }

            GoldChanged?.Invoke(owner, amount);
        }

        private bool IsValidOwner(
            TerritoryOwner owner)
        {
            return owner == TerritoryOwner.Blue ||
                   owner == TerritoryOwner.Red;
        }
    }
}
