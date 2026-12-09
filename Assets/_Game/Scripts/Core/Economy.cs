namespace GridPuzzle
{
    /// <summary>
    /// Coins for clearing a stage: one per reward collected (walked over or claimed), times a multiplier
    /// that grows with consecutive perfect clears (all rewards): 1st perfect x1, 2nd x2 ... 5th and later x5.
    /// A non-perfect clear pays x1 and resets the streak.
    /// </summary>
    public static class Economy
    {
        public const int MaxMultiplier = 5;

        public struct Payout
        {
            public int Coins;
            public int Multiplier;
            public int NewStreak;
            public bool Perfect;
        }

        public static int Multiplier(int streak) => streak < 1 ? 1 : streak > MaxMultiplier ? MaxMultiplier : streak;

        /// <summary>got/total = rewards collected / rewards on the stage; streak = perfect clears in a row before this one.</summary>
        public static Payout ForClear(int got, int total, int streak)
        {
            var p = new Payout();
            if (total <= 0)
            {
                // Nothing to collect: pays nothing and leaves the streak alone.
                p.Multiplier = Multiplier(streak);
                p.NewStreak = streak;
                return p;
            }
            p.Perfect = got >= total;
            p.NewStreak = p.Perfect ? streak + 1 : 0;
            p.Multiplier = p.Perfect ? Multiplier(p.NewStreak) : 1;
            p.Coins = got * p.Multiplier;
            return p;
        }
    }
}
