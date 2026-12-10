using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Draws a stage and the current PlayState. Purely visual: all rules live in Core.
    /// Layout lives in the scene (Canvas/…/GameScreen/BoardArea/Board); cells, trail arrows and the token are prefabs.
    /// The Board object is laid out in fixed design units and scaled to fit by FitInParent.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        public const float CellSize = 150f, Gap = 3f, Pad = 12f;
        /// <summary>Inset of the inner square (the Fill) from the cell edge.</summary>
        public const float Inset = 7f;
        public const float InnerSize = CellSize - Inset * 2;
        const float Step = CellSize + Gap;

        [Tooltip("Direct child of the game screen; moved above the gadget catcher while a gadget is aimed.")]
        [SerializeField] RectTransform area;
        [Tooltip("The white board card (flashes on finish).")]
        [SerializeField] Image frame;
        [Tooltip("Parent the cells, arrows and token are spawned into.")]
        [SerializeField] RectTransform cellsParent;
        [Tooltip("Swallows taps in the gaps between cells while a gadget is aimed.")]
        [SerializeField] Image gridCatcher;
        [SerializeField] CellView cellPrefab;
        [SerializeField] Image arrowPrefab;
        [SerializeField] RectTransform tokenPrefab;
        [Tooltip("Draw the player token. Off: the lit path shows where the player is, and a blocked move shakes the current cell.")]
        [SerializeField] bool showToken = false;
        [SerializeField] string startLabel = "START";
        [SerializeField] string finishLabel = "FINISH";
        [Tooltip("Size of block icons (walls, rewards, teleports, goal) relative to the cell.")]
        [SerializeField, Range(0.3f, 1f)] float iconScale = 0.6f;
        [SerializeField, Range(0.3f, 1f)] float rotatorScale = 0.8f;
        [SerializeField, Range(0.1f, 1f)] float emptyMarkScale = 0.3f;
        [Tooltip("START / FINISH label position and scale while the token sits on that cell, so the label stays readable.")]
        [SerializeField] Vector2 labelUnderTokenOffset = new Vector2(0, -52);
        [SerializeField, Range(0.3f, 1f)] float labelUnderTokenScale = 0.55f;
        [Tooltip("Scale of cells an aimed gadget can't be used on.")]
        [SerializeField, Range(0.7f, 1f)] float untargetableScale = 0.9f;
        [Tooltip("Extra size at the peak of the pop on each move (0.04 = 4%).")]
        [SerializeField, Range(0f, 0.3f)] float movePop = 0.04f;
        [Header("Finish cascade")]
        [Tooltip("Total length of the path-order pop on a stage clear, in seconds: grows with the path, clamped to this range.")]
        [SerializeField] Vector2 cascadeDuration = new Vector2(0.75f, 1.5f);
        [Tooltip("Seconds added to the cascade per cell on the path, before clamping.")]
        [SerializeField, Range(0f, 0.2f)] float cascadePerCell = 0.045f;
        [Tooltip("Extra size at the peak of each cell's pop (0.04 = 4%).")]
        [SerializeField, Range(0f, 0.6f)] float cascadePop = 0.04f;
        [Tooltip("How long one cell's pop lasts, in seconds.")]
        [SerializeField, Range(0.1f, 0.6f)] float cascadePopTime = 0.22f;
        [Header("Start wave")]
        [Tooltip("Delay between diagonals as the tiles pop in from top left to bottom right, in seconds.")]
        [SerializeField, Range(0f, 0.15f)] float introStep = 0.045f;
        [Tooltip("How long one tile takes to pop in, in seconds.")]
        [SerializeField, Range(0.1f, 0.6f)] float introPopTime = 0.28f;
        [Tooltip("Volume of the tick played for each diagonal (relative to the cascade tick).")]
        [SerializeField, Range(0f, 1f)] float introVolume = 0.45f;

        CellView[] cells;
        RectTransform token;
        readonly List<Image> arrows = new List<Image>();
        Vector2 tokenTarget;
        float tokenPop, shake, flash;
        Color frameColor;
        Cell[] layout;
        PlayState play;
        Image padPreview;
        bool[] tiled;
        readonly List<int> cascadeCells = new List<int>();
        float cascadeStart, cascadeStep;
        int cascadeNext;
        float introStart;
        int introNextDiagonal = int.MaxValue;

        public RectTransform Root => area;
        /// <summary>Called with the cell index when a cell is tapped while a gadget selection is shown.</summary>
        public event System.Action<int> CellTapped;

        public static Vector2 PosOf(int i)
        {
            int x = i % Board.W, y = i / Board.W;
            return new Vector2((x - (Board.W - 1) / 2f) * Step, ((Board.H - 1) / 2f - y) * Step);
        }

        public static Vector2 FrameSize => new Vector2(Board.W * Step - Gap + Pad * 2, Board.H * Step - Gap + Pad * 2);

        void Awake()
        {
            if (frame != null) frameColor = frame.color;
            if (gridCatcher != null) gridCatcher.raycastTarget = false;
        }

        public void Build(PlayState p)
        {
            play = p;
            layout = p.Board.Cells;
            var s = p.Board;
            for (int i = cellsParent.childCount - 1; i >= 0; i--) Destroy(cellsParent.GetChild(i).gameObject);
            arrows.Clear();
            padPreview = null;
            cascadeCells.Clear();
            // A rebuild mid-wave (a gadget used right at the start) keeps the wave going on the new cells.
            bool waveRunning = cells != null && introNextDiagonal != int.MaxValue
                && Time.unscaledTime < introStart + (Board.W + Board.H - 2) * introStep + introPopTime;
            var theme = Palette.Theme;

            cells = new CellView[Board.N];
            tiled = new bool[Board.N];
            for (int i = 0; i < Board.N; i++)
            {
                var c = s.Cells[i];
                var v = Instantiate(cellPrefab, cellsParent);
                v.name = "Cell" + i;
                v.Rt.anchoredPosition = PosOf(i);
                v.Rt.sizeDelta = Vector2.one * CellSize;
                Sprite icon = null;
                float iconSize = CellSize * iconScale;
                switch (c.Type)
                {
                    case CellType.Wall: icon = theme.wallIconSprite; break;
                    case CellType.Reward: icon = theme.rewardIconSprite; break;
                    case CellType.Rotator: icon = theme.rotatorIcon; iconSize = CellSize * rotatorScale; break;
                    case CellType.Teleport: icon = theme.teleportIcon; break;
                    case CellType.Finish: icon = theme.finishIcon; break;
                    case CellType.Empty: icon = theme.emptyIcon; iconSize = CellSize * emptyMarkScale; break;
                    case CellType.Directional:
                        icon = c.Shape == PipeShape.Straight ? theme.pipeStraight : theme.pipeCorner;
                        iconSize = InnerSize; // pipes run edge to edge of the inner square
                        break;
                }
                // Whole-cell tile art replaces the drawn square and icon where the theme has it.
                bool label = c.Type == CellType.Start || c.Type == CellType.Finish;
                if (label && theme.plainTile != null) { icon = theme.plainTile; iconSize = CellSize; tiled[i] = true; }
                else if (TileFor(c, out var tile)) { icon = tile.unlit; iconSize = CellSize; tiled[i] = true; }
                if (tiled[i] && v.Fill != null) v.Fill.gameObject.SetActive(false);
                if (v.Icon != null)
                {
                    v.Icon.gameObject.SetActive(icon != null);
                    v.Icon.sprite = icon;
                    v.Icon.rectTransform.sizeDelta = Vector2.one * iconSize;
                }
                if (v.Label != null)
                {
                    v.Label.gameObject.SetActive(label);
                    v.Label.text = c.Type == CellType.Start ? startLabel : finishLabel;
                }
                if (c.Type == CellType.Directional && v.Icon != null)
                {
                    v.Angle = v.TargetAngle = PipeAngle(i);
                    v.Icon.rectTransform.localEulerAngles = new Vector3(0, 0, v.Angle);
                }
                if (v.Dim != null) v.Dim.gameObject.SetActive(false);
                if (v.Target != null) v.Target.gameObject.SetActive(false);
                v.Scale = v.BaseScale = 1f;
                int index = i;
                var tap = v.Edge.GetComponent<CellTap>();
                if (tap == null) tap = v.Edge.gameObject.AddComponent<CellTap>();
                tap.OnTap = () => CellTapped?.Invoke(index);
                v.Edge.raycastTarget = false;
                cells[i] = v;
            }

            token = Instantiate(tokenPrefab, cellsParent);
            token.name = "Token";
            token.gameObject.SetActive(showToken);
            token.anchoredPosition = PosOf(p.Position);
            tokenTarget = token.anchoredPosition;
            Refresh(MoveKind.Moved, snap: true);
            if (waveRunning) SetIntroDelays(); else introNextDiagonal = int.MaxValue;
        }

        /// <summary>
        /// Shows a gadget selection: cells that can't be picked are dimmed, and the grid takes taps.
        /// pendingPad (with pendingPair) previews the first pad of a teleport pair.
        /// </summary>
        public void SetSelection(System.Func<int, bool> selectable, int pendingPad = -1, int pendingPair = 0)
        {
            if (cells == null) return;
            gridCatcher.raycastTarget = true;
            for (int i = 0; i < cells.Length; i++)
            {
                bool ok = selectable(i);
                bool dim = !ok && i != pendingPad;
                cells[i].Dim.gameObject.SetActive(dim);
                cells[i].Dim.color = Palette.Theme.untargetableDim;
                if (cells[i].Target != null) cells[i].Target.gameObject.SetActive(ok && i != pendingPad);
                cells[i].BaseScale = dim ? untargetableScale : 1f;
                cells[i].Edge.raycastTarget = true;
            }
            if (padPreview != null) { Destroy(padPreview.gameObject); padPreview = null; }
            if (pendingPad >= 0)
            {
                var go = new GameObject("PadPreview", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(cells[pendingPad].Rt, false);
                padPreview = go.GetComponent<Image>();
                padPreview.raycastTarget = false;
                if (TeleportTile(pendingPair, out var tile))
                {
                    padPreview.sprite = tile.unlit;
                    padPreview.color = new Color(1, 1, 1, 0.9f);
                    padPreview.rectTransform.sizeDelta = Vector2.one * CellSize;
                }
                else
                {
                    padPreview.sprite = Palette.Theme.teleportIcon;
                    padPreview.color = Palette.Teleport(pendingPair);
                    padPreview.rectTransform.sizeDelta = Vector2.one * CellSize * iconScale;
                }
                Pop(cells[pendingPad]);
            }
        }

        public void ClearSelection()
        {
            if (cells == null) return;
            gridCatcher.raycastTarget = false;
            foreach (var v in cells)
            {
                v.Dim.gameObject.SetActive(false);
                if (v.Target != null) v.Target.gameObject.SetActive(false);
                v.BaseScale = 1f;
                v.Edge.raycastTarget = false;
            }
            if (padPreview != null) { Destroy(padPreview.gameObject); padPreview = null; }
        }

        /// <summary>A short bounce on a cell (gadget feedback).</summary>
        public void Punch(int cell)
        {
            if (cells != null && cell >= 0 && cell < cells.Length) Pop(cells[cell]);
        }

        void Pop(CellView v) => Pop(v, movePop, 0.2f);

        static void Pop(CellView v, float amp, float time)
        {
            v.Punch = 1f;
            v.PunchAmp = amp;
            v.PunchSpeed = 1f / time;
        }

        /// <summary>Stage start: the tiles pop in diagonal by diagonal, from top left to bottom right.</summary>
        public void PlayIntroWave()
        {
            if (cells == null) return;
            introStart = Time.unscaledTime;
            introNextDiagonal = 0;
            SetIntroDelays();
        }

        /// <summary>Hands every cell's scale to the start wave (timed from introStart); Update pops each in on its diagonal.</summary>
        void SetIntroDelays()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                float delay = (i % Board.W + i / Board.W) * introStep;
                float t = (Time.unscaledTime - introStart - delay) / introPopTime;
                if (t >= 1f) continue; // already popped in (rebuild mid-wave): stays at full size
                cells[i].IntroDelay = delay;
                cells[i].Rt.localScale = Vector3.one * (t <= 0f ? 0f : EaseOutBack(t));
            }
        }

        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>
        /// Pops every cell of the trail in the order the player walked it (stage clear).
        /// Returns the cascade's total length in seconds, so the caller can wait for it.
        /// </summary>
        public float PlayFinishCascade()
        {
            cascadeCells.Clear();
            if (cells == null || play == null) return 0f;
            foreach (var s in play.Steps) cascadeCells.Add(s.Cell);
            int n = cascadeCells.Count;
            float total = Mathf.Clamp(n * cascadePerCell + cascadePopTime, cascadeDuration.x, cascadeDuration.y);
            cascadeStep = n > 1 ? (total - cascadePopTime) / (n - 1) : 0f;
            cascadeStart = Time.unscaledTime;
            cascadeNext = 0;
            return total;
        }

        /// <summary>Re-reads the PlayState and updates every cell.</summary>
        public void Refresh(MoveKind lastMove, bool snap = false)
        {
            if (play == null) return;
            for (int i = 0; i < Board.N; i++) Style(i);

            // Trail arrows between consecutive steps (not across teleports).
            var steps = play.Steps;
            int needed = 0;
            for (int k = 1; k < steps.Count; k++)
            {
                if (steps[k].Teleport) continue;
                var img = Arrow(needed++);
                int from = steps[k - 1].Cell, d = steps[k].Dir;
                img.rectTransform.anchoredPosition = PosOf(from) + new Vector2(DirUtil.Dx[d], -DirUtil.Dy[d]) * (Step / 2f);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, -90f * d);
                img.gameObject.SetActive(true);
            }
            for (int k = needed; k < arrows.Count; k++) arrows[k].gameObject.SetActive(false);
            token.SetAsLastSibling();

            tokenTarget = PosOf(play.Position);
            if (snap || lastMove == MoveKind.Teleported) token.anchoredPosition = tokenTarget;
            if (lastMove == MoveKind.Teleported) tokenPop = 1f;
            if (lastMove == MoveKind.Blocked) shake = 1f;
            if (lastMove == MoveKind.Moved || lastMove == MoveKind.Teleported || lastMove == MoveKind.Finished)
                Pop(cells[play.Position]);
            if (lastMove == MoveKind.Finished) flash = 1f;
        }

        Image Arrow(int index)
        {
            while (arrows.Count <= index)
            {
                var a = Instantiate(arrowPrefab, cellsParent);
                a.name = "Arrow";
                a.color = Palette.TrailArrow;
                arrows.Add(a);
            }
            return arrows[index];
        }

        float PipeAngle(int i) => -90f * play.EffectiveOrientation(i) + (tiled[i] ? Palette.Theme.pipeTileRotation : 0f);

        static bool TeleportTile(int pair, out UITheme.CellTile tile)
        {
            var t = Palette.Theme.teleportTiles;
            tile = default;
            if (t == null || t.Length == 0) return false;
            tile = t[((pair % t.Length) + t.Length) % t.Length];
            return tile.Valid;
        }

        static bool TileFor(Cell c, out UITheme.CellTile tile)
        {
            var t = Palette.Theme;
            switch (c.Type)
            {
                case CellType.Empty: tile = t.emptyTile; break;
                case CellType.Wall: tile = t.wallTile; break;
                case CellType.Reward: tile = t.rewardTile; break;
                case CellType.Rotator: tile = t.rotatorTile; break;
                case CellType.Directional: tile = c.Shape == PipeShape.Straight ? t.pipeStraightTile : t.pipeCornerTile; break;
                case CellType.Teleport: return TeleportTile(c.Pair, out tile);
                default: tile = default; break;
            }
            return tile.Valid;
        }

        /// <summary>Tile cells: swap the lit/unlit art (start and finish: tint the plain tile and label).</summary>
        void StyleTile(int i, bool lit)
        {
            var c = layout[i];
            var v = cells[i];
            var theme = Palette.Theme;
            v.Edge.color = Color.clear; // still takes taps while a gadget is aimed
            Color tint = Color.white, text = Color.white;
            if (c.Type == CellType.Start) { tint = theme.startTile; text = theme.startText; }
            else if (c.Type == CellType.Finish)
            {
                tint = lit ? theme.finishLitTile : theme.finishTile;
                text = lit ? theme.finishLitText : theme.finishText;
            }
            else if (TileFor(c, out var tile) && v.Icon != null) v.Icon.sprite = tile.Get(lit);
            if (c.Type == CellType.Directional) v.TargetAngle = PipeAngle(i);
            if (v.Icon != null) v.Icon.color = tint;
            if (v.Label != null) v.Label.color = text;
        }

        void Style(int i)
        {
            var c = layout[i];
            var v = cells[i];
            bool lit = play.IsVisited(i) || play.IsClaimed(i);
            if (tiled[i]) { StyleTile(i, lit); return; }
            Color bg = lit ? Palette.CellLit : Palette.CellIdle;
            Color edge = lit ? Palette.CellLitEdge : Palette.CellIdleEdge;
            Color icon = lit ? Palette.IconLit : Palette.IconIdle;
            switch (c.Type)
            {
                case CellType.Empty: icon = lit ? Palette.IconLit : Palette.EmptyMark; break;
                case CellType.Wall: bg = Palette.Wall; edge = Palette.WallEdge; icon = Palette.WallIcon; break;
                case CellType.Start: bg = Palette.Start; edge = Palette.FinishLit; break;
                case CellType.Finish: bg = lit ? Palette.FinishLit : Palette.FinishIdle; edge = Palette.FinishLit; icon = lit ? Color.white : Palette.FinishLit; break;
                case CellType.Reward:
                    bg = lit ? Palette.RewardLit : Palette.RewardIdle;
                    edge = lit ? Palette.RewardIcon : Palette.RewardLit;
                    icon = lit ? Color.white : Palette.RewardIcon;
                    break;
                case CellType.Teleport:
                    icon = Palette.Teleport(c.Pair);
                    if (lit) { icon = Color.white; bg = Palette.Teleport(c.Pair); edge = Color.Lerp(bg, Color.black, 0.12f); }
                    else edge = Color.Lerp(Palette.CellIdleEdge, icon, 0.5f);
                    break;
                case CellType.Directional: v.TargetAngle = PipeAngle(i); break;
            }
            v.Fill.color = bg;
            v.Edge.color = edge;
            if (v.Icon != null) v.Icon.color = icon;
        }

        void Update()
        {
            if (cells == null) return;
            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-22f * dt);

            // Token glide, pop and blocked shake.
            var pos = Vector2.Lerp(token.anchoredPosition, tokenTarget, k);
            token.anchoredPosition = pos;
            tokenPop = Mathf.MoveTowards(tokenPop, 0, dt * 4f);
            shake = Mathf.MoveTowards(shake, 0, dt * 5f);
            float s = 1f + 0.5f * Mathf.Sin(tokenPop * Mathf.PI);
            token.localScale = Vector3.one * s;
            var shakeOffset = new Vector2(Mathf.Sin(shake * 40f) * 10f * shake, 0);
            if (shake > 0) token.anchoredPosition = tokenTarget + shakeOffset;
            if (!showToken) cells[play.Position].Rt.anchoredPosition = PosOf(play.Position) + shakeOffset;

            // Finish cascade: pop the trail cells one after another, in walking order.
            while (cascadeNext < cascadeCells.Count && Time.unscaledTime >= cascadeStart + cascadeNext * cascadeStep)
            {
                bool finish = cascadeNext == cascadeCells.Count - 1;
                // Ticks along the path; the goal chime lands on the finish tile.
                AudioService.Play(finish ? Sound.Goal : Sound.Pop);
                if (finish) Haptics.Light(); else Haptics.Tick();
                Pop(cells[cascadeCells[cascadeNext++]], cascadePop, cascadePopTime);
            }

            // Start wave: one quiet tick as each diagonal begins to pop in.
            const int Diagonals = Board.W + Board.H - 1;
            while (introNextDiagonal < Diagonals && Time.unscaledTime >= introStart + introNextDiagonal * introStep)
            {
                AudioService.Play(Sound.Pop, 1f, introVolume);
                introNextDiagonal++;
            }

            // Targets pulse while a gadget is aimed.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < cells.Length; i++)
            {
                var v = cells[i];
                bool scaling = v.Punch > 0 || !Mathf.Approximately(v.Scale, v.BaseScale);
                if (v.Punch > 0) v.Punch = Mathf.MoveTowards(v.Punch, 0, dt * v.PunchSpeed);
                if (v.IntroDelay >= 0f)
                {
                    // Start wave owns the scale until this cell has popped in.
                    float t = (Time.unscaledTime - introStart - v.IntroDelay) / introPopTime;
                    if (t >= 1f) { v.IntroDelay = -1f; v.Rt.localScale = Vector3.one * v.Scale; }
                    else v.Rt.localScale = Vector3.one * (t <= 0f ? 0f : EaseOutBack(t));
                }
                else if (scaling)
                {
                    v.Scale = Mathf.MoveTowards(v.Scale, v.BaseScale, dt * 1.5f);
                    v.Rt.localScale = Vector3.one * (v.Scale * (1f + v.PunchAmp * Mathf.Sin(v.Punch * Mathf.PI)));
                }
                if (v.Target != null && v.Target.gameObject.activeSelf)
                {
                    var c = Palette.Target;
                    v.Target.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.55f, 1f, pulse));
                    v.Target.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.98f, 1.06f, pulse);
                }
                if (v.Label != null && v.Label.gameObject.activeSelf)
                {
                    bool under = showToken && play.Position == i;
                    var lr = v.Label.rectTransform;
                    lr.anchoredPosition = Vector2.Lerp(lr.anchoredPosition, under ? labelUnderTokenOffset : Vector2.zero, k);
                    lr.localScale = Vector3.one * Mathf.Lerp(lr.localScale.x, under ? labelUnderTokenScale : 1f, k);
                }
                if (v.Icon != null && !Mathf.Approximately(v.Angle, v.TargetAngle))
                {
                    v.Angle = Mathf.MoveTowardsAngle(v.Angle, v.TargetAngle, 540f * dt);
                    v.Icon.rectTransform.localEulerAngles = new Vector3(0, 0, v.Angle);
                }
            }

            if (flash > 0 && frame != null)
            {
                flash = Mathf.MoveTowards(flash, 0, dt * 1.5f);
                frame.color = Color.Lerp(frameColor, Palette.FinishLit, flash * 0.5f);
            }
        }
    }
}
