using System;

namespace GridPuzzle
{
    /// <summary>
    /// The daily stage calendar. Every calendar date (month + day) maps to one fixed stage, the same every year;
    /// 29 Feb has its own slot. The day rolls over at 03:00 UTC+7 for every player.
    /// Difficulty follows a 7-day rhythm on that fixed calendar (1 Jan is day 1 of the cycle), easy → hard.
    /// </summary>
    public static class DailySchedule
    {
        public const int Days = 366;
        public const int StageIndexForRules = 40;   // dailies use post-tutorial (plateau) generation rules

        /// <summary>Hours added to UTC to get the "game day": UTC+7, minus the 3-hour reset offset.</summary>
        public const int ResetOffsetHours = 7 - 3;

        static readonly float[] Rhythm = { 0.60f, 0.67f, 0.74f, 0.81f, 0.88f, 0.94f, 1.00f };

        /// <summary>The current daily's date: the day changes at 03:00 UTC+7.</summary>
        public static DateTime Today(DateTime utcNow) => utcNow.AddHours(ResetOffsetHours).Date;

        /// <summary>0..365, identical in every year (counted on a leap year so 29 Feb is always slot 59).</summary>
        public static int DayIndex(int month, int day) => new DateTime(2000, month, day).DayOfYear - 1;

        public static int DayIndex(DateTime date) => DayIndex(date.Month, date.Day);

        /// <summary>The calendar date (in a leap year) of a day index.</summary>
        public static DateTime DateOf(int dayIndex) => new DateTime(2000, 1, 1).AddDays(((dayIndex % Days) + Days) % Days);

        /// <summary>Position in the weekly rhythm, 0 (easiest) .. 6 (hardest).</summary>
        public static int Cycle(int dayIndex) => dayIndex % 7;

        public static float Difficulty(int dayIndex) => Rhythm[Cycle(dayIndex)];

        /// <summary>Generator seed: depends only on the month and day (and the bake seed).</summary>
        public static int Seed(int month, int day, int bakeSeed) => unchecked(bakeSeed * 1_000_003 + 7_000_000 + month * 100 + day);

        public static int Seed(int dayIndex, int bakeSeed)
        {
            var d = DateOf(dayIndex);
            return Seed(d.Month, d.Day, bakeSeed);
        }

        /// <summary>Generates the daily stage for a day index (attempt <paramref name="round"/> &gt; 0 = a curation retry).</summary>
        public static StageData Generate(int dayIndex, int bakeSeed, int round = 0) =>
            StageGenerator.Generate(StageIndexForRules, unchecked(Seed(dayIndex, bakeSeed) + round * 10_000_000), StageCurator.CandidatesFor(round), Difficulty(dayIndex));

        /// <summary>yyyymmdd, for saving which daily was cleared.</summary>
        public static int Stamp(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;

        /// <summary>Longest streak shown; after a full run the streak starts over.</summary>
        public const int MaxStreak = 7;

        static bool ClearedYesterday(int lastStamp, DateTime today) => lastStamp == Stamp(today.Date.AddDays(-1));

        /// <summary>The streak after clearing today's daily: +1 if yesterday's was cleared (and the run isn't full), else 1.</summary>
        public static int NextStreak(int lastStamp, int streak, DateTime today) =>
            ClearedYesterday(lastStamp, today) && streak >= 0 && streak < MaxStreak ? streak + 1 : 1;

        /// <summary>
        /// Streak to display: today's if cleared today; yesterday's if the run is still alive; 0 after a missed day
        /// or the day after a full 7-day run.
        /// </summary>
        public static int ShownStreak(int lastStamp, int streak, DateTime today)
        {
            streak = Math.Max(0, Math.Min(MaxStreak, streak));
            if (lastStamp == Stamp(today.Date)) return streak;
            if (ClearedYesterday(lastStamp, today) && streak < MaxStreak) return streak;
            return 0;
        }
    }
}
