using System.Threading.Tasks;
using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class GeneratorTests
    {
        [Test]
        public void GeneratedStages_MeetAllDesignRules()
        {
            const int count = 120;
            var stages = new StageData[count];
            Parallel.For(0, count, i => stages[i] = StageGenerator.Generate(i, 7000 + i));
            for (int i = 0; i < count; i++)
            {
                var s = stages[i];
                Assert.IsNotNull(s, $"stage {i}");
                Assert.IsNull(StageValidator.Validate(s), $"stage {i + 1}:\n{s.ToAscii()}");
                Assert.That(s.CountOf(CellType.Reward), Is.InRange(3, 6), $"stage {i + 1}");
                Assert.That(s.CountOf(CellType.Empty), Is.InRange(StageRecipe.MinEmpty, StageRecipe.MaxEmpty), $"stage {i + 1}");
                Assert.AreEqual((int)ExpectedSet(i, (MechanicSet)s.Set), s.Set, $"stage {i + 1} mechanics");
            }
        }

        static MechanicSet ExpectedSet(int index, MechanicSet actual)
        {
            int s = index + 1;
            if (s <= 5) return MechanicSet.Dir;
            if (s <= 10) return MechanicSet.Dir | MechanicSet.Rot;
            if (s <= 15) return MechanicSet.Tel;
            if (s <= 20) return MechanicSet.Tel | MechanicSet.Dir;
            // From stage 21: directionals plus at least one other mechanic.
            Assert.IsTrue((actual & MechanicSet.Dir) != 0 && (actual & (MechanicSet.Rot | MechanicSet.Tel)) != 0, $"stage {s}: {actual}");
            return actual;
        }

        [Test]
        public void DifficultyCurve_RampsFastAfter20_ThenKeepsClimbing()
        {
            var rng = new System.Random(3);
            float Avg(int from, int to)
            {
                float sum = 0;
                for (int s = from; s <= to; s++) sum += StageRecipe.DifficultyOf(s - 1, rng);
                return sum / (to - from + 1);
            }
            float b1 = Avg(1, 5), b2 = Avg(6, 10), b3 = Avg(11, 15), b4 = Avg(16, 20);
            Assert.That(b1 < b2 && b2 < b3 && b3 < b4, $"bands {b1} {b2} {b3} {b4}");
            float r21 = Avg(21, 30), r31 = Avg(31, 60), r61 = Avg(61, 200), r201 = Avg(201, 500);
            Assert.That(r21 < r31 && r31 < r61 && r61 < r201, $"post-20 {r21} {r31} {r61} {r201}");
            Assert.Greater(r21, 0.7f, "fast ramp after the tutorial");
            Assert.Greater(r31, 0.85f, "much harder than the old 0.82 plateau");
            // Still has ups and downs (breather vs spike in each 5-stage group).
            Assert.Greater(StageRecipe.DifficultyOf(44, rng) - StageRecipe.DifficultyOf(40, rng), 0.12f);
        }

        [Test]
        public void TeachingBands_RampSteeplyToAMasteryStage()
        {
            var rng = new System.Random(5);
            float prevFinale = 0;
            for (int band = 0; band < 4; band++)
            {
                float prev = -1;
                for (int pos = 0; pos < 5; pos++)
                {
                    float d = StageRecipe.DifficultyOf(band * 5 + pos, rng);
                    Assert.Greater(d, prev, $"stage {band * 5 + pos + 1}");
                    prev = d;
                }
                float first = StageRecipe.DifficultyOf(band * 5, rng);
                Assert.AreEqual(0.05f + 0.05f * band, first, 1e-4f, $"band {band + 1} opener stays easy");
                Assert.Greater(prev, 0.9f, $"band {band + 1} mastery stage");
                Assert.Greater(prev, prevFinale, $"band {band + 1} finale should top the previous one");
                prevFinale = prev;
            }
        }

        [Test]
        public void LowerRatio_MeansHarder()
        {
            var rng = new System.Random(9);
            var easy = StageRecipe.ForStage(20, rng, 0.1f, MechanicSet.Dir | MechanicSet.Rot);
            var hard = StageRecipe.ForStage(20, rng, 0.9f, MechanicSet.Dir | MechanicSet.Rot);
            Assert.Greater(easy.TargetRatio, hard.TargetRatio);
        }

        [Test]
        public void Generation_IsDeterministicPerSeed()
        {
            var a = StageGenerator.Generate(5, 42);
            var b = StageGenerator.Generate(5, 42);
            Assert.AreEqual(a.ToAscii(), b.ToAscii());
            CollectionAssert.AreEqual(a.Solution, b.Solution);
        }

        [Test]
        public void IntendedSolution_ReplaysThroughPlayState()
        {
            for (int i = 0; i < 20; i++)
            {
                var s = StageGenerator.Generate(i, 500 + i);
                var ps = new PlayState(new Board(s));
                foreach (var d in s.Solution) Assert.AreNotEqual(MoveKind.Blocked, ps.Move(d));
                Assert.IsTrue(ps.IsFinished);
                Assert.AreEqual(s.CountOf(CellType.Reward), ps.RewardsCollected);
            }
        }
    }
}
