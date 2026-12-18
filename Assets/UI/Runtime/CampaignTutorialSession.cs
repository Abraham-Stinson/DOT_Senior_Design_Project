using System;
using PirateGame.Audio;
using PirateGame.Gameplay;
using PirateGame.Gameplay.Territory;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PirateGame.UI
{
    [Serializable] internal sealed class CampaignTutorialDefinition
    {
        [Serializable] internal sealed class Cue
        {
            public string id, text, note, target;
            public string[] keys;
            public int card;
            public Vector2 point;
        }

        public float movementThreshold = 1.5f, aimThreshold = 8f, completionSeconds = 1.5f;
        public Cue[] steps;
    }

    internal sealed class CampaignTutorialSession : IDisposable
    {
        private static readonly string[] ActionKey = { "SPACE" }, CancelKey = { "X" };
        private readonly CampaignTutorialRun run;
        private readonly TutorialHUD view;
        private readonly BattleFieldHud field;
        private readonly CampaignTutorialDefinition definition;
        private readonly TerritoryOwner team;
        private readonly Action recordCompletion;
        private BattlePresentation presentation;
        private TutorialStep? shown;
        private string shownNote;
        private string[] shownKeys;
        private Transform target;
        private bool completed;

        public CampaignTutorialSession(CampaignTutorialRun run, BattleFieldHud field, TutorialHUD prefab,
            CampaignTutorialDefinition definition, TerritoryOwner team, Action recordCompletion)
        {
            this.run = run;
            this.field = field;
            this.definition = definition;
            this.team = team;
            this.recordCompletion = recordCompletion;
            view = Object.Instantiate(prefab, field.GetComponentInParent<Canvas>().rootCanvas.transform, false);
            view.name = prefab.name;
        }

        public void Tick()
        {
            if (completed || !view || !field) return;
            view.SetSuspended(!run.Running);
            if (!run.Running) return;
            run.Tick(Time.deltaTime);
            if (run.Step == TutorialStep.FreeCombat)
            {
                completed = true;
                GameAudio.PlayParchmentCheckmark();
                recordCompletion();
                run.Dispose();
                view.Hide();
                return;
            }

            var cue = definition.steps[(int)run.Step];
            string note = cue.note;
            var keys = cue.keys;
            Transform nextTarget = null;
            Vector3 offset = default;
            switch (cue.target)
            {
                case "hq":
                    nextTarget = run.Headquarters;
                    offset = Vector3.up * 1.65f;
                    break;
                case "card":
                    if (run.Step == TutorialStep.PurchaseSecondBalloon && !run.Deposit)
                    {
                        keys = null;
                        note = "No deposit remains. Restart from Pause.";
                    }
                    else if (run.IsCarrying)
                    {
                        keys = CancelKey;
                        note = "Cancel or place the carried building.";
                    }
                    else if (run.ShopOpen)
                    {
                        if (!presentation) presentation = field.GetComponent<BattlePresentation>();
                        if (presentation) nextTarget = presentation.VisibleTutorialCard(team, cue.card);
                        if (!run.CanAfford(cue.card)) note = "Waiting for gold.";
                    }
                    else
                    {
                        keys = ActionKey;
                        note = "Return to your ship.";
                        nextTarget = run.Headquarters;
                        offset = Vector3.up * 1.65f;
                    }
                    break;
                case "placement":
                case "gold":
                    int slot = cue.target == "gold" ? 1 : run.Step == TutorialStep.PlaceCannon ? 2 : 0;
                    nextTarget = run.PlacementTarget(slot, cue.point, run.Step == TutorialStep.ReachDeposit);
                    offset = Vector3.up * .22f;
                    if (!nextTarget && cue.target == "gold" && run.SiteUsable && run.Deposit && run.Deposit.IsAvailable)
                    {
                        nextTarget = run.Deposit.transform;
                        offset = Vector3.up * .38f;
                    }
                    if (!nextTarget)
                    {
                        keys = null;
                        note = run.CarriedCard == slot ? "Find a valid placement location." : "Waiting for construction.";
                    }
                    break;
                case "tower":
                    if (run.Tower) nextTarget = run.Tower.DockPoint;
                    offset = Vector3.up * .45f;
                    break;
            }

            if (shown != run.Step || shownNote != note || shownKeys != keys)
            {
                if (shown.HasValue && shown != run.Step) GameAudio.PlayParchmentCheckmark();
                shown = run.Step;
                shownNote = note;
                shownKeys = keys;
                view.Show(cue.text, keys, note);
                target = null;
            }
            if (target == nextTarget) return;
            target = nextTarget;
            if (target is RectTransform card) view.Targets.FollowCard(card);
            else if (target) view.Targets.FollowWorld(target, Camera.main, offset);
            else view.Targets.Clear();
        }

        public void Dispose()
        {
            run.Dispose();
            if (!view) return;
            view.Targets.Clear();
            view.gameObject.SetActive(false);
            Object.Destroy(view.gameObject);
        }
    }
}
