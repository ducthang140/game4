using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// The single owner of run state: Menu → Playing → Cleared → next stage. The UI lives in the scene
    /// (Canvas/…); this component only wires the views it references to the game logic.
    /// Two modes: the campaign, and the daily stage (unlocked after clearing stage 20; clearing it continues into the campaign).
    /// </summary>
    public class GameController : MonoBehaviour
    {
        public enum RunState { Menu, Playing, Cleared }
        public enum Mode { Campaign, Daily }

        public const string SaveKey = "gridpuzzle.stage";          // current campaign stage index
        public const string ClearedKey = "gridpuzzle.cleared";     // number of campaign stages cleared
        public const string DailyDoneKey = "gridpuzzle.daily.done"; // yyyymmdd of the last day whose daily was cleared (on that day)
        public const string DailyStreakKey = "gridpuzzle.daily.streak"; // consecutive dailies cleared, 1..7
        public const int DailyUnlockStage = 20;
        public const string EditorAutoStartKey = "gridpuzzle.editor.autostart";
        public const string GadgetGrantedKey = "gridpuzzle.gadget.granted."; // + GadgetType index

        [SerializeField] StageLibrary library;

        public RunState State { get; private set; }
        public Mode CurrentMode { get; private set; }
        /// <summary>Campaign stage index (while a daily is open, the campaign stage the player will return to).</summary>
        public int StageIndex { get; private set; }
        /// <summary>Date of the daily stage that is open (only meaningful in Daily mode).</summary>
        public System.DateTime DailyDate { get; private set; }
        public int StageCount => library != null && library.Stages.Count > 0 ? library.Stages.Count : int.MaxValue;
        public StageData Stage { get; private set; }
        public PlayState Play { get; private set; }
        /// <summary>The stage layout as changed by gadgets (Stage.Cells stays the original).</summary>
        Cell[] layout;
        /// <summary>The gadget being aimed, if any; for Teleport, pendingPad is the first pad chosen.</summary>
        GadgetType? armed;
        int pendingPad = -1;
        int boardSibling = -1;

        public event System.Action<RunState> StateChanged;
        public event System.Action StageLoaded;

        [Header("UI (scene references)")]
        [SerializeField] BoardView board;
        [SerializeField] HudView hud;
        [SerializeField] ControlsView controls;
        [SerializeField] MenuView menu;
        [SerializeField] GadgetBar gadgets;
        [Tooltip("Full-screen invisible catcher shown while a gadget is aimed: a tap on it cancels.")]
        [SerializeField] Image gadgetCatcher;
        [SerializeField] RefillPopup refill;
        [SerializeField] StoreView store;
        [SerializeField] PurchasePopup purchasePopup;
        [SerializeField] SettingsPopup settings;
        [SerializeField] AdService ads;
        [Tooltip("Where the test-only stage picker is built (editor and development builds).")]
        [SerializeField] RectTransform debugParent;
        [Tooltip("Pause between the end of the finish cascade and the stage complete popup, in seconds (lets the goal chime fade first).")]
        [SerializeField, Range(0f, 1f)] float clearPopupDelay = 0.45f;
        /// <summary>Coins paid for the last clear, and the perfect streak before it (for the clear card).</summary>
        Economy.Payout lastPay;
        int lastPrevStreak;

        public int Cleared
        {
            get => PlayerPrefs.GetInt(ClearedKey, 0);
            set => PlayerPrefs.SetInt(ClearedKey, Mathf.Max(0, value));
        }

        public bool DailyUnlocked => Cleared >= DailyUnlockStage;
        public int CampaignIndex => Mathf.Max(0, PlayerPrefs.GetInt(SaveKey, 0));
        public static System.DateTime Today => DailySchedule.Today(System.DateTime.UtcNow);
        public bool DailyDoneToday => PlayerPrefs.GetInt(DailyDoneKey, 0) == DailySchedule.Stamp(Today);
        /// <summary>How many streak pips the menu lights (0..7).</summary>
        public int DailyStreakShown => DailySchedule.ShownStreak(PlayerPrefs.GetInt(DailyDoneKey, 0), PlayerPrefs.GetInt(DailyStreakKey, 0), Today);

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (library == null) library = Resources.Load<StageLibrary>("StageLibrary");
            if (library == null || library.Stages.Count == 0)
                Debug.LogWarning("No baked StageLibrary found; generating stages at runtime. Use Tools > Grid Puzzle > Stage Baker.");
            // Older saves only stored the current stage: stage index i means stages 1..i were cleared.
            if (!PlayerPrefs.HasKey(ClearedKey)) Cleared = CampaignIndex;
            StageIndex = CampaignIndex;
            GrantUnlockedGadgets();
            BuildUI();
            ShowMenu();
#if UNITY_EDITOR
            // Stage Baker's "Play stage N" skips the menu.
            if (PlayerPrefs.GetInt(EditorAutoStartKey, 0) == 1) { PlayerPrefs.DeleteKey(EditorAutoStartKey); StartCampaign(); }
#endif
        }

        void BuildUI()
        {
            hud.Bind(OpenSettings, NextStage, ShowMenu, OpenStore);
            controls.Bind(d => Move(d), () => { if (State == RunState.Cleared) NextStage(); });
            gadgets.Bind(PressGadget);
            RefreshGadgets();

            // While a gadget is aimed, the catcher sits over everything but the board: a tap on it cancels.
            var catcherTap = gadgetCatcher.GetComponent<CellTap>();
            if (catcherTap == null) catcherTap = gadgetCatcher.gameObject.AddComponent<CellTap>();
            catcherTap.OnTap = CancelGadget;
            gadgetCatcher.raycastTarget = true;
            gadgetCatcher.gameObject.SetActive(false);
            board.CellTapped += TapCell;
            Wallet.Changed += RefreshGadgets;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Testing only: stage select. Compiled out of release builds.
            if (debugParent != null) gameObject.AddComponent<DebugStagePicker>().Init(debugParent, this);
#endif

            menu.Bind(this);
            refill.Bind(OpenStore, t => gadgets.Punch(t));
            store.Bind(p => purchasePopup.Show(p));
            purchasePopup.Bind();
            settings.Bind(Restart);
            ads.Bind();
        }

        void OnDestroy() => Wallet.Changed -= RefreshGadgets;

        /// <summary>Settings window; Restart is offered only while a stage is being played.</summary>
        public void OpenSettings()
        {
            CancelGadget();
            settings.Show(State == RunState.Playing && !menu.Visible);
        }

        public void OpenStore()
        {
            CancelGadget();
            store.Show();
        }

        public void ShowMenu()
        {
            CancelGadget();
            CancelInvoke(nameof(ShowClear));
            hud.ShowClear(false);
            SetState(RunState.Menu);
            menu.Show();
        }

        public void StartCampaign() => LoadStage(CampaignIndex);

        public void StartDaily()
        {
            if (DailyUnlocked && !DailyDoneToday) LoadDaily(Today);
        }

        /// <summary>Opens the daily stage for a date (any year; only month and day matter).</summary>
        public void LoadDaily(System.DateTime date)
        {
            int day = DailySchedule.DayIndex(date);
            StageData s = library != null && library.Daily.Count == DailySchedule.Days
                ? library.Daily[day]
                : DailySchedule.Generate(day, library != null ? library.BakeSeed : 1);
            CurrentMode = Mode.Daily;
            DailyDate = date.Date;
            Begin(s);
            hud.SetDaily(DailyDate);
        }

        public void LoadStage(int index)
        {
            CancelInvoke(nameof(ShowClear));
            if (library != null && library.Stages.Count > 0)
            {
                index = ((index % library.Stages.Count) + library.Stages.Count) % library.Stages.Count;
                Stage = library.Stages[index];
            }
            else
            {
                index = Mathf.Max(0, index);
                Stage = StageGenerator.Generate(index, 1000 + index);
            }
            StageIndex = index;
            PlayerPrefs.SetInt(SaveKey, index);
            CurrentMode = Mode.Campaign;
            Begin(Stage);
            hud.SetStage(index, StageCount);
        }

        void Begin(StageData stage)
        {
            CancelGadget();
            CancelInvoke(nameof(ShowClear));
            Stage = stage;
            layout = (Cell[])Stage.Cells.Clone();
            Play = new PlayState(new Board(layout));
            board.Build(Play);
            board.PlayIntroWave();
            hud.ShowClear(false);
            // From the menu: the menu fades out while the header and controls slide in.
            if (menu.Visible) hud.PlayEnter();
            menu.Hide();
            UpdateRewards();
            SetState(RunState.Playing);
            StageLoaded?.Invoke();
        }

        public MoveKind Move(Dir d)
        {
            if (State != RunState.Playing) return MoveKind.Blocked;
            if (refill.Visible || store.Visible || purchasePopup.Visible || settings.Visible || AdService.Showing) return MoveKind.Blocked;
            // Any input outside the grid cancels an aimed gadget instead of moving.
            if (armed != null) { CancelGadget(); return MoveKind.Blocked; }
            int rewardsBefore = Play.RewardsCollected;
            var kind = Play.Move(d);
            board.Refresh(kind);
            UpdateRewards();
            Feedback(kind, Play.RewardsCollected > rewardsBefore);
            if (kind == MoveKind.Finished)
            {
                // Coins: rewards collected (walked or claimed) × the perfect-streak multiplier.
                lastPrevStreak = Wallet.Streak;
                lastPay = Economy.ForClear(Play.RewardsCollected, Play.Board.RewardCount, lastPrevStreak);
                Wallet.Streak = lastPay.NewStreak;
                Wallet.Add(lastPay.Coins);

                if (CurrentMode == Mode.Campaign)
                {
                    Cleared = Mathf.Max(Cleared, StageIndex + 1);
                    GrantUnlockedGadgets();
                    RefreshGadgets();
                }
                else if (DailyDate == Today && !DailyDoneToday)
                {
                    // Only today's daily counts (the debug picker can open other dates).
                    PlayerPrefs.SetInt(DailyStreakKey, DailySchedule.NextStreak(PlayerPrefs.GetInt(DailyDoneKey, 0), PlayerPrefs.GetInt(DailyStreakKey, 0), Today));
                    PlayerPrefs.SetInt(DailyDoneKey, DailySchedule.Stamp(Today));
                    PlayerPrefs.Save();
                }
                SetState(RunState.Cleared);
                // The popup waits for the trail to finish popping in walking order.
                Invoke(nameof(ShowClear), board.PlayFinishCascade() + clearPopupDelay);
            }
            return kind;
        }

        void ShowClear()
        {
            if (State != RunState.Cleared) return;
            hud.ShowClear(true, Play.RewardsCollected, Play.Board.RewardCount, lastPay, lastPrevStreak);
            AudioService.Play(Sound.Clear);
            Haptics.Success();
        }

        /// <summary>Sound and vibration for a move.</summary>
        void Feedback(MoveKind kind, bool gotReward)
        {
            switch (kind)
            {
                case MoveKind.Moved:
                    AudioService.Play(Sound.Step);
                    Haptics.Tick();
                    break;
                case MoveKind.Teleported:
                    AudioService.Play(Sound.Teleport);
                    Haptics.Light();
                    break;
                case MoveKind.Backtracked:
                    AudioService.Play(Sound.Back);
                    Haptics.Tick();
                    break;
                case MoveKind.Blocked:
                    AudioService.Play(Sound.Blocked);
                    Haptics.Medium();
                    break;
                // MoveKind.Finished: silent here; the finish cascade plays the goal chime when it reaches the finish tile.
            }
            if (gotReward) AudioService.Play(Sound.Gem);
        }

        /// <summary>Back to the stage's original layout. Gadget uses already spent are not refunded.</summary>
        public void Restart()
        {
            if (State != RunState.Playing) return;
            CancelGadget();
            layout = (Cell[])Stage.Cells.Clone();
            Play = new PlayState(new Board(layout));
            board.Build(Play);
            board.PlayIntroWave();
            UpdateRewards();
        }

        // ---- Gadgets ----

        public int GadgetUses(GadgetType t) => Wallet.GadgetUses(t);
        public bool GadgetUnlocked(GadgetType t) => Cleared >= Gadgets.UnlockStage(t);

        /// <summary>Each gadget grants its starting uses once, the first time it is unlocked.</summary>
        void GrantUnlockedGadgets()
        {
            for (int i = 0; i < Gadgets.Count; i++)
            {
                var t = (GadgetType)i;
                if (!GadgetUnlocked(t) || PlayerPrefs.GetInt(GadgetGrantedKey + i, 0) == 1) continue;
                PlayerPrefs.SetInt(GadgetGrantedKey + i, 1);
                Wallet.AddGadgetUses(t, Gadgets.StartingUses);
            }
        }

        void RefreshGadgets()
        {
            if (gadgets == null) return;
            var uses = new int[Gadgets.Count];
            var unlocked = new bool[Gadgets.Count];
            for (int i = 0; i < Gadgets.Count; i++)
            {
                uses[i] = GadgetUses((GadgetType)i);
                unlocked[i] = GadgetUnlocked((GadgetType)i);
            }
            gadgets.Refresh(uses, unlocked, armed);
        }

        void PressGadget(GadgetType t)
        {
            if (State != RunState.Playing) return;
            bool wasArmed = armed == t;
            CancelGadget();
            if (wasArmed || !GadgetUnlocked(t)) return;
            // Out of uses: offer a refill (coins or a rewarded ad).
            if (GadgetUses(t) <= 0) { refill.Show(t); return; }
            if (!Gadgets.HasTarget(t, Play)) return;
            armed = t;
            pendingPad = -1;
            // Catcher above the HUD, D-pad and gadget bar; the board above the catcher.
            gadgetCatcher.gameObject.SetActive(true);
            gadgetCatcher.transform.SetAsLastSibling();
            boardSibling = board.Root.GetSiblingIndex();
            board.Root.SetAsLastSibling();
            ShowSelection();
            RefreshGadgets();
        }

        void ShowSelection()
        {
            var t = armed.Value;
            int first = pendingPad;
            board.SetSelection(i => Gadgets.CanUse(t, Play, i, first), first, Gadgets.FreePair(layout));
        }

        /// <summary>Drops the aimed gadget without spending a use.</summary>
        public void CancelGadget()
        {
            if (armed == null) return;
            armed = null;
            pendingPad = -1;
            if (gadgetCatcher != null) gadgetCatcher.gameObject.SetActive(false);
            if (boardSibling >= 0) { board.Root.SetSiblingIndex(boardSibling); boardSibling = -1; }
            board.ClearSelection();
            RefreshGadgets();
        }

        void TapCell(int i)
        {
            if (armed == null || State != RunState.Playing) return;
            var t = armed.Value;
            if (!Gadgets.CanUse(t, Play, i, pendingPad)) return; // darkened cell: inside the grid, so no cancel
            switch (t)
            {
                case GadgetType.Clear:
                    ApplyLayout(Gadgets.ApplyClear(layout, i));
                    board.Punch(i);
                    break;
                case GadgetType.Claim:
                    Play.Claim(i);
                    board.Refresh(MoveKind.Backtracked);
                    board.Punch(i);
                    UpdateRewards();
                    break;
                case GadgetType.Teleport:
                    if (pendingPad < 0) { pendingPad = i; ShowSelection(); return; }
                    int a = pendingPad;
                    ApplyLayout(Gadgets.ApplyPads(layout, a, i));
                    board.Punch(a);
                    board.Punch(i);
                    break;
            }
            // The effect is in place: only now is the use spent.
            AudioService.Play(Sound.Gadget);
            Haptics.Light();
            Wallet.AddGadgetUses(t, -1);
            CancelGadget();
        }

        void ApplyLayout(Cell[] cells)
        {
            layout = cells;
            Play = Play.Rebase(new Board(layout));
            board.Build(Play);
            UpdateRewards();
        }

        public void NextStage()
        {
            CancelInvoke(nameof(ShowClear));
            // TODO(ads): campaign interstitial here, skipped when Wallet.NoAds.
            // A cleared daily continues straight into the campaign, at the stage the player is up to.
            if (CurrentMode == Mode.Daily) LoadStage(CampaignIndex);
            else LoadStage(StageIndex + 1);
        }

        void UpdateRewards() => hud.SetRewards(Play.RewardsCollected, Play.Board.RewardCount);

        void Update()
        {
            var kb = Keyboard.current;
            if (armed != null && kb != null && kb.escapeKey.wasPressedThisFrame) CancelGadget();
        }

        void SetState(RunState s)
        {
            if (s != RunState.Playing) CancelGadget();
            State = s;
            StateChanged?.Invoke(s);
        }
    }
}
