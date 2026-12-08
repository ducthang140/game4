using System.Collections.Generic;

namespace GridPuzzle
{
    /// <summary>
    /// Gameplay state: the trail is a stack of steps. Backtracking = pressing the direction opposite
    /// to the last forward move. A teleport arrival cannot be backtracked directly; stepping off it
    /// and backtracking onto it returns the player to the cell before the entered pad.
    /// </summary>
    public sealed class PlayState
    {
        public struct Step
        {
            public int Cell;       // where the player stands after this step
            public int Dir;        // direction pressed for this step (-1 for the start)
            public int Rot;        // rotation count after this step
            public int Entry;      // side of Cell entered through (-1 none)
            public bool Teleport;  // this step was a teleport (Cell is the arrival pad)
            public int PadA;       // entered pad when Teleport
        }

        public readonly Board Board;
        readonly List<Step> steps = new List<Step>();
        readonly int[] stepOfCell = new int[Board.N]; // index into steps of the step that visited a cell, -1 if unvisited

        public long Visited { get; private set; }
        /// <summary>Reward cells collected with the Claim gadget (not on the trail).</summary>
        public long Claimed { get; private set; }
        public bool IsFinished { get; private set; }

        public PlayState(Board board)
        {
            Board = board;
            Reset();
        }

        public void Reset()
        {
            steps.Clear();
            for (int i = 0; i < stepOfCell.Length; i++) stepOfCell[i] = -1;
            IsFinished = false;
            Claimed = 0;
            steps.Add(new Step { Cell = Board.Start, Dir = -1, Rot = 0, Entry = -1 });
            stepOfCell[Board.Start] = 0;
            Visited = 1L << Board.Start;
        }

        public IReadOnlyList<Step> Steps => steps;
        public Step Top => steps[steps.Count - 1];
        public int Position => Top.Cell;
        public int Rotations => Top.Rot;
        public int RewardsCollected => Rules.PopCount((Visited | Claimed) & Board.RewardMask);
        public bool IsVisited(int cell) => (Visited & (1L << cell)) != 0;
        public bool IsClaimed(int cell) => (Claimed & (1L << cell)) != 0;

        /// <summary>Collects a reward cell without walking to it.</summary>
        public void Claim(int cell)
        {
            if (Board.Cells[cell].Type == CellType.Reward) Claimed |= 1L << cell;
        }

        /// <summary>
        /// The same trail and claims on a changed layout. Only valid when the change touched no trail cell,
        /// which the gadget rules guarantee (paired pads are always visited together).
        /// </summary>
        public PlayState Rebase(Board newBoard)
        {
            var p = new PlayState(newBoard);
            for (int k = 1; k < steps.Count; k++) p.Advance(steps[k].Dir);
            p.Claimed = Claimed & newBoard.RewardMask;
            return p;
        }

        /// <summary>Orientation as currently shown: visited pipes keep the orientation they were traversed with.</summary>
        public int EffectiveOrientation(int cell)
        {
            int s = stepOfCell[cell];
            int rot = s >= 0 ? steps[s].Rot : Rotations;
            return (Board.Cells[cell].Orientation + rot) & 3;
        }

        /// <summary>The step index where a cell was visited (-1 if not on the trail).</summary>
        public int StepIndexOf(int cell) => stepOfCell[cell];

        public MoveKind Move(Dir d) => Move((int)d);

        public MoveKind Move(int dir)
        {
            if (IsFinished) return MoveKind.Blocked;
            var top = Top;

            // Backtrack?
            if (steps.Count > 1 && !top.Teleport && dir == DirUtil.Opposite(top.Dir))
            {
                Pop();
                // Backtracked onto a teleport arrival pad: undo the teleport too.
                if (steps.Count > 1 && Top.Teleport) Pop();
                return MoveKind.Backtracked;
            }

            return Advance(dir);
        }

        MoveKind Advance(int dir)
        {
            var top = Top;
            var f = Rules.TryForward(Board, top.Cell, top.Entry, top.Rot, Visited, dir);
            if (!f.Ok) return MoveKind.Blocked;

            if (f.Teleported) stepOfCell[f.PadA] = steps.Count;
            stepOfCell[f.NewPos] = steps.Count;
            steps.Add(new Step { Cell = f.NewPos, Dir = dir, Rot = f.NewRot, Entry = f.NewEntry, Teleport = f.Teleported, PadA = f.PadA });
            Visited = f.NewVisited;
            if (f.Finished) { IsFinished = true; return MoveKind.Finished; }
            return f.Teleported ? MoveKind.Teleported : MoveKind.Moved;
        }

        void Pop()
        {
            var s = steps[steps.Count - 1];
            steps.RemoveAt(steps.Count - 1);
            stepOfCell[s.Cell] = -1;
            Visited &= ~(1L << s.Cell);
            if (s.Teleport)
            {
                stepOfCell[s.PadA] = -1;
                Visited &= ~(1L << s.PadA);
            }
        }
    }
}
