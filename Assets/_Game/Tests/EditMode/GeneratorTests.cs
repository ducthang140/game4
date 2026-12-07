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
                Assert.IsNull(StageValidator.Validate(s, 9), $"stage {i}:\n{s.ToAscii()}");
                int rewards = s.CountOf(CellType.Reward);
                Assert.That(rewards, Is.InRange(3, 6), $"stage {i}");
            }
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
