namespace GridPuzzle
{
    /// <summary>Checks a finished stage against the design rules. Returns null when valid, else the reason.</summary>
    public static class StageValidator
    {
        public static string Validate(StageData s)
        {
            if (s.Cells == null || s.Cells.Length != Board.N) return "bad cell array";
            if (s.CountOf(CellType.Start) != 1 || s.CountOf(CellType.Finish) != 1) return "needs one start and one finish";

            int rewards = s.CountOf(CellType.Reward);
            if (rewards < 3 || rewards > 6) return $"rewards {rewards} not in 3..6";

            int empty = s.CountOf(CellType.Empty);
            if (empty < StageRecipe.MinEmpty || empty > StageRecipe.MaxEmpty)
                return $"{empty} empty cells, wanted {StageRecipe.MinEmpty}..{StageRecipe.MaxEmpty}";

            int pipes = s.CountOf(CellType.Directional), rots = s.CountOf(CellType.Rotator), pads = s.CountOf(CellType.Teleport);
            var present = (pipes > 0 ? MechanicSet.Dir : 0) | (rots > 0 ? MechanicSet.Rot : 0) | (pads > 0 ? MechanicSet.Tel : 0);
            if (present == MechanicSet.None) return "no special mechanics";
            if (rots > 0 && pipes == 0) return "rotators without directional cells";
            if (s.Set != 0 && (int)present != s.Set) return $"mechanics {present} but stage wants {(MechanicSet)s.Set}";
            if (pads % 2 != 0) return "unpaired teleport";

            var board = new Board(s.Cells);
            for (int i = 0; i < Board.N; i++)
                if (s.Cells[i].Type == CellType.Teleport && board.Partner[i] < 0) return "unpaired teleport";

            // The stored intended solution must clear the stage with every reward.
            var ps = new PlayState(board);
            foreach (var d in s.Solution)
                if (ps.Move(d) == MoveKind.Blocked) return "intended solution blocked";
            if (!ps.IsFinished || ps.RewardsCollected != rewards) return "intended solution doesn't finish with all rewards";

            Measure(s.Cells, s.Solution, out _, out int decisions);
            if (decisions < 3) return $"only {decisions} decision points (too linear)";

            // Each mechanic type present must be required for a full clear.
            long pipeMask = 0, rotMask = 0, padMask = 0;
            for (int i = 0; i < Board.N; i++)
            {
                var t = s.Cells[i].Type;
                if (t == CellType.Directional) pipeMask |= 1L << i;
                else if (t == CellType.Rotator) rotMask |= 1L << i;
                else if (t == CellType.Teleport) padMask |= 1L << i;
            }
            if (pipes > 0 && Solvable(board, pipeMask)) return "directional cells can be bypassed";
            if (rots > 0)
            {
                if (Solvable(board, rotMask)) return "rotators can be bypassed";
                if (Solvable(new Board(s.Cells, rotatorsInert: true), 0)) return "solvable without rotation effect";
            }
            if (pads > 0 && Solvable(board, padMask)) return "teleports can be bypassed";
            return null;
        }

        /// <summary>
        /// Walks the intended solution and counts legal forward moves that aren't the intended one (tempting)
        /// and the steps that have at least one of them (decision points).
        /// </summary>
        public static void Measure(Cell[] cells, int[] solution, out int tempting, out int decisions) =>
            Measure(cells, solution, out tempting, out decisions, out _, out _, out _);

        /// <summary>
        /// Also measures how the rewards read along the intended solution:
        /// hints  = decision points where the correct move steps onto a reward and no other legal move does (the reward shows the way);
        /// lures  = decision points where a wrong legal move steps onto an uncollected reward (the reward is bait);
        /// trail  = consecutive rewards (in collection order) that are grid-adjacent (a dotted line to follow).
        /// </summary>
        public static void Measure(Cell[] cells, int[] solution, out int tempting, out int decisions, out int hints, out int lures, out int trail) =>
            Measure(cells, solution, out tempting, out decisions, out hints, out lures, out trail, out _);

        /// <summary>Bitmask of the reward cells that act as hints (see Measure).</summary>
        public static long HintRewards(Cell[] cells, int[] solution)
        {
            Measure(cells, solution, out _, out _, out _, out _, out _, out long mask);
            return mask;
        }

        static void Measure(Cell[] cells, int[] solution, out int tempting, out int decisions, out int hints, out int lures, out int trail, out long hintMask)
        {
            hintMask = 0;
            var b = new Board(cells);
            var ps = new PlayState(b);
            tempting = decisions = hints = lures = trail = 0;
            int lastReward = -1;
            foreach (var d in solution)
            {
                var top = ps.Top;
                int here = 0;
                bool altReward = false;
                for (int k = 0; k < 4; k++)
                {
                    if (k == d || !Rules.TryForward(b, top.Cell, top.Entry, top.Rot, ps.Visited, k).Ok) continue;
                    here++;
                    if (cells[Board.Nb[top.Cell, k]].Type == CellType.Reward) altReward = true;
                }
                int next = Board.Nb[top.Cell, d];
                bool correctReward = next >= 0 && cells[next].Type == CellType.Reward;
                tempting += here;
                if (here > 0)
                {
                    decisions++;
                    if (correctReward && !altReward) { hints++; hintMask |= 1L << next; }
                    if (altReward) lures++;
                }
                if (correctReward)
                {
                    if (lastReward >= 0 && Manhattan(lastReward, next) == 1) trail++;
                    lastReward = next;
                }
                if (ps.Move(d) == MoveKind.Blocked) return;
            }
        }

        static int Manhattan(int a, int b) =>
            System.Math.Abs(a % Board.W - b % Board.W) + System.Math.Abs(a / Board.W - b / Board.W);

        static bool Solvable(Board b, long blocked) =>
            new Solver(b, blocked).Solve(2_000_000) != Solver.Result.NoSolution; // budget overrun counts as "maybe"
    }
}
