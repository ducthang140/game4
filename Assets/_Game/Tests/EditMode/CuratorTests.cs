using System.Linq;
using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class CuratorTests
    {
        static bool Replays(Cell[] cells, int[] dirs, int t)
        {
            var ps = new PlayState(new Board(cells));
            foreach (var d in dirs)
                if (ps.Move(StageCurator.TransformDir(d, t)) == MoveKind.Blocked) return false;
            return ps.IsFinished && ps.RewardsCollected == ps.Board.RewardCount;
        }

        [Test]
        public void Symmetries_KeepStagesSolvable()
        {
            // Rotate 180° keeps clockwise rotation, so it works on every stage; mirrors only on stages without rotators.
            for (int i = 0; i < 30; i++)
            {
                var s = StageGenerator.Generate(i, 900 + i);
                bool hasRot = s.CountOf(CellType.Rotator) > 0;
                for (int t = 0; t < 4; t++)
                {
                    if (hasRot && (t == 1 || t == 2)) continue;
                    Assert.IsTrue(Replays(StageCurator.Transform(s.Cells, t), s.Solution, t), $"stage {i + 1} symmetry {t}");
                }
            }
        }

        [Test]
        public void MirroredOrRotatedCopy_IsANearDuplicate()
        {
            var s = StageGenerator.Generate(3, 77);
            for (int t = 1; t < 4; t++)
            {
                var copy = s.Clone();
                copy.Cells = StageCurator.Transform(s.Cells, t);
                Assert.AreEqual(0, StageCurator.SymmetricDistance(copy, s), $"symmetry {t}");
            }
            var other = StageGenerator.Generate(40, 78);
            Assert.Greater(StageCurator.SymmetricDistance(other, s), StageCurator.NearDuplicateCells);
        }

        [Test]
        public void CuratedList_HasNoWeakOrDuplicateStages()
        {
            var report = new StageCurator.Report();
            var stages = StageCurator.Build(60, 3, report);
            Assert.AreEqual(60, stages.Length);
            for (int i = 0; i < stages.Length; i++)
            {
                Assert.IsNull(StageValidator.Validate(stages[i]), $"stage {i + 1}");
                Assert.IsNull(StageCurator.Weakness(stages[i]), $"stage {i + 1}");
                for (int j = 0; j < i; j++)
                {
                    Assert.Greater(StageCurator.SymmetricDistance(stages[i], stages[j]), StageCurator.NearDuplicateCells, $"stages {j + 1} & {i + 1}");
                    Assert.Greater(StageCurator.SymmetricSilhouetteDistance(stages[i], stages[j]), StageCurator.NearDuplicateSilhouette, $"stages {j + 1} & {i + 1}");
                }
            }
            Assert.AreEqual(0, report.Unfilled);
        }
    }
}
