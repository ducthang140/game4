using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GridPuzzle
{
    /// <summary>
    /// Builds a curated stage list: every slot is generated, then checked against
    /// (1) quality: not too many solutions, enough decision points, and
    /// (2) novelty: no near-duplicate (see NearDuplicateCells / NearDuplicateSilhouette) of an earlier accepted stage under any symmetry of the 6×5 board
    ///     (identity, mirror left-right, mirror top-bottom, rotate 180°; 90° turns don't fit a 6×5 grid).
    /// Rejected slots are regenerated with a new seed, so the difficulty curve keeps every position.
    /// </summary>
    public static class StageCurator
    {
        public const int MaxSolutions = 8;          // more than this = too loose
        public const float MinDecisionFraction = 0.4f;
        public const int MinDecisions = 5;
        // Near-duplicate: at most this many of the 30 cells differ (cell type, pipe shape/orientation, pad pairing)...
        public const int NearDuplicateCells = 12;
        // ...or at most this many differ in silhouette (blank / X / special).
        public const int NearDuplicateSilhouette = 6;
        public const int MaxRounds = 12;

        public sealed class Report
        {
            public int Generated, DroppedWeak, DroppedDuplicate, Unfilled;
            public override string ToString() =>
                $"generated {Generated}, dropped {DroppedWeak} weak + {DroppedDuplicate} near-duplicates, {Unfilled} slots never passed (kept best attempt)";
        }

        /// <summary>Why a stage is weak, or null if it's fine.</summary>
        public static string Weakness(StageData s)
        {
            if (s.SolutionCount < 0 || s.SolutionCount > MaxSolutions) return $"{(s.SolutionCount < 0 ? "50+" : s.SolutionCount.ToString())} solutions";
            int need = Math.Max(MinDecisions, (int)Math.Ceiling(MinDecisionFraction * s.Solution.Length));
            if (s.DecisionPoints < need) return $"{s.DecisionPoints} decision points, need {need}";
            return null;
        }

        /// <summary>
        /// Generates and curates <paramref name="count"/> stages. <paramref name="progress"/> receives the number of
        /// generator calls finished so far (called from worker threads).
        /// </summary>
        public static StageData[] Build(int count, int seed, Report report = null, Action<int> progress = null, Func<bool> cancelled = null) =>
            Curate(count, (i, round) => StageGenerator.Generate(i, seed * 100_000 + i + round * 10_000_000), null, report, progress, cancelled);

        /// <summary>
        /// Generates and curates the 366 daily stages (indexed by <see cref="DailySchedule.DayIndex(int,int)"/>).
        /// The <paramref name="campaign"/> stages count as already accepted, so no daily repeats or mirrors one of them.
        /// </summary>
        public static StageData[] BuildDaily(int bakeSeed, IList<StageData> campaign, Report report = null, Action<int> progress = null, Func<bool> cancelled = null) =>
            Curate(DailySchedule.Days, (i, round) => DailySchedule.Generate(i, bakeSeed, round), campaign, report, progress, cancelled);

        static StageData[] Curate(int count, Func<int, int, StageData> make, IList<StageData> preAccepted, Report report, Action<int> progress, Func<bool> cancelled)
        {
            report ??= new Report();
            var result = new StageData[count];
            int pre = preAccepted?.Count ?? 0;
            var codes = new int[pre + count][][];       // accepted stages: codes of their 4 symmetric variants
            for (int p = 0; p < pre; p++) codes[count + p] = Variants(preAccepted[p]);
            var pending = new List<int>();
            for (int i = 0; i < count; i++) pending.Add(i);
            int done = 0;

            for (int round = 0; round < MaxRounds && pending.Count > 0; round++)
            {
                if (cancelled != null && cancelled()) break;
                var batch = new StageData[pending.Count];
                var slots = pending.ToArray();
                Parallel.For(0, slots.Length, k =>
                {
                    int i = slots[k];
                    batch[k] = make(i, round);
                    progress?.Invoke(System.Threading.Interlocked.Increment(ref done));
                });
                report.Generated += slots.Length;

                // Accept in stage order, so earlier stages win ties.
                pending.Clear();
                bool last = round == MaxRounds - 1;
                for (int k = 0; k < slots.Length; k++)
                {
                    int i = slots[k];
                    var s = batch[k];
                    bool weak = Weakness(s) != null;
                    bool dup = !weak && IsNearDuplicate(s, codes);
                    if (weak) report.DroppedWeak++;
                    else if (dup) report.DroppedDuplicate++;

                    // Keep the best attempt so far as a fallback in case the slot never passes.
                    if (result[i] == null || (!weak && !dup) || Better(s, result[i])) result[i] = s;
                    if (!weak && !dup) codes[i] = Variants(s);
                    else if (last) { report.Unfilled++; codes[i] = Variants(result[i]); }
                    else pending.Add(i);
                }
            }
            return result;
        }

        static bool Better(StageData a, StageData b)
        {
            int sa = a.SolutionCount < 0 ? 99 : a.SolutionCount, sb = b.SolutionCount < 0 ? 99 : b.SolutionCount;
            return sa - 2 * a.DecisionPoints < sb - 2 * b.DecisionPoints;
        }

        static bool IsNearDuplicate(StageData s, int[][][] accepted)
        {
            var mine = Code(s.Cells);
            var mineSil = Silhouette(mine);
            foreach (var variants in accepted)
            {
                if (variants == null) continue;
                foreach (var v in variants)
                    if (Distance(mine, v) <= NearDuplicateCells || Distance(mineSil, Silhouette(v)) <= NearDuplicateSilhouette) return true;
            }
            return false;
        }

        /// <summary>Silhouette code: 0 blank, 1 X, 2 anything else. Catches layouts that look alike at a glance.</summary>
        public static int[] Silhouette(int[] code)
        {
            var r = new int[code.Length];
            for (int i = 0; i < code.Length; i++)
            {
                int type = code[i] / 16;
                r[i] = type == (int)CellType.Empty ? 0 : type == (int)CellType.Wall ? 1 : 2;
            }
            return r;
        }

        /// <summary>Smallest silhouette difference between two stages under any board symmetry.</summary>
        public static int SymmetricSilhouetteDistance(StageData a, StageData b)
        {
            var ca = Silhouette(Code(a.Cells));
            int best = int.MaxValue;
            foreach (var v in Variants(b)) best = Math.Min(best, Distance(ca, Silhouette(v)));
            return best;
        }

        public static int Distance(int[] a, int[] b)
        {
            int d = 0;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) d++;
            return d;
        }

        /// <summary>Smallest cell difference between two stages under any board symmetry.</summary>
        public static int SymmetricDistance(StageData a, StageData b)
        {
            var ca = Code(a.Cells);
            int best = int.MaxValue;
            foreach (var v in Variants(b)) best = Math.Min(best, Distance(ca, v));
            return best;
        }

        static int[][] Variants(StageData s)
        {
            var v = new int[4][];
            for (int t = 0; t < 4; t++) v[t] = Code(Transform(s.Cells, t));
            return v;
        }

        /// <summary>One int per cell: type, pipe shape/orientation, and teleport pairs renumbered by first appearance.</summary>
        static int[] Code(Cell[] cells)
        {
            var code = new int[Board.N];
            var pairMap = new Dictionary<int, int>();
            for (int i = 0; i < Board.N; i++)
            {
                var c = cells[i];
                int extra = 0;
                if (c.Type == CellType.Directional)
                    extra = c.Shape == PipeShape.Straight ? (c.Orientation & 1) : 4 + (c.Orientation & 3);
                else if (c.Type == CellType.Teleport)
                {
                    if (!pairMap.TryGetValue(c.Pair, out extra)) { extra = pairMap.Count; pairMap[c.Pair] = extra; }
                }
                code[i] = (int)c.Type * 16 + extra;
            }
            return code;
        }

        /// <summary>
        /// Board symmetry t: 0 identity, 1 mirror left-right, 2 mirror top-bottom, 3 rotate 180°.
        /// Pipe orientations are transformed with the board. (Mirrors flip clockwise rotation, so only t=0 and t=3
        /// give a stage that plays the same; mirrors are still the same layout to the eye.)
        /// </summary>
        public static Cell[] Transform(Cell[] cells, int t)
        {
            bool fx = (t & 1) != 0, fy = (t & 2) != 0;
            var r = new Cell[Board.N];
            for (int y = 0; y < Board.H; y++)
                for (int x = 0; x < Board.W; x++)
                {
                    var c = cells[y * Board.W + x];
                    if (c.Type == CellType.Directional && c.Shape == PipeShape.Corner)
                    {
                        int o = c.Orientation & 3;
                        if (fx) o = (3 - o + 4) & 3;   // {o,o+1} mirrored left-right
                        if (fy) o = (1 - o + 4) & 3;   // {o,o+1} mirrored top-bottom
                        c.Orientation = o;
                    }
                    int nx = fx ? Board.W - 1 - x : x, ny = fy ? Board.H - 1 - y : y;
                    r[ny * Board.W + nx] = c;
                }
            return r;
        }

        /// <summary>Maps a move direction through symmetry t.</summary>
        public static int TransformDir(int d, int t)
        {
            if ((t & 1) != 0 && (d & 1) == 1) d = (d + 2) & 3;  // left <-> right
            if ((t & 2) != 0 && (d & 1) == 0) d = (d + 2) & 3;  // up <-> down
            return d;
        }
    }
}
