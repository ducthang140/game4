using System;
using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class DailyTests
    {
        [Test]
        public void DayIndex_IsFixedPerCalendarDate()
        {
            Assert.AreEqual(0, DailySchedule.DayIndex(1, 1));
            Assert.AreEqual(59, DailySchedule.DayIndex(2, 29));
            Assert.AreEqual(60, DailySchedule.DayIndex(3, 1));
            Assert.AreEqual(365, DailySchedule.DayIndex(12, 31));
            // Leap and non-leap years agree.
            Assert.AreEqual(DailySchedule.DayIndex(new DateTime(2027, 3, 1)), DailySchedule.DayIndex(new DateTime(2028, 3, 1)));
            Assert.AreEqual(DailySchedule.DayIndex(new DateTime(2026, 12, 9)), DailySchedule.DayIndex(new DateTime(2031, 12, 9)));
            for (int i = 0; i < DailySchedule.Days; i++) Assert.AreEqual(i, DailySchedule.DayIndex(DailySchedule.DateOf(i)));
        }

        [Test]
        public void Seed_DependsOnlyOnMonthAndDay()
        {
            Assert.AreEqual(DailySchedule.Seed(12, 9, 1), DailySchedule.Seed(DailySchedule.DayIndex(new DateTime(2030, 12, 9)), 1));
            Assert.AreNotEqual(DailySchedule.Seed(12, 9, 1), DailySchedule.Seed(12, 10, 1));
        }

        [Test]
        public void Difficulty_FollowsAWeeklyRhythm()
        {
            for (int i = 0; i + 7 < DailySchedule.Days; i++)
                Assert.AreEqual(DailySchedule.Difficulty(i), DailySchedule.Difficulty(i + 7));
            for (int c = 1; c < 7; c++)
                Assert.Greater(DailySchedule.Difficulty(c), DailySchedule.Difficulty(c - 1), "the week ramps up");
            Assert.GreaterOrEqual(DailySchedule.Difficulty(0), 0.6f, "dailies match the post-20 campaign");
        }

        [Test]
        public void Today_RollsOverAt3amUtcPlus7()
        {
            // 02:59 on 10 Dec in UTC+7 is 19:59 UTC on 9 Dec: still the 9 Dec daily.
            Assert.AreEqual(new DateTime(2026, 12, 9), DailySchedule.Today(new DateTime(2026, 12, 9, 19, 59, 0, DateTimeKind.Utc)));
            Assert.AreEqual(new DateTime(2026, 12, 10), DailySchedule.Today(new DateTime(2026, 12, 9, 20, 0, 0, DateTimeKind.Utc)));
            Assert.AreEqual(new DateTime(2026, 12, 31), DailySchedule.Today(new DateTime(2026, 12, 31, 19, 59, 59, DateTimeKind.Utc)));
            Assert.AreEqual(new DateTime(2027, 1, 1), DailySchedule.Today(new DateTime(2026, 12, 31, 20, 0, 0, DateTimeKind.Utc)));
        }

        [Test]
        public void Streak_GrowsResetsAfterSevenOrAMiss()
        {
            int last = 0, streak = 0;
            var day = new DateTime(2026, 12, 27);   // runs across 31 Dec -> 1 Jan
            for (int n = 1; n <= 7; n++, day = day.AddDays(1))
            {
                streak = DailySchedule.NextStreak(last, streak, day);
                last = DailySchedule.Stamp(day);
                Assert.AreEqual(n, streak, $"day {n}");
                Assert.AreEqual(n, DailySchedule.ShownStreak(last, streak, day), "shown on the day of the clear");
                if (n < 7) Assert.AreEqual(n, DailySchedule.ShownStreak(last, streak, day.AddDays(1)), "still alive the next day");
            }
            // day is now the 8th day: a full run shows 0 and starts over at 1.
            Assert.AreEqual(0, DailySchedule.ShownStreak(last, streak, day));
            Assert.AreEqual(1, DailySchedule.NextStreak(last, streak, day));

            // A missed day resets.
            var d0 = new DateTime(2027, 3, 1);
            int s3 = 3, stamp = DailySchedule.Stamp(d0);
            Assert.AreEqual(0, DailySchedule.ShownStreak(stamp, s3, d0.AddDays(2)));
            Assert.AreEqual(1, DailySchedule.NextStreak(stamp, s3, d0.AddDays(2)));
            Assert.AreEqual(4, DailySchedule.NextStreak(stamp, s3, d0.AddDays(1)));
            Assert.AreEqual(1, DailySchedule.NextStreak(0, 0, d0), "first ever clear");
            Assert.AreEqual(0, DailySchedule.ShownStreak(0, 0, d0));
        }

        [Test]
        public void DailyStages_AreValidAndDeterministic()
        {
            for (int i = 340; i < 354; i++)
            {
                var s = DailySchedule.Generate(i, 1);
                Assert.IsNull(StageValidator.Validate(s), $"day {i}: {StageValidator.Validate(s)}");
                Assert.AreEqual(DailySchedule.Difficulty(i), s.Difficulty, 1e-4f);
                Assert.AreEqual(s.ToAscii(), DailySchedule.Generate(i, 1).ToAscii(), "same date gives the same stage");
            }
        }
    }
}
