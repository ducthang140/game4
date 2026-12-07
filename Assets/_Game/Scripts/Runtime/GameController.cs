using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// The single owner of run state: Playing → Cleared → next stage. Builds its UI at startup,
    /// so the scene only needs a camera and this component.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        public enum RunState { Playing, Cleared }

        public const string SaveKey = "gridpuzzle.stage";

        [SerializeField] StageLibrary library;

        public RunState State { get; private set; }
        public int StageIndex { get; private set; }
        public int StageCount => library != null && library.Stages.Count > 0 ? library.Stages.Count : int.MaxValue;
        public StageData Stage { get; private set; }
        public PlayState Play { get; private set; }

        public event System.Action<RunState> StateChanged;
        public event System.Action StageLoaded;

        BoardView board;
        HudView hud;
        ControlsView controls;

        void Awake()
        {
            Application.targetFrameRate = 60;
            if (library == null) library = Resources.Load<StageLibrary>("StageLibrary");
            if (library == null || library.Stages.Count == 0)
                Debug.LogWarning("No baked StageLibrary found; generating stages at runtime. Use Tools > Grid Puzzle > Stage Baker.");
            BuildUI();
            LoadStage(PlayerPrefs.GetInt(SaveKey, 0));
        }

        void BuildUI()
        {
            var cam = Camera.main;
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Page; }

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = UIKit.Stretch("Background", canvasGo.transform).gameObject.AddComponent<Image>();
            bg.color = Palette.Page;
            bg.raycastTarget = false;

            var safe = UIKit.Stretch("SafeArea", canvasGo.transform);
            safe.gameObject.AddComponent<SafeArea>();

            board = gameObject.AddComponent<BoardView>();
            board.Init(safe, new Vector2(0, 150));

            hud = gameObject.AddComponent<HudView>();
            hud.Init(safe, Restart, NextStage);

            controls = gameObject.AddComponent<ControlsView>();
            controls.Init(safe, d => Move(d), () => { if (State == RunState.Cleared) NextStage(); });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Testing only: stage select. Compiled out of release builds.
            gameObject.AddComponent<DebugStagePicker>().Init(safe, this);
#endif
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
            Play = new PlayState(new Board(Stage));
            board.Build(Stage, Play);
            hud.SetStage(index, StageCount);
            hud.ShowClear(false);
            UpdateRewards();
            SetState(RunState.Playing);
            StageLoaded?.Invoke();
        }

        public MoveKind Move(Dir d)
        {
            if (State != RunState.Playing) return MoveKind.Blocked;
            var kind = Play.Move(d);
            board.Refresh(kind);
            UpdateRewards();
            if (kind == MoveKind.Finished)
            {
                SetState(RunState.Cleared);
                Invoke(nameof(ShowClear), 0.45f);
            }
            return kind;
        }

        void ShowClear()
        {
            if (State == RunState.Cleared) hud.ShowClear(true, Play.RewardsCollected, Play.Board.RewardCount);
        }

        public void Restart()
        {
            if (State != RunState.Playing) return;
            Play.Reset();
            board.Refresh(MoveKind.Moved, snap: true);
            UpdateRewards();
        }

        public void NextStage()
        {
            CancelInvoke(nameof(ShowClear));
            LoadStage(StageIndex + 1);
        }

        void UpdateRewards() => hud.SetRewards(Play.RewardsCollected, Play.Board.RewardCount);

        void SetState(RunState s)
        {
            State = s;
            StateChanged?.Invoke(s);
        }
    }
}
