using System.Collections;
using PirateGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace PirateGame.Gameplay
{
    [DefaultExecutionOrder(-90)]
    public sealed class BattleFieldHud : MonoBehaviour
    {
        public BattleHud hud;
        public Button resume, leave;
        public GameObject pausePanel;
        [SerializeField] BattlePresentation presentation;
        private BattleLaunchService session;
        private BattleSessionBootstrap field;
        private EventSystem offlineEvents;
        private bool originalNavigation;
        private bool onlinePresentation;
        private bool ready;
        private bool offlinePaused;
        private float previousTimeScale;
        public event System.Action OfflinePauseRequested;
        public event System.Action SkirmishPausePoll;
        public bool Ready => ready;
        private IEnumerator Start()
        {
            session = FindFirstObjectByType<BattleLaunchService>();
            if (!session || !session.Busy) { gameObject.SetActive(false); yield break; }
            if (session.IntroductionPending)
            {
                var canvas = GetComponentInParent<Canvas>();
                bool restore = canvas && canvas.enabled;
                if (restore) canvas.enabled = false;
                yield return new WaitUntil(() => !session || !session.IntroductionPending);
                if (!session || !session.IsActive) yield break;
                if (restore) canvas.enabled = true;
            }
            field = FindFirstObjectByType<BattleSessionBootstrap>();
            session.MatchFinished += EndMatch;
            var ctx = session.Context;
            var team = ctx.Mode == BattleMode.OnlinePvP && !session.network.Session.IsServer
                ? Territory.TerritoryOwner.Red : ctx.LocalTeam;
            var hand = team == Territory.TerritoryOwner.Red ? ctx.RedLoadout : ctx.BlueLoadout;
            var state = new BattleHudState();
            string[] names = {"Territory Balloon","Mining Camp","Cannon Tower","Shield Tower"};
            for (int i = 0; i < 5; i++)
            {
                int card = BattleCards.Card(hand,i);
                if (card >= 0) state.cards[i] = new HudCard { occupied = true, name = names[card], fallbackGlyph = card+1 };
            }
            hud.Present(state);
            hud.gold.text = hud.production.text = hud.friendly.amount.text = hud.enemy.amount.text = "—";
            hud.Requested += Request;
            resume.onClick.AddListener(() => Pause(false));
            leave.onClick.AddListener(session.Leave);
            pausePanel.SetActive(false);
            var look = GameplayPresentationTheme.Shared;
            if (look)
            {
                look.StyleMenu(pausePanel.transform);
                if (pausePanel.TryGetComponent<Image>(out var backdrop)) look.Apply(backdrop, look.parchment, Color.white);
            }
            if (ctx.Mode == BattleMode.OnlinePvP) hud.pause.Select();
            else
            {
                if (!presentation) presentation = gameObject.AddComponent<BattlePresentation>();
                presentation.Bind(ctx, hud.transform.parent);
                hud.gameObject.SetActive(false);
                offlineEvents = EventSystem.current;
                if (offlineEvents) originalNavigation = offlineEvents.sendNavigationEvents;
                SetOfflineNavigation(false);
            }
            ready = true;
        }
        void Request(HudIntent action, int slot) { if (action == HudIntent.Pause) Pause(true); }
        void Update()
        {
            if (!ready) return;
            var online = field ? field.Online : null;
            if (online) online.LocalMenuOpen = pausePanel.activeSelf;
            if (!onlinePresentation && online && online.HasLocalPilot && (online.Host || online.HasPresentation))
            {
                if (!presentation) presentation = gameObject.AddComponent<BattlePresentation>();
                presentation.Bind(session.Context,hud.transform.parent);
                hud.gameObject.SetActive(false);
                onlinePresentation = true;
                offlineEvents = EventSystem.current;
                if (offlineEvents) originalNavigation = offlineEvents.sendNavigationEvents;
                SetOfflineNavigation(pausePanel.activeSelf);
                presentation.SetPaused(pausePanel.activeSelf);
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                if (session.Context.Mode == BattleMode.Campaign) OfflinePauseRequested?.Invoke();
                else if (session.Context.Mode == BattleMode.OnlinePvP) Pause(!pausePanel.activeSelf);
            }
            if (session.IsActive && !session.Result.HasValue) SkirmishPausePoll?.Invoke();
        }

        public void SetOfflinePaused(bool paused)
        {
            if (!ready || !session.IsActive || session.Context.Mode == BattleMode.OnlinePvP || offlinePaused == paused) return;
            field.SetOfflinePaused(paused);
            presentation.SetPaused(paused);
            SetOfflineNavigation(false);
            if (paused)
            {
                previousTimeScale = Time.timeScale;
                offlinePaused = true;
                Time.timeScale = 0f;
            }
            else RestoreOfflineClock();
        }

        void RestoreOfflineClock()
        {
            if (!offlinePaused) return;
            offlinePaused = false;
            Time.timeScale = previousTimeScale;
        }
        void Pause(bool open)
        {
            if (!session.Busy) return;
            pausePanel.SetActive(open);
            hud.gameObject.SetActive(!open && session.Context.Mode == BattleMode.OnlinePvP && !onlinePresentation);
            if (session.Context.Mode != BattleMode.OnlinePvP)
            {
                field.SetOfflinePaused(open);
                presentation.SetPaused(open);
                SetOfflineNavigation(open);
                if (open) resume.Select();
            }
            else
            {
                if (onlinePresentation)
                {
                    presentation.SetPaused(open);
                    SetOfflineNavigation(open);
                }
                if (field && field.Online) field.Online.LocalMenuOpen = open;
                if (open) resume.Select();
                else if (!onlinePresentation) hud.pause.Select();
            }
        }
        // Enter and the arrow keys belong to Player 2 during gameplay.
        void SetOfflineNavigation(bool menus)
        {
            if (!offlineEvents) return;
            offlineEvents.sendNavigationEvents = menus && originalNavigation;
            if (!menus) offlineEvents.SetSelectedGameObject(null);
        }
        void EndMatch(BattleMatchResult result)
        {
            RestoreOfflineClock();
            if (presentation)
            {
                presentation.PresentResult(result);
                if (result.Mode != BattleMode.OnlinePvP) presentation.SetPaused(true);
            }
            SetOfflineNavigation(true);
            gameObject.SetActive(false);
        }
        void OnDestroy()
        {
            RestoreOfflineClock();
            SetOfflineNavigation(true);
            if (session) session.MatchFinished -= EndMatch;
            if (hud) hud.Requested -= Request;
        }
    }
}
