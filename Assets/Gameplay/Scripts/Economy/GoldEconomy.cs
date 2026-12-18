
using System;
using UnityEngine;
using PirateGame.Audio;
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

        float blueReplicaIncome, redReplicaIncome;
        internal void PresentReplica(TerritoryOwner owner, int gold, float income)
        {
            if (!BattleSessionBootstrap.IsReplica(gameObject.scene)) return;
            if (owner == TerritoryOwner.Blue) blueReplicaIncome = income;
            else redReplicaIncome = income;
            SetGold(owner,gold);
        }

        internal void PresentIncome(TerritoryOwner owner,int gold, Vector3 origin)
        {
            GameAudio.PlayMinePayout(origin);
            MinePaid?.Invoke(owner,gold,origin);
        }

        public event Action<TerritoryOwner, int, Vector3> MinePaid;

        public float IncomePerMinute(TerritoryOwner owner)
        {
            if (BattleSessionBootstrap.IsReplica(gameObject.scene))
                return owner == TerritoryOwner.Blue ? blueReplicaIncome : redReplicaIncome;
            float rate = enablePassiveIncome ? goldPerSecond : 0;
            foreach (var mine in MiningCamp.Active)
                if (mine.gameObject.scene == gameObject.scene && mine.Owner == owner) rate += mine.GoldPerSecond;
            return rate * 60f;
        }

        internal bool PayMine(TerritoryOwner team, int amount, Vector3 origin)
        {
            if (!AddGold(team, amount)) return false;
            GameAudio.PlayMinePayout(origin);
            MinePaid?.Invoke(team, amount, origin);
            return true;
        }

        public event Action<TerritoryOwner, int>
            GoldChanged;

        private void Awake()
        {
            ResetEconomy();
        }

        private void Update()
        {
            if (!enablePassiveIncome || goldPerSecond <= 0 ||
                !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene))
                return;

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
            return !BattleMatch.IsStopped(gameObject.scene) && BattleSessionBootstrap.AllowsLocalMutation(gameObject.scene) && IsValidOwner(owner) &&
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
            if (BattleMatch.IsStopped(gameObject.scene) || !BattleSessionBootstrap.AllowsLocalMutation(gameObject.scene) || !IsValidOwner(owner) || amount < 0)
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
            if (BattleMatch.IsStopped(gameObject.scene)) return;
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
