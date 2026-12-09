using System;

namespace GridPuzzle
{
    /// <summary>Which special mechanics a stage uses.</summary>
    [Flags]
    public enum MechanicSet { None = 0, Dir = 1, Rot = 2, Tel = 4 }

    /// <summary>What a stage should contain. Built by the difficulty curve from the stage index.</summary>
    public sealed class StageRecipe
    {
        public const int MinEmpty = 9, MaxEmpty = 15;   // 30%..50% of 30 cells

        public MechanicSet Set = MechanicSet.Dir | MechanicSet.Rot;
        public float Difficulty;          // 0 = easiest, 1 = hardest
        public float TargetRatio = 1f;    // walls / (special + reward cells); lower = harder
        public int TargetEmpty = 12;      // blank cells wanted on the finished board

        public int Rewards = 3;           // 3..6
        public int Directionals = 2;      // pipes on the intended path
        public int Rotators = 0;          // rotators on the intended path
        public int TeleportPairs = 0;
        public int DecoyPipes = 0;        // pipes off the intended path
        public int DecoyRotators = 0;     // rotators off the intended path (traps)
        public int TargetWalls = 6;
        public int MinPath = 16, MaxPath = 21; // cells on the intended path (start, finish, pads included)

        // Limits used while generating; the relax loop loosens them if nothing passes.
        public int MaxForceWalls = 8;
        public float MinForcedRatio = 0.6f;
        public float RatioTolerance = 0.3f;
        public float DecisionFraction = 0.25f;
        public int MinDecisions = 3;

        public bool HasDir => (Set & MechanicSet.Dir) != 0;
        public bool HasRotators => (Set & MechanicSet.Rot) != 0;
        public bool HasTeleports => (Set & MechanicSet.Tel) != 0;
        public int Specials => Rewards + Directionals + Rotators + 2 * TeleportPairs + DecoyPipes + DecoyRotators;

        public override string ToString() =>
            $"{Set} D {Difficulty:0.00} r {TargetRatio:0.00} empty {TargetEmpty} walls {TargetWalls} rewards {Rewards} dir {Directionals}+{DecoyPipes} rot {Rotators}+{DecoyRotators} tp {TeleportPairs} path {MinPath}-{MaxPath}";

        /// <summary>
        /// Difficulty curve (stage number s = index + 1):
        /// stages 1-20 are four teaching bands of 5 stages. Each band introduces a mechanic on an easy stage and
        /// ramps steeply to a challenging "mastery" stage; each band starts and ends a little higher than the last.
        /// Every band ends on a mastery stage above 0.9; band openers stay easy (0.05 / 0.10 / 0.15 / 0.20).
        /// From stage 21 the base ramps fast (0.60 → 0.90 by stage 30), then keeps climbing slowly toward 1.0,
        /// with a 5-stage breather → spike rhythm on top.
        /// </summary>
        public static float DifficultyOf(int index, Random rng)
        {
            int s = index + 1;
            if (s <= 20)
            {
                int band = (s - 1) / 5, pos = (s - 1) % 5;            // band 0..3, position 0..4
                float lo = 0.05f + 0.05f * band, hi = 0.92f + 0.02f * band;
                return lo + (hi - lo) * (float)Math.Pow(pos / 4.0, 1.2);
            }
            double b;
            if (s <= 30)
            {
                double t = (s - 21) / 9.0;
                b = 0.60 + 0.30 * (1 - (1 - t) * (1 - t));
            }
            else b = 0.90 + 0.10 * (1 - Math.Exp(-(s - 30) / 150.0));
            double[] wave = { -0.14, -0.06, 0.0, 0.04, 0.08 };
            double d = b + wave[(s - 21) % 5] + (rng.NextDouble() * 2 - 1) * 0.03;
            return (float)Math.Max(0, Math.Min(1, d));
        }

        public static MechanicSet SetOf(int index, float d, Random rng)
        {
            int s = index + 1;
            if (s <= 5) return MechanicSet.Dir;
            if (s <= 10) return MechanicSet.Dir | MechanicSet.Rot;
            if (s <= 15) return MechanicSet.Tel;
            if (s <= 20) return MechanicSet.Tel | MechanicSet.Dir;
            if (rng.NextDouble() < 0.2 + 0.6 * d) return MechanicSet.Dir | MechanicSet.Rot | MechanicSet.Tel;
            return rng.Next(2) == 0 ? MechanicSet.Dir | MechanicSet.Rot : MechanicSet.Dir | MechanicSet.Tel;
        }

        /// <param name="simple">Skip extra rotators / teleport pairs / decoy rotators (used when generation keeps failing).</param>
        public static StageRecipe ForStage(int index, Random rng, float? difficulty = null, MechanicSet? set = null, bool simple = false)
        {
            int s = index + 1;
            var r = new StageRecipe();
            r.Difficulty = difficulty ?? DifficultyOf(index, rng);
            r.Set = set ?? SetOf(index, r.Difficulty, rng);
            float d = r.Difficulty;

            // Mechanic minimums.
            r.Rewards = 3;
            r.Directionals = r.HasDir ? 2 : 0;
            r.Rotators = r.HasRotators ? 1 : 0;
            r.TeleportPairs = r.HasTeleports ? 1 : 0;
            if (r.HasTeleports)
            {
                if (d > 0.35 && rng.NextDouble() < 0.6 || d > 0.55) r.TeleportPairs = 2;
                if (d > 0.6 && (r.Set == MechanicSet.Tel || rng.NextDouble() < 0.2 + 0.4 * d)) r.TeleportPairs = 3;
            }
            if (r.HasRotators && d > 0.5 && rng.NextDouble() < 0.2 + 0.4 * d) r.Rotators = 2;
            if (simple) { r.TeleportPairs = Math.Min(r.TeleportPairs, 1); r.Rotators = Math.Min(r.Rotators, 1); }

            // Board density: 9..15 blank cells, the rest split by the difficulty ratio.
            r.TargetEmpty = rng.Next(MinEmpty, MaxEmpty + 1);
            r.TargetRatio = 1f + (0.25f - 1f) * d;              // lerp(1.0, 0.25, D)
            // Small mechanic sets can't supply enough specials for a low ratio on a crowded board: leave more cells blank instead.
            int cap = 6 + (r.HasDir ? 8 : 0) + r.Rotators + (r.HasRotators && !simple && d > 0.25 ? 2 : 0) + 2 * r.TeleportPairs;
            while (r.TargetEmpty < MaxEmpty && Math.Round((Board.N - r.TargetEmpty - 2) / (1 + r.TargetRatio)) > cap) r.TargetEmpty++;
            int budget = Board.N - r.TargetEmpty - 2;            // walls + specials
            int specials = (int)Math.Round(budget / (1 + r.TargetRatio));

            // Trim optional extras if the minimums already overshoot.
            while (r.Specials > specials && r.TeleportPairs > 1) r.TeleportPairs--;
            while (r.Specials > specials && r.Rotators > 1) r.Rotators--;

            // Share out the remaining special cells.
            for (int guard = 0; guard < 64 && r.Specials < specials; guard++)
            {
                // Harder stages lean toward more rewards (each one a detour or a lure) and more decoys.
                if (rng.NextDouble() < 0.35 + 0.35 * d && r.Rewards < 6) { r.Rewards++; continue; }
                int pick = rng.Next(5);
                if (pick <= 1 && r.HasDir && r.Directionals < 5) r.Directionals++;
                else if (pick == 2 && r.HasDir && r.DecoyPipes < 3) r.DecoyPipes++;
                else if (pick == 3 && !simple && r.HasRotators && r.DecoyRotators < 2 && d > 0.25) r.DecoyRotators++;
                else if (pick == 4 && r.Rewards < 6) r.Rewards++;
                else if (!CanGrow(r, d)) break;
            }
            r.TargetWalls = budget - r.Specials;
            r.MaxForceWalls = r.TargetWalls + 2;

            // Path: fits every on-path cell plus 3 blank ones, leaves room off-path for walls, decoys and 2+ blank cells.
            int onPath = 2 + r.Rewards + r.Directionals + r.Rotators + 2 * r.TeleportPairs;
            int maxLen = Board.N - r.TargetWalls - r.DecoyPipes - r.DecoyRotators - 2;
            r.MinPath = onPath + 3;
            r.MaxPath = Math.Max(r.MinPath, Math.Min(maxLen, 25));
            return r;
        }

        static bool CanGrow(StageRecipe r, float d) =>
            r.Rewards < 6 || (r.HasDir && (r.Directionals < 5 || r.DecoyPipes < 3)) || (r.HasRotators && r.DecoyRotators < 2 && d > 0.25);
    }
}
