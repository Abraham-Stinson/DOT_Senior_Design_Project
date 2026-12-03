
using System;
using UnityEngine;
using PirateGame.Gameplay.Buildings;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Combat
{
    [DisallowMultipleComponent]
    public sealed class CombatHealth : MonoBehaviour
    {
        [Header("Health Settings")]

        [SerializeField, Min(1)]
        private int baseMaxHealth = 10;

        [Header("Runtime State")]

        [SerializeField] private int maxHealth;
        [SerializeField] private int currentHealth;
        [SerializeField] private bool isDead;

        private BuildingFootprint footprint;
        private BuildingUpgrade upgrade;
        private TerritorySource territorySource;

        private bool initialized;

        public int MaxHealth => maxHealth;
        public int CurrentHealth => currentHealth;

        public bool IsDead => isDead;

        public float HealthNormalized =>
            maxHealth > 0
                ? (float)currentHealth / maxHealth
                : 0f;

        public TerritoryOwner Owner
        {
            get
            {
                if (footprint != null)
                    return footprint.Owner;

                if (territorySource != null)
                    return territorySource.Owner;

                return TerritoryOwner.None;
            }
        }

        public event Action<int, int> HealthChanged;

        public event Action<CombatHealth> Died;

        private void Awake()
        {
            footprint =
                GetComponent<BuildingFootprint>();

            upgrade =
                GetComponent<BuildingUpgrade>();

            territorySource =
                GetComponentInChildren<TerritorySource>(
                    true);
        }

        private void OnEnable()
        {
            if (!initialized)
            {
                maxHealth = ResolveMaxHealth();
                currentHealth = maxHealth;
                isDead = false;
                initialized = true;
            }

            if (upgrade != null)
                upgrade.LevelChanged += OnLevelChanged;
        }

        private void OnDisable()
        {
            if (upgrade != null)
                upgrade.LevelChanged -= OnLevelChanged;
        }

        private int ResolveMaxHealth()
        {
            if (upgrade != null &&
                upgrade.CurrentStats != null)
            {
                return Mathf.Max(
                    1,
                    upgrade.CurrentStats.maxHealth);
            }

            return Mathf.Max(1, baseMaxHealth);
        }

        public int ConstructionCapacity => ResolveMaxHealth();

        internal void BeginConstruction()
        {
            upgrade = GetComponent<BuildingUpgrade>();
            maxHealth = ResolveMaxHealth();
            currentHealth = 1;
            initialized = true;
        }

        internal void PresentReplica(int hp, int maximum)
        {
            var online = BattleSessionBootstrap.OnlineFor(gameObject.scene);
            if (!online || online.Host || maximum < 1 || currentHealth == hp && maxHealth == maximum) return;
            maxHealth = maximum;
            currentHealth = Mathf.Clamp(hp,0,maximum);
            isDead = currentHealth == 0;
            NotifyHealthChanged();
        }

        public bool ApplyDamage(int amount)
        {
            if (BattleMatch.IsStopped(gameObject.scene) || !BattleSessionBootstrap.AllowsLocalMutation(gameObject.scene) || !initialized ||
                !isActiveAndEnabled ||
                isDead ||
                amount <= 0)
            {
                return false;
            }

            currentHealth = Mathf.Max(
                0,
                currentHealth - amount);

            isDead = currentHealth == 0;

            NotifyHealthChanged();

            if (isDead)
            {
                Died?.Invoke(this);
            }

            return true;
        }

        public bool Heal(int amount)
        {
            if (BattleMatch.IsStopped(gameObject.scene) || !BattleSessionBootstrap.AllowsLocalMutation(gameObject.scene) || !initialized ||
                !isActiveAndEnabled ||
                isDead ||
                amount <= 0 ||
                currentHealth >= maxHealth)
            {
                return false;
            }

            int missingHealth =
                maxHealth - currentHealth;

            currentHealth += Mathf.Min(
                amount,
                missingHealth);

            NotifyHealthChanged();

            return true;
        }

        private void OnLevelChanged(
            int previousLevel,
            int newLevel)
        {
            if (isDead)
                return;

            int previousMax = maxHealth;

            maxHealth = ResolveMaxHealth();

            int difference =
                maxHealth - previousMax;

            currentHealth = Mathf.Clamp(
                currentHealth + difference,
                1,
                maxHealth);

            NotifyHealthChanged();
        }

        private void NotifyHealthChanged()
        {
            HealthChanged?.Invoke(
                currentHealth,
                maxHealth);
        }
    }
}
