using System.Collections.Generic;

namespace GridPuzzle
{
    /// <summary>
    /// Depth-first solver for "collect every reward, then enter the finish".
    /// State = (pos, visited, rot mod 4, entry side) packed into a long; dead states are memoised,
    /// and branches where a flood fill can't reach every remaining reward and the finish are pruned.
    /// </summary>
    public sealed class Solver
    {
        public enum Result { NoSolution, Solved, BudgetExceeded }

        readonly Board b;
        readonly long blocked;
        readonly HashSet<long> dead = new HashSet<long>();
        readonly int[] queue = new int[Board.N];
        readonly List<int> pathDirs = new List<int>();
        readonly List<int> pathCells = new List<int>();
        long nodes;
        long budget;
        int solutionCap;
        int solutions;
        bool budgetHit;

        public List<int> SolutionDirs { get; private set; }
        /// <summary>Cells visited by the found solution (including teleport pads).</summary>
        public List<int> SolutionCells { get; private set; }
        public long Nodes => nodes;

        public Solver(Board board, long extraBlocked = 0)
        {
            b = board;
            blocked = extraBlocked;
        }

        public Result Solve(long nodeBudget = 3_000_000)
        {
            solutionCap = 1;
            Run(nodeBudget);
            if (solutions > 0) return Result.Solved;
            return budgetHit ? Result.BudgetExceeded : Result.NoSolution;
        }

        /// <summary>Counts full solutions up to cap. Returns -1 if the budget ran out first.</summary>
        public int Count(int cap, long nodeBudget = 3_000_000)
        {
            solutionCap = cap;
            Run(nodeBudget);
            if (budgetHit && solutions < cap) return -1;
            return solutions;
        }

        void Run(long nodeBudget)
        {
            dead.Clear();
            pathDirs.Clear();
            pathCells.Clear();
            nodes = 0; solutions = 0; budgetHit = false;
            budget = nodeBudget;
            SolutionDirs = null; SolutionCells = null;
            if (b.Start < 0 || b.Finish < 0) return;
            pathCells.Add(b.Start);
            Dfs(b.Start, -1, 0, 1L << b.Start);
        }

        static long Key(long visited, int pos, int rot, int entry) =>
            visited | ((long)pos << 30) | ((long)(rot & 3) << 35) | ((long)(entry + 1) << 37);

        // Returns true when the search should stop (cap reached or budget hit).
        bool Dfs(int pos, int entry, int rot, long visited)
        {
            if (++nodes > budget) { budgetHit = true; return true; }

            int e = b.Cells[pos].Type == CellType.Directional ? entry : -1;
            long key = Key(visited, pos, rot, e);
            if (dead.Contains(key)) return false;
            if (!CanStillWin(pos, visited)) { dead.Add(key); return false; }

            int before = solutions;
            for (int d = 0; d < 4; d++)
            {
                var f = Rules.TryForward(b, pos, entry, rot, visited, d, blocked);
                if (!f.Ok) continue;
                if (f.Finished)
                {
                    if ((f.NewVisited & b.RewardMask) != b.RewardMask) continue;
                    solutions++;
                    if (SolutionDirs == null)
                    {
                        SolutionDirs = new List<int>(pathDirs) { d };
                        SolutionCells = new List<int>(pathCells) { f.NewPos };
                    }
                    if (solutions >= solutionCap) return true;
                    continue;
                }
                pathDirs.Add(d);
                if (f.Teleported) pathCells.Add(f.PadA);
                pathCells.Add(f.NewPos);
                bool stop = Dfs(f.NewPos, f.NewEntry, f.NewRot, f.NewVisited);
                pathDirs.RemoveAt(pathDirs.Count - 1);
                pathCells.RemoveAt(pathCells.Count - 1);
                if (f.Teleported) pathCells.RemoveAt(pathCells.Count - 1);
                if (stop) return true;
            }
            if (solutions == before) dead.Add(key);
            return false;
        }

        /// <summary>Optimistic reachability: can every uncollected reward and the finish still be reached?</summary>
        bool CanStillWin(int pos, long visited)
        {
            long need = (b.RewardMask & ~visited) | (1L << b.Finish);
            long seen = 1L << pos;
            int head = 0, tail = 0;
            queue[tail++] = pos;
            while (head < tail)
            {
                int c = queue[head++];
                for (int d = 0; d < 4; d++)
                {
                    int n = Board.Nb[c, d];
                    if (n < 0) continue;
                    long bit = 1L << n;
                    if ((seen & bit) != 0 || (visited & bit) != 0 || (blocked & bit) != 0) continue;
                    var t = b.Cells[n].Type;
                    if (t == CellType.Wall) continue;
                    seen |= bit;
                    if (n == b.Finish) continue; // can't pass through the finish
                    queue[tail++] = n;
                    if (t == CellType.Teleport)
                    {
                        int p = b.Partner[n];
                        if (p >= 0)
                        {
                            long pb = 1L << p;
                            if ((seen & pb) == 0 && (visited & pb) == 0 && (blocked & pb) == 0)
                            {
                                seen |= pb;
                                queue[tail++] = p;
                            }
                        }
                    }
                }
            }
            return (need & seen) == need;
        }
    }
}
