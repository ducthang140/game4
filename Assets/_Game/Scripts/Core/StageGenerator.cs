using System;
using System.Collections.Generic;

namespace GridPuzzle
{
    /// <summary>
    /// Builds stages in five steps:
    /// 1. random self-avoiding "intended" walk start → finish (optionally jumping through teleport pairs),
    /// 2. mechanics and rewards placed on that walk so it stays a valid solution,
    /// 3. forcing loop: while a full solution exists that bypasses a mechanic, block one off-walk cell it uses
    ///    (a decoy pipe if that breaks it, else an X),
    /// 4. prune: drop every blocker that isn't needed,
    /// 5. validate and score; best of several candidates wins.
    /// </summary>
    public sealed class StageGenerator
    {
        const int Nc = Board.N;

        struct WStep { public int Cell; public int DirIn; public bool Arrival; }

        sealed class Target
        {
            public string Name;
            public long Blocked;      // cells treated as X in the variant
            public CellType Group;    // plus every cell of this type (Empty = none), so decoys count too
            public bool Inert;        // rotators made inert in the variant
            public bool Mandatory;
            public bool Forced;
        }

        readonly Random rng;
        readonly StageRecipe recipe;

        // Candidate working state
        Cell[] cells;
        List<WStep> walk;
        long walkMask;
        int walls, decoys, decoyRots;
        List<int> pipeCells, rotatorCells;
        List<int[]> padPairs;
        long walkNodes;

        StageGenerator(StageRecipe recipe, Random rng)
        {
            this.recipe = recipe;
            this.rng = rng;
        }

        /// <summary>Generates the best of <paramref name="candidates"/> valid layouts for a stage. Never returns null.</summary>
        public static StageData Generate(int stageIndex, int seed, int candidates = 12, float? difficulty = null)
        {
            var rng = new Random(seed);
            var recipe = StageRecipe.ForStage(stageIndex, rng, difficulty);
            float d = recipe.Difficulty; var set = recipe.Set;
            for (int relax = 0; ; relax++)
            {
                var gen = new StageGenerator(recipe, rng);
                var best = gen.Best(candidates, 150);
                if (best != null) { best.Seed = seed; return best; }

                // Nothing passed: draw new counts for the same difficulty/set every few rounds, and loosen the limits.
                if (relax % 3 == 2)
                {
                    var old = recipe;
                    recipe = StageRecipe.ForStage(stageIndex, rng, d, set, simple: relax > 8);
                    recipe.RatioTolerance = old.RatioTolerance;
                    recipe.MinForcedRatio = old.MinForcedRatio;
                    recipe.MinDecisions = old.MinDecisions;
                    recipe.DecisionFraction = old.DecisionFraction;
                }
                recipe.RatioTolerance += 0.1f;
                recipe.MaxForceWalls++;
                recipe.MinForcedRatio = Math.Max(0f, recipe.MinForcedRatio - 0.1f);
                if (relax >= 2)
                {
                    recipe.DecisionFraction = Math.Max(0f, recipe.DecisionFraction - 0.05f);
                    if (relax >= 6) recipe.MinDecisions = Math.Max(1, recipe.MinDecisions - 1);
                }
            }
        }

        public static StageData Generate(StageRecipe recipe, int seed, int candidates = 10)
        {
            var gen = new StageGenerator(recipe, new Random(seed));
            var s = gen.Best(candidates, 300);
            if (s != null) s.Seed = seed;
            return s;
        }

        StageData Best(int wanted, int maxAttempts)
        {
            StageData best = null;
            double bestScore = double.MinValue;
            int valid = 0;
            for (int a = 0; a < maxAttempts && valid < wanted; a++)
            {
                var s = TryCandidate(out double score);
                if (s == null) continue;
                valid++;
                if (score > bestScore) { bestScore = score; best = s; }
            }
            return best;
        }

        // ---------------------------------------------------------------- candidate

        StageData TryCandidate(out double score)
        {
            score = 0;
            if (!BuildWalk()) return null;
            if (!PlaceMechanics()) return null;

            var solution = new List<int>();
            for (int i = 1; i < walk.Count; i++) if (!walk[i].Arrival) solution.Add(walk[i].DirIn);
            var solArr = solution.ToArray();
            if (!Replays(cells, solArr)) return null; // should never happen

            // Forcing targets: every mechanic group present must be needed for a full clear.
            var targets = new List<Target>();
            if (pipeCells.Count > 0) targets.Add(new Target { Name = "dir", Group = CellType.Directional, Mandatory = true });
            if (rotatorCells.Count > 0)
            {
                targets.Add(new Target { Name = "rot", Group = CellType.Rotator, Mandatory = true });
                targets.Add(new Target { Name = "rot-effect", Inert = true, Mandatory = true });
            }
            if (padPairs.Count > 0) targets.Add(new Target { Name = "tp", Group = CellType.Teleport, Mandatory = true });

            var optional = new List<Target>();
            foreach (var c in pipeCells) optional.Add(new Target { Name = "pipe" + c, Blocked = 1L << c });
            foreach (var c in rotatorCells) optional.Add(new Target { Name = "rot" + c, Blocked = 1L << c });
            foreach (var p in padPairs) optional.Add(new Target { Name = "pair" + p[0], Blocked = (1L << p[0]) | (1L << p[1]) });
            Shuffle(optional);

            foreach (var t in targets)
                if (!Force(t)) return null;

            foreach (var t in optional)
            {
                var snap = (Cell[])cells.Clone();
                int w = walls, d = decoys;
                if (Force(t)) continue;
                cells = snap; walls = w; decoys = d; t.Forced = false;
            }

            targets.AddRange(optional);
            Prune(targets);

            int forcedCount = 0;
            foreach (var t in optional) if (t.Forced) forcedCount++;
            float ratio = optional.Count == 0 ? 1f : (float)forcedCount / optional.Count;
            if (ratio < recipe.MinForcedRatio) return null;
            if (walls > recipe.MaxForceWalls) return null;

            Fill(targets, solArr);

            // Rewards that end up marking the correct branch at a decision get moved to another blank cell on the route.
            // Moving a reward can open a bypass, so the moved layout must pass validation; otherwise keep the original.
            var moved = RelocateHintRewards(cells, solArr);
            if (moved != null)
            {
                var m = Finish(moved, solArr, ratio, out score);
                if (m != null) return m;
            }
            return Finish(cells, solArr, ratio, out score);
        }

        StageData Finish(Cell[] cs, int[] solArr, float ratio, out double score)
        {
            score = 0;
            var stage = new StageData { Cells = (Cell[])cs.Clone(), Solution = solArr };
            stage.EmptyCount = stage.CountOf(CellType.Empty);
            if (stage.EmptyCount < StageRecipe.MinEmpty || stage.EmptyCount > StageRecipe.MaxEmpty) return null;
            int specials = stage.SpecialCount;
            stage.WallCount = walls;
            stage.DecoyCount = decoys + decoyRots;
            stage.ForcedRatio = ratio;
            stage.Set = (int)recipe.Set;
            stage.Difficulty = recipe.Difficulty;
            stage.TargetRatio = recipe.TargetRatio;
            stage.Ratio = specials == 0 ? 0 : (float)walls / specials;
            if (Math.Abs(stage.Ratio - recipe.TargetRatio) > recipe.RatioTolerance) return null;

            StageValidator.Measure(stage.Cells, solArr, out int tempting, out int decisions, out int hints, out int lures, out int trail);
            stage.Tempting = tempting;
            stage.DecisionPoints = decisions;
            stage.RewardHints = hints;
            stage.RewardLures = lures;
            stage.RewardTrail = trail;
            if (decisions < Math.Max(recipe.MinDecisions, (int)Math.Ceiling(recipe.DecisionFraction * solArr.Length))) return null;

            var parts = new List<string>();
            if (pipeCells.Count + decoys > 0) parts.Add("D" + (pipeCells.Count + decoys));
            if (rotatorCells.Count + decoyRots > 0) parts.Add("R" + (rotatorCells.Count + decoyRots));
            if (padPairs.Count > 0) parts.Add("T" + padPairs.Count);
            stage.Mechanics = string.Join("+", parts);

            int count = new Solver(new Board(stage.Cells)).Count(50, 2_000_000);
            stage.SolutionCount = count;

            if (StageValidator.Validate(stage) != null) return null;

            int sols = count < 0 ? 50 : count;
            score = -20.0 * Math.Abs(stage.Ratio - recipe.TargetRatio) + 1.0 * tempting + 2.0 * decisions
                    - (0.3 + 1.5 * recipe.Difficulty) * sols + (sols <= 3 ? 6 + 10 * recipe.Difficulty : 0) + 30.0 * ratio
                    + (1 + 2 * recipe.Difficulty) * lures - (2 + 4 * recipe.Difficulty) * hints - 2.0 * trail + rng.NextDouble();
            if (StageCurator.Weakness(stage) != null) score -= 1000;   // prefer layouts that already pass curation
            return stage;
        }

        /// <summary>
        /// Greedily moves "hint" rewards (the correct move at a decision steps onto them and no other move does)
        /// to blank cells on the intended route, keeping the move that best lowers hints and trail links.
        /// Returns null if nothing improved.
        /// </summary>
        Cell[] RelocateHintRewards(Cell[] source, int[] solArr)
        {
            var cs = (Cell[])source.Clone();
            double Cost(Cell[] c)
            {
                StageValidator.Measure(c, solArr, out _, out _, out int h, out int l, out int t);
                return 3.0 * h + 2.0 * t - 0.5 * l;
            }
            var route = new List<int>();
            for (int i = 1; i < walk.Count - 1; i++) route.Add(walk[i].Cell);

            double cost = Cost(cs);
            bool improved = false;
            for (int pass = 0; pass < recipe.Rewards; pass++)
            {
                long hintMask = StageValidator.HintRewards(cs, solArr);
                if (hintMask == 0) break;
                Cell[] best = null;
                double bestCost = cost - 0.01;
                for (int h = 0; h < Nc; h++)
                {
                    if ((hintMask & (1L << h)) == 0) continue;
                    foreach (var c in route)
                    {
                        if (cs[c].Type != CellType.Empty) continue;
                        var trial = (Cell[])cs.Clone();
                        trial[h] = Cell.Of(CellType.Empty);
                        trial[c] = Cell.Of(CellType.Reward);
                        double tc = Cost(trial);
                        if (tc < bestCost) { bestCost = tc; best = trial; }
                    }
                }
                if (best == null) break;
                cs = best; cost = bestCost; improved = true;
            }
            return improved ? cs : null;
        }

        // ---------------------------------------------------------------- 1. walk

        bool BuildWalk()
        {
            for (int attempt = 0; attempt < 20; attempt++)
            {
                int start = rng.Next(0, 2 * Board.W);                 // rows 0..1
                int finish = rng.Next(3 * Board.W, Nc);               // rows 3..4
                int len = rng.Next(recipe.MinPath, recipe.MaxPath + 1);
                walk = new List<WStep> { new WStep { Cell = start, DirIn = -1 } };
                walkNodes = 0;
                if (Extend(start, 1L << start, recipe.TeleportPairs, len, finish))
                {
                    walkMask = 0;
                    foreach (var s in walk) walkMask |= 1L << s.Cell;
                    return true;
                }
            }
            return false;
        }

        static int Manhattan(int a, int b) =>
            Math.Abs(a % Board.W - b % Board.W) + Math.Abs(a / Board.W - b / Board.W);

        bool Extend(int pos, long visited, int tpLeft, int len, int finish)
        {
            if (++walkNodes > 60_000) return false;
            int remaining = len - walk.Count; // cells still to add, finish included
            if (remaining <= 0) return false;

            if (remaining == 1)
            {
                if (tpLeft > 0) return false;
                for (int d = 0; d < 4; d++)
                    if (Board.Nb[pos, d] == finish)
                    {
                        walk.Add(new WStep { Cell = finish, DirIn = d });
                        return true;
                    }
                return false;
            }
            if (tpLeft == 0)
            {
                int m = Manhattan(pos, finish);
                if (m > remaining || ((remaining - m) & 1) != 0) return false;
            }

            // Options: 0..3 normal moves, 4..7 teleport through neighbour d.
            var opts = new List<int>(8);
            for (int d = 0; d < 4; d++)
            {
                int n = Board.Nb[pos, d];
                if (n < 0 || n == finish || (visited & (1L << n)) != 0) continue;
                opts.Add(d);
                if (tpLeft > 0 && walk.Count >= 3 && remaining >= 4) opts.Add(d + 4);
            }
            Shuffle(opts);

            foreach (var o in opts)
            {
                int d = o & 3;
                int n = Board.Nb[pos, d];
                if (o < 4)
                {
                    walk.Add(new WStep { Cell = n, DirIn = d });
                    if (Extend(n, visited | (1L << n), tpLeft, len, finish)) return true;
                    walk.RemoveAt(walk.Count - 1);
                }
                else
                {
                    for (int k = 0; k < 8; k++)
                    {
                        int b = rng.Next(Nc);
                        if (b == finish || b == n || (visited & (1L << b)) != 0 || Manhattan(n, b) < 3) continue;
                        walk.Add(new WStep { Cell = n, DirIn = d });
                        walk.Add(new WStep { Cell = b, DirIn = -1, Arrival = true });
                        if (Extend(b, visited | (1L << n) | (1L << b), tpLeft - 1, len, finish)) return true;
                        walk.RemoveAt(walk.Count - 1);
                        walk.RemoveAt(walk.Count - 1);
                    }
                }
                if (walkNodes > 60_000) return false;
            }
            return false;
        }

        // ---------------------------------------------------------------- 2. mechanics

        bool PlaceMechanics()
        {
            cells = new Cell[Nc];
            walls = decoys = decoyRots = 0;
            pipeCells = new List<int>();
            rotatorCells = new List<int>();
            padPairs = new List<int[]>();

            cells[walk[0].Cell] = Cell.Of(CellType.Start);
            cells[walk[walk.Count - 1].Cell] = Cell.Of(CellType.Finish);

            var plain = new List<int>(); // walk indices free for mechanics/rewards
            for (int i = 1; i < walk.Count - 1; i++)
            {
                if (walk[i + 1].Arrival)
                {
                    int pair = padPairs.Count;
                    cells[walk[i].Cell] = Cell.Pad(pair);
                    cells[walk[i + 1].Cell] = Cell.Pad(pair);
                    padPairs.Add(new[] { walk[i].Cell, walk[i + 1].Cell });
                    continue;
                }
                if (walk[i].Arrival) continue;
                plain.Add(i);
            }
            if (plain.Count < recipe.Rotators + recipe.Directionals + recipe.Rewards) return false;

            var used = new HashSet<int>();
            var rotIdx = new List<int>();
            var pipeIdx = new List<int>();

            // Rotators: in the first ~70% of the walk with room for a pipe after.
            for (int r = 0; r < recipe.Rotators; r++)
            {
                var cands = plain.FindAll(i => !used.Contains(i) && i <= walk.Count * 0.7 && plain.Exists(j => j > i + 1 && !used.Contains(j)));
                if (cands.Count == 0) return false;
                int pick = cands[rng.Next(cands.Count)];
                used.Add(pick); rotIdx.Add(pick);
                // A pipe after each rotator, so the rotation changes the intended route.
                var after = plain.FindAll(j => j > pick && !used.Contains(j) && j - pick <= 6);
                if (after.Count == 0) return false;
                int p = after[rng.Next(after.Count)];
                used.Add(p); pipeIdx.Add(p);
            }
            while (pipeIdx.Count < recipe.Directionals)
            {
                var cands = plain.FindAll(i => !used.Contains(i));
                if (cands.Count == 0) return false;
                int p = cands[rng.Next(cands.Count)];
                used.Add(p); pipeIdx.Add(p);
            }

            foreach (var i in rotIdx) { cells[walk[i].Cell] = Cell.Of(CellType.Rotator); rotatorCells.Add(walk[i].Cell); }
            foreach (var i in pipeIdx)
            {
                int rotBefore = 0;
                foreach (var r in rotIdx) if (r < i) rotBefore++;
                int dirIn = walk[i].DirIn;
                int entry = DirUtil.Opposite(dirIn);
                int exit = walk[i + 1].DirIn; // walk[i+1] is never an arrival here (i would be a pad)
                PipeShape shape;
                int eff;
                if (exit == dirIn) { shape = PipeShape.Straight; eff = dirIn & 1; }
                else
                {
                    shape = PipeShape.Corner;
                    eff = ((entry + 1) & 3) == exit ? entry : exit;
                }
                int baseO = ((eff - rotBefore) % 4 + 4) % 4;
                cells[walk[i].Cell] = Cell.Pipe(shape, baseO);
                pipeCells.Add(walk[i].Cell);
            }

            return PlaceRewards(plain, used, rotIdx, pipeIdx);
        }

        /// <summary>
        /// Rewards go where they make the player go out of their way, not where they trace the route:
        /// favour cells off the direct start→finish line, avoid the cell a mechanic's exit points at,
        /// and avoid rewards next to each other along the walk (a dotted line to follow).
        /// </summary>
        bool PlaceRewards(List<int> plain, HashSet<int> used, List<int> rotIdx, List<int> pipeIdx)
        {
            int start = walk[0].Cell, finish = walk[walk.Count - 1].Cell;
            int direct = Manhattan(start, finish);
            var mechIdx = new HashSet<int>(rotIdx);
            mechIdx.UnionWith(pipeIdx);
            var placedIdx = new List<int>();
            double sharp = 0.5 + recipe.Difficulty;

            for (int n = 0; n < recipe.Rewards; n++)
            {
                var cands = plain.FindAll(k => !used.Contains(k));
                if (cands.Count == 0) return false;
                var weights = new double[cands.Count];
                double total = 0;
                for (int ci = 0; ci < cands.Count; ci++)
                {
                    int k = cands[ci], c = walk[k].Cell;
                    double score = 0.5 * (Manhattan(start, c) + Manhattan(c, finish) - direct);
                    if (mechIdx.Contains(k - 1) || walk[k - 1].Arrival) score -= 3;   // a mechanic's exit points straight at it
                    int nearest = int.MaxValue;
                    foreach (var p in placedIdx)
                    {
                        int gap = Math.Abs(p - k);
                        nearest = Math.Min(nearest, gap);
                        if (gap <= 3 && Manhattan(walk[p].Cell, c) <= 1) score -= 4;     // dotted line
                    }
                    if (placedIdx.Count > 0) score += 0.3 * Math.Min(nearest, 4);
                    weights[ci] = Math.Exp(score * sharp);
                    total += weights[ci];
                }
                double roll = rng.NextDouble() * total;
                int pick = cands[cands.Count - 1];
                for (int ci = 0; ci < cands.Count; ci++)
                {
                    roll -= weights[ci];
                    if (roll <= 0) { pick = cands[ci]; break; }
                }
                used.Add(pick); placedIdx.Add(pick);
                cells[walk[pick].Cell] = Cell.Of(CellType.Reward);
            }
            return true;
        }

        // ---------------------------------------------------------------- 3. forcing

        Board VariantBoard(Target t) => new Board(cells, t.Inert);

        bool IsForced(Target t, out Solver solver, out Solver.Result res)
        {
            solver = new Solver(VariantBoard(t), BlockedOf(t));
            res = solver.Solve(1_500_000);
            return res == Solver.Result.NoSolution;
        }

        bool Force(Target t)
        {
            for (int guard = 0; guard < 40; guard++)
            {
                if (IsForced(t, out var solver, out var res)) { t.Forced = true; return true; }
                if (res == Solver.Result.BudgetExceeded) return false;

                var off = new List<int>();
                foreach (var c in solver.SolutionCells)
                    if ((walkMask & (1L << c)) == 0 && cells[c].Type == CellType.Empty) off.Add(c);
                if (off.Count == 0) return false; // bypass only uses intended cells: can't force

                int cell = off[rng.Next(off.Count)];
                bool placed = false;
                if (recipe.HasDir && decoys < recipe.DecoyPipes && rng.NextDouble() < 0.5)
                {
                    for (int k = 0; k < 8 && !placed; k++)
                    {
                        cells[cell] = Cell.Pipe(rng.Next(2) == 0 ? PipeShape.Straight : PipeShape.Corner, rng.Next(4));
                        if (!Replays(cells, solver.SolutionDirs.ToArray(), BlockedOf(t), t.Inert, false))
                            placed = true;
                    }
                    if (placed) decoys++;
                }
                if (!placed) { cells[cell] = Cell.Of(CellType.Wall); walls++; }
                if (walls > recipe.MaxForceWalls) return false;
            }
            return false;
        }

        // ---------------------------------------------------------------- 4. prune

        void Prune(List<Target> targets)
        {
            var blockers = new List<int>();
            for (int c = 0; c < Nc; c++)
                if ((walkMask & (1L << c)) == 0 && (cells[c].Type == CellType.Wall || cells[c].Type == CellType.Directional))
                    blockers.Add(c);
            Shuffle(blockers);

            foreach (var c in blockers)
            {
                var saved = cells[c];
                cells[c] = default;
                bool ok = true;
                foreach (var t in targets)
                {
                    if (!t.Forced) continue;
                    if (!IsForced(t, out _, out _)) { ok = false; break; }
                }
                if (ok)
                {
                    if (saved.Type == CellType.Wall) walls--; else decoys--;
                }
                else cells[c] = saved;
            }
        }

        long BlockedOf(Target t) => t.Blocked | (t.Group != CellType.Empty ? TypeMask(t.Group) : 0);

        long TypeMask(CellType type)
        {
            long m = 0;
            for (int c = 0; c < Nc; c++) if (cells[c].Type == type) m |= 1L << c;
            return m;
        }

        // ---------------------------------------------------------------- 4b. fill

        /// <summary>
        /// Brings the board up to the recipe's density. Decoy rotators can open new routes, so each is re-checked;
        /// pipes and walls on blank off-path cells only remove routes, so they keep every forced group forced.
        /// Cells are picked greedily to keep as many wrong turns (decision points) alive as possible.
        /// </summary>
        void Fill(List<Target> targets, int[] solution)
        {
            decoyRots = 0;
            var forced = targets.FindAll(t => t.Forced);

            // Decoy rotators: traps next to the intended path.
            if (recipe.DecoyRotators > 0)
            {
                var cands = OffPathEmpty();
                Shuffle(cands);
                cands.Sort((a, b) => AdjacentToWalk(b).CompareTo(AdjacentToWalk(a)));
                int tries = 0;
                foreach (var c in cands)
                {
                    if (decoyRots >= recipe.DecoyRotators || ++tries > 6) break;
                    cells[c] = Cell.Of(CellType.Rotator);
                    bool ok = true;
                    foreach (var t in forced)
                        if (!IsForced(t, out _, out _)) { ok = false; break; }
                    if (ok) decoyRots++; else cells[c] = default;
                }
            }

            // Decoy pipes, oriented to tempt.
            while (decoys < recipe.DecoyPipes)
            {
                var cands = OffPathEmpty();
                if (cands.Count == 0) break;
                int bestCell = -1; Cell bestPipe = default; double bestScore = double.MinValue;
                foreach (var c in cands)
                    for (int k = 0; k < 3; k++)
                    {
                        var pipe = Cell.Pipe(rng.Next(2) == 0 ? PipeShape.Straight : PipeShape.Corner, rng.Next(4));
                        cells[c] = pipe;
                        double sc = Density(solution) + rng.NextDouble();
                        cells[c] = default;
                        if (sc > bestScore) { bestScore = sc; bestCell = c; bestPipe = pipe; }
                    }
                cells[bestCell] = bestPipe;
                decoys++;
            }

            // Walls until the blank-cell target is met.
            int need = CountEmpty() - recipe.TargetEmpty;
            while (need-- > 0)
            {
                var cands = OffPathEmpty();
                if (cands.Count == 0) break;
                int bestCell = -1; double bestScore = double.MinValue;
                foreach (var c in cands)
                {
                    cells[c] = Cell.Of(CellType.Wall);
                    double sc = Density(solution) + rng.NextDouble() * 1.5;
                    cells[c] = default;
                    if (sc > bestScore) { bestScore = sc; bestCell = c; }
                }
                cells[bestCell] = Cell.Of(CellType.Wall);
                walls++;
            }
        }

        double Density(int[] solution)
        {
            StageValidator.Measure(cells, solution, out int tempting, out int decisions);
            return tempting + 2.0 * decisions;
        }

        List<int> OffPathEmpty()
        {
            var list = new List<int>();
            for (int c = 0; c < Nc; c++)
                if ((walkMask & (1L << c)) == 0 && cells[c].Type == CellType.Empty) list.Add(c);
            return list;
        }

        int CountEmpty()
        {
            int n = 0;
            foreach (var c in cells) if (c.Type == CellType.Empty) n++;
            return n;
        }

        int AdjacentToWalk(int c)
        {
            int n = 0;
            for (int d = 0; d < 4; d++)
            {
                int nb = Board.Nb[c, d];
                if (nb >= 0 && (walkMask & (1L << nb)) != 0) n++;
            }
            return n;
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>Replays a move list; true if it ends on the finish (with all rewards when required).</summary>
        static bool Replays(Cell[] cs, int[] dirs, long blocked = 0, bool inert = false, bool requireRewards = true)
        {
            var b = new Board(cs, inert);
            int pos = b.Start, entry = -1, rot = 0;
            long visited = 1L << pos;
            for (int i = 0; i < dirs.Length; i++)
            {
                var f = Rules.TryForward(b, pos, entry, rot, visited, dirs[i], blocked);
                if (!f.Ok) return false;
                pos = f.NewPos; entry = f.NewEntry; rot = f.NewRot; visited = f.NewVisited;
                if (f.Finished)
                    return i == dirs.Length - 1 && (!requireRewards || (visited & b.RewardMask) == b.RewardMask);
            }
            return false;
        }

        static long MaskOf(List<int> list)
        {
            long m = 0;
            foreach (var c in list) m |= 1L << c;
            return m;
        }

        void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
