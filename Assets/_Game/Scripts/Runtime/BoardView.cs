using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Draws a stage and the current PlayState. Purely visual: all rules live in Core.</summary>
    public class BoardView : MonoBehaviour
    {
        public const float CellSize = 150f, Gap = 10f, Pad = 24f;
        const float Step = CellSize + Gap;

        class CellView
        {
            public RectTransform Rt;
            public Image Bg, Edge, Icon, Dim;
            public Text Label;
            public float Angle, TargetAngle;
            public float Punch;
        }

        RectTransform root;
        Image frame;
        CellView[] cells;
        RectTransform token;
        Image tokenRing;
        readonly List<Image> arrows = new List<Image>();
        Vector2 tokenTarget;
        float tokenPop, shake, flash;
        Cell[] layout;
        PlayState play;
        Image gridCatcher, padPreview;

        public RectTransform Root => root;
        /// <summary>Called with the cell index when a cell is tapped while a gadget selection is shown.</summary>
        public event System.Action<int> CellTapped;

        public static Vector2 PosOf(int i)
        {
            int x = i % Board.W, y = i / Board.W;
            return new Vector2((x - (Board.W - 1) / 2f) * Step, ((Board.H - 1) / 2f - y) * Step);
        }

        public static Vector2 FrameSize => new Vector2(Board.W * Step - Gap + Pad * 2, Board.H * Step - Gap + Pad * 2);

        public void Init(RectTransform parent, Vector2 anchoredPos)
        {
            frame = UIKit.Image("Board", parent, SpriteFactory.Panel, Palette.Frame, FrameSize, anchoredPos);
            frame.raycastTarget = false;
            var edge = frame.gameObject.AddComponent<Outline>();
            edge.effectColor = Palette.FrameEdge;
            edge.effectDistance = new Vector2(4, -4);
            root = frame.rectTransform;
        }

        public void Build(PlayState p)
        {
            play = p;
            layout = p.Board.Cells;
            var s = p.Board;
            for (int i = root.childCount - 1; i >= 0; i--) Destroy(root.GetChild(i).gameObject);
            arrows.Clear();

            // Swallows taps in the gaps between cells while selecting, so they don't cancel the gadget.
            gridCatcher = UIKit.Image("GridCatcher", root, null, Color.clear, FrameSize - Vector2.one * Pad * 2);
            gridCatcher.raycastTarget = false;

            cells = new CellView[Board.N];
            for (int i = 0; i < Board.N; i++)
            {
                var c = s.Cells[i];
                var v = new CellView();
                v.Edge = UIKit.Image("Cell" + i, root, SpriteFactory.RoundedSquare, Palette.CellIdleEdge, Vector2.one * CellSize, PosOf(i));
                v.Rt = v.Edge.rectTransform;
                v.Bg = UIKit.Image("Fill", v.Rt, SpriteFactory.RoundedSquare, Palette.CellIdle, Vector2.one * (CellSize - 8));
                Sprite icon = null;
                float iconSize = CellSize * 0.62f;
                switch (c.Type)
                {
                    case CellType.Wall: icon = SpriteFactory.Cross; break;
                    case CellType.Reward: icon = SpriteFactory.Diamond; break;
                    case CellType.Rotator: icon = SpriteFactory.RotateArrow; break;
                    case CellType.Teleport: icon = SpriteFactory.Ring; break;
                    case CellType.Finish: icon = SpriteFactory.Target; break;
                    case CellType.Directional:
                        icon = c.Shape == PipeShape.Straight ? SpriteFactory.PipeStraight : SpriteFactory.PipeCorner;
                        iconSize = CellSize - 8; // pipes reach the cell edges
                        break;
                }
                if (icon != null) v.Icon = UIKit.Image("Icon", v.Rt, icon, Palette.IconIdle, Vector2.one * iconSize);
                if (c.Type == CellType.Start)
                    v.Label = UIKit.Text("Label", v.Rt, "START", 34, Palette.Page, new Vector2(CellSize, 60));
                if (c.Type == CellType.Directional)
                {
                    v.Angle = v.TargetAngle = -90f * p.EffectiveOrientation(i);
                    v.Icon.rectTransform.localEulerAngles = new Vector3(0, 0, v.Angle);
                }
                v.Dim = UIKit.Image("Dim", v.Rt, SpriteFactory.RoundedSquare, Palette.Dim, Vector2.one * CellSize);
                v.Dim.gameObject.SetActive(false);
                int index = i;
                v.Edge.gameObject.AddComponent<CellTap>().OnTap = () => CellTapped?.Invoke(index);
                v.Edge.raycastTarget = false;
                cells[i] = v;
            }

            token = UIKit.Rect("Token", root, new Vector2(0.5f, 0.5f), PosOf(p.Position), Vector2.one * 64).GetComponent<RectTransform>();
            tokenRing = UIKit.Image("Ring", token, SpriteFactory.Circle, Palette.TokenRing, Vector2.one * 64);
            UIKit.Image("Dot", token, SpriteFactory.Circle, Palette.Token, Vector2.one * 40);
            tokenTarget = token.anchoredPosition;
            padPreview = null;
            Refresh(MoveKind.Moved, snap: true);
        }

        /// <summary>
        /// Shows a gadget selection: cells that can't be picked are darkened, and the grid takes taps.
        /// pendingPad (with pendingPair) previews the first pad of a teleport pair.
        /// </summary>
        public void SetSelection(System.Func<int, bool> selectable, int pendingPad = -1, int pendingPair = 0)
        {
            if (cells == null) return;
            gridCatcher.raycastTarget = true;
            for (int i = 0; i < cells.Length; i++)
            {
                bool ok = selectable(i);
                cells[i].Dim.gameObject.SetActive(!ok && i != pendingPad);
                cells[i].Edge.raycastTarget = true;
            }
            if (padPreview != null) { Destroy(padPreview.gameObject); padPreview = null; }
            if (pendingPad >= 0)
            {
                padPreview = UIKit.Image("PadPreview", cells[pendingPad].Rt, SpriteFactory.Ring, Palette.Teleport(pendingPair), Vector2.one * CellSize * 0.62f);
                cells[pendingPad].Punch = 1f;
            }
        }

        public void ClearSelection()
        {
            if (cells == null) return;
            gridCatcher.raycastTarget = false;
            foreach (var v in cells)
            {
                v.Dim.gameObject.SetActive(false);
                v.Edge.raycastTarget = false;
            }
            if (padPreview != null) { Destroy(padPreview.gameObject); padPreview = null; }
        }

        /// <summary>A short bounce on a cell (gadget feedback).</summary>
        public void Punch(int cell)
        {
            if (cells != null && cell >= 0 && cell < cells.Length) cells[cell].Punch = 1f;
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
                cells[play.Position].Punch = 1f;
            if (lastMove == MoveKind.Finished) flash = 1f;
        }

        Image Arrow(int index)
        {
            while (arrows.Count <= index)
            {
                var a = UIKit.Image("Arrow", root, SpriteFactory.Triangle, Palette.TrailArrow, new Vector2(26, 22));
                arrows.Add(a);
            }
            return arrows[index];
        }

        void Style(int i)
        {
            var c = layout[i];
            var v = cells[i];
            bool lit = play.IsVisited(i) || play.IsClaimed(i);
            Color bg = lit ? Palette.CellLit : Palette.CellIdle;
            Color edge = lit ? Palette.CellLitEdge : Palette.CellIdleEdge;
            Color icon = lit ? Palette.IconLit : Palette.IconIdle;
            switch (c.Type)
            {
                case CellType.Wall: bg = Palette.Wall; edge = Palette.Wall; icon = Palette.WallIcon; break;
                case CellType.Start: bg = Palette.Start; edge = Palette.FinishLit; break;
                case CellType.Finish: bg = lit ? Palette.FinishLit : Palette.FinishIdle; edge = Palette.FinishLit; icon = Color.white; break;
                case CellType.Reward:
                    bg = lit ? Palette.RewardLit : Palette.RewardIdle;
                    edge = lit ? Palette.RewardIcon : Palette.RewardLit;
                    icon = lit ? Color.white : Palette.RewardIcon;
                    break;
                case CellType.Teleport: icon = Palette.Teleport(c.Pair); edge = lit ? Palette.CellLitEdge : Color.Lerp(Palette.CellIdleEdge, icon, 0.5f); break;
                case CellType.Directional: v.TargetAngle = -90f * play.EffectiveOrientation(i); break;
            }
            v.Bg.color = bg;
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
            if (shake > 0) token.anchoredPosition = tokenTarget + new Vector2(Mathf.Sin(shake * 40f) * 10f * shake, 0);

            for (int i = 0; i < cells.Length; i++)
            {
                var v = cells[i];
                if (v.Punch > 0)
                {
                    v.Punch = Mathf.MoveTowards(v.Punch, 0, dt * 5f);
                    v.Rt.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(v.Punch * Mathf.PI));
                }
                if (v.Icon != null && !Mathf.Approximately(v.Angle, v.TargetAngle))
                {
                    v.Angle = Mathf.MoveTowardsAngle(v.Angle, v.TargetAngle, 540f * dt);
                    v.Icon.rectTransform.localEulerAngles = new Vector3(0, 0, v.Angle);
                }
            }

            if (flash > 0)
            {
                flash = Mathf.MoveTowards(flash, 0, dt * 1.5f);
                frame.color = Color.Lerp(Palette.Frame, Palette.FinishLit, flash * 0.5f);
            }
        }
    }

    /// <summary>Forwards a pointer click on a cell to the board.</summary>
    public class CellTap : MonoBehaviour, IPointerClickHandler
    {
        public System.Action OnTap;
        public void OnPointerClick(PointerEventData e) => OnTap?.Invoke();
    }
}
