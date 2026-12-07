namespace GridPuzzle
{
    /// <summary>Checks a finished stage against the design rules. Returns null when valid, else the reason.</summary>
    public static class StageValidator
    {
        public static string Validate(StageData s, int maxWalls = 8)
        {
            if (s.Cells == null || s.Cells.Length != Board.N) return "bad cell array";
            if (s.CountOf(CellType.Start) != 1 || s.CountOf(CellType.Finish) != 1) return "needs one start and one finish";

            int rewards = s.CountOf(CellType.Reward);
            if (rewards < 3 || rewards > 6) return $"rewards {rewards} not in 3..6";

            int pipes = s.CountOf(CellType.Directional), rots = s.CountOf(CellType.Rotator), pads = s.CountOf(CellType.Teleport);
            if (pipes == 0) return "no directional cells";
            if (rots == 0 && pads == 0) return "needs a rotator or teleport besides directionals";
            if (pads % 2 != 0) return "unpaired teleport";

            int walls = s.CountOf(CellType.Wall);
            if (walls > maxWalls) return $"too many walls ({walls})";

            var board = new Board(s.Cells);
            for (int i = 0; i < Board.N; i++)
                if (s.Cells[i].Type == CellType.Teleport && board.Partner[i] < 0) return "unpaired teleport";

            // The stored intended solution must clear the stage with every reward.
            var ps = new PlayState(board);
            foreach (var d in s.Solution)
                if (ps.Move(d) == MoveKind.Blocked) return "intended solution blocked";
            if (!ps.IsFinished || ps.RewardsCollected != rewards) return "intended solution doesn't finish with all rewards";

            // Each mechanic type must be required for a full clear.
            long pipeMask = 0, rotMask = 0, padMask = 0;
            for (int i = 0; i < Board.N; i++)
            {
                var t = s.Cells[i].Type;
                if (t == CellType.Directional) pipeMask |= 1L << i;
                else if (t == CellType.Rotator) rotMask |= 1L << i;
                else if (t == CellType.Teleport) padMask |= 1L << i;
            }
            if (Solvable(board, pipeMask)) return "directional cells can be bypassed";
            if (rots > 0)
            {
                if (Solvable(board, rotMask)) return "rotators can be bypassed";
                if (Solvable(new Board(s.Cells, rotatorsInert: true), 0)) return "solvable without rotation effect";
            }
            if (pads > 0 && Solvable(board, padMask)) return "teleports can be bypassed";
            return null;
        }

        static bool Solvable(Board b, long blocked) =>
            new Solver(b, blocked).Solve(2_000_000) != Solver.Result.NoSolution; // budget overrun counts as "maybe"
    }
}
