using System;

namespace GridPuzzle
{
    /// <summary>What a stage should contain. Built by the difficulty ramp from the stage index.</summary>
    public sealed class StageRecipe
    {
        public int Rewards = 3;            // 3..6
        public int Directionals = 2;       // on the intended path
        public int Rotators = 0;
        public int TeleportPairs = 0;
        public int MinPath = 16, MaxPath = 21; // cells on the intended path (start, finish, pads included)
        public int MaxWalls = 7;
        public int MaxDecoys = 2;
        public float MinForcedRatio = 0.6f;

        public bool HasRotators => Rotators > 0;
        public bool HasTeleports => TeleportPairs > 0;

        public override string ToString() =>
            $"rewards {Rewards}, dir {Directionals}, rot {Rotators}, tp {TeleportPairs}, path {MinPath}-{MaxPath}";

        /// <summary>Difficulty ramp: stage index 0 = first stage.</summary>
        public static StageRecipe ForStage(int index, Random rng)
        {
            var r = new StageRecipe();
            // Mechanic set: Dir+Rot, Dir+Tel, or Dir+Rot+Tel (rotators/teleports never without directionals).
            int set;
            if (index < 4) set = index % 2;                     // alternate the two simple sets first
            else if (index < 10) set = rng.Next(3) == 0 ? 2 : rng.Next(2);
            else set = rng.Next(5) < 2 ? rng.Next(2) : 2;
            r.Rotators = set == 1 ? 0 : 1;
            r.TeleportPairs = set == 0 ? 0 : 1;
            if (r.Rotators > 0 && index >= 20 && rng.NextDouble() < 0.4) r.Rotators = 2;
            if (r.TeleportPairs > 0 && index >= 25 && rng.NextDouble() < 0.35) r.TeleportPairs = 2;

            r.Rewards = Math.Min(6, 3 + index / 12 + (rng.NextDouble() < 0.35 ? 1 : 0));
            r.Directionals = 2 + (index >= 8 ? 1 : 0) + (index >= 30 && rng.NextDouble() < 0.5 ? 1 : 0);
            r.MinPath = Math.Min(21, 16 + index / 8);
            r.MaxPath = Math.Min(26, r.MinPath + 5);
            return r;
        }
    }
}
