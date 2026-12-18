using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using PirateGame.Audio;
using PirateGame.Gameplay.Combat;
using PirateGame.Gameplay.Economy;
using PirateGame.Gameplay.Terrain;
using PirateGame.Gameplay.Territory;

namespace PirateGame.Gameplay.Buildings
{
    // The placed building owns investment, construction progress and terminal sale.
    public sealed class BuildingConstruction : MonoBehaviour
    {
        static readonly HashSet<BuildingConstruction> activeSites = new();
        internal static bool AnyConstructingIn(Scene scene)
        {
            foreach (var site in activeSites)
                if (site && site.isActiveAndEnabled && !site.Completed && site.gameObject.scene == scene)
                    return true;
            return false;
        }

        CombatHealth health;
        TerritorySource source;
        BuildingActor actor;
        BuildingFootprint footprint;
        BuildingUpgrade upgrade;
        Transform interactionPoint;
        SpriteRenderer[] visuals;
        Color[] originalColors;
        Vector3[] artPositions, artScales;
        float duration, elapsed, targetRadius, refundRatio;
        int grantedHealth, spent;
        public float Progress => Mathf.Clamp01(elapsed / duration);
        internal bool CanInteract { get; private set; }
        public bool Completed { get; private set; }
        public float FeedbackUntil { get; private set; }
        internal Vector2 InteractionPoint => interactionPoint.position;

        internal static bool IsComplete(Component component) =>
            !component.TryGetComponent<BuildingConstruction>(out var construction) || construction.Completed;

        internal void Initialize(BuildingPlacementController.BuildingSlot slot, int paid, float radius, float refund)
        {
            health = GetComponent<CombatHealth>();
            CanInteract = !TryGetComponent<CombatTarget>(out var target) || target.AllowsInteraction;
            source = GetComponent<TerritorySource>();
            actor = GetComponent<BuildingActor>();
            footprint = GetComponent<BuildingFootprint>();
            upgrade = GetComponent<BuildingUpgrade>();
            interactionPoint = GetComponent<CannonTower>()?.DockPoint ?? GetComponent<ShieldTower>()?.DockPoint ?? transform;
            duration = Mathf.Max(.01f, slot.constructionSeconds);
            targetRadius = radius;
            refundRatio = refund;
            spent = paid;
            grantedHealth = 1;
            health.BeginConstruction();
            if (source) source.Configure(footprint.Owner, 0);
            visuals = GetComponentsInChildren<SpriteRenderer>(true);
            originalColors = new Color[visuals.Length];
            if (slot.placementMode != BuildingPlacementController.PlacementMode.Floating)
            {
                artPositions = new Vector3[visuals.Length];
                artScales = new Vector3[visuals.Length];
            }
            for (int i = 0; i < visuals.Length; i++)
            {
                originalColors[i] = visuals[i].color;
                if (artPositions == null) continue;
                artPositions[i] = visuals[i].transform.localPosition;
                artScales[i] = visuals[i].transform.localScale;
            }
            Fade(0);
            activeSites.Add(this);
            if (upgrade) upgrade.LevelChanged += OnUpgrade;
        }

        internal void PresentReplica(float completion, float radius)
        {
            float value = Mathf.Clamp01(completion);
            if (Completed != (value >= 1) || !Mathf.Approximately(Progress,value))
            {
                elapsed = value * duration;
                if (!Completed && value >= 1)
                {
                    FeedbackUntil = Time.time + .38f;
                    GameAudio.PlayStructureReady(transform.position, radius > 0f);
                }
                Completed = value >= 1;
                if (Completed) activeSites.Remove(this);
                else activeSites.Add(this);
                Fade(value);
            }
            if (source) source.Configure(footprint.Owner,radius);
        }

        void Update()
        {
            if (Completed || !health || health.IsDead || !BattleSessionBootstrap.CanSimulateGameplay(gameObject.scene))
                return;
            elapsed += Time.deltaTime;
            float progress = Progress;
            int earned = 1 + Mathf.FloorToInt((health.MaxHealth - 1) * progress);
            if (earned > grantedHealth)
            {
                health.Heal(earned - grantedHealth);
                grantedHealth = earned;
            }
            if (source) source.Configure(footprint.Owner, targetRadius * progress);
            Fade(progress);
            if (progress < 1) return;
            Completed = true;
            activeSites.Remove(this);
            FeedbackUntil = Time.time + .38f;
            GameAudio.PlayStructureReady(transform.position, targetRadius > 0f);
            NotifyNewlyCoveredDeposits();
        }

        void NotifyNewlyCoveredDeposits()
        {
            if (!source || targetRadius <= 0f) return;
            foreach (var deposit in GoldDeposit.ActiveDeposits)
            {
                if (!deposit || !deposit.IsAvailable || deposit.gameObject.scene != gameObject.scene) continue;
                if (source.Contains(deposit.Position))
                {
                    GameAudio.PlayDepositEnteredTerritory(deposit.Position);
                    break;
                }
            }
        }

        void Fade(float progress)
        {
            float scale = Mathf.SmoothStep(.65f, 1f, progress);
            Vector2 anchor = footprint.GroundAnchor;
            for (int i = 0; i < visuals.Length; i++)
            {
                if (!visuals[i]) continue;
                Color color = originalColors[i];
                color.a *= Mathf.SmoothStep(.3f, 1f, progress);
                visuals[i].color = color;
                var part = visuals[i].transform;
                if (artPositions == null || part == transform || !visuals[i].enabled) continue;
                Vector3 pivot = part.parent.InverseTransformPoint(new Vector3(anchor.x, anchor.y, transform.position.z));
                part.localPosition = Vector3.Lerp(pivot, artPositions[i], scale);
                part.localScale = artScales[i] * scale;
            }
        }

        void OnUpgrade(int previous, int current)
        {
            spent += upgrade.CurrentStats.upgradeCost;
            FeedbackUntil = Time.time + .38f;
        }

        internal bool TrySell(TerritoryOwner owner, GoldEconomy economy, Vector2 operatorPosition, float allowedRange)
        {
            if (!CanInteract || !Completed || !health || health.IsDead || !actor || !economy ||
                economy.gameObject.scene != gameObject.scene || footprint.Owner != owner ||
                !BattleSessionBootstrap.CanControl(gameObject.scene, owner) ||
                Vector2.Distance(operatorPosition, InteractionPoint) > allowedRange)
                return false;
            if (!actor.TryDestroy(DestructionReason.Sold)) return false;
            economy.AddGold(owner, Mathf.FloorToInt(spent * refundRatio));
            GameAudio.PlayStructureSold(transform.position);
            return true;
        }

        void OnDisable() => activeSites.Remove(this);

        void OnDestroy()
        {
            activeSites.Remove(this);
            if (upgrade) upgrade.LevelChanged -= OnUpgrade;
        }
    }
}
