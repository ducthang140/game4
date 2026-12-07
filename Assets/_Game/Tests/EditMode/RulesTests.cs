using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class RulesTests
    {
        static int I(int x, int y) => y * Board.W + x;

        static StageData Empty(int sx, int sy, int fx, int fy)
        {
            var s = new StageData();
            s.Cells[I(sx, sy)] = Cell.Of(CellType.Start);
            s.Cells[I(fx, fy)] = Cell.Of(CellType.Finish);
            return s;
        }

        const int U = 0, R = 1, D = 2, L = 3;

        /// <summary>The second reference screenshot (initial state), solved with the path shown in the first.</summary>
        static StageData Reference()
        {
            var s = Empty(1, 0, 5, 4);
            s.Cells[I(3, 0)] = Cell.Of(CellType.Wall);
            s.Cells[I(4, 0)] = Cell.Of(CellType.Reward);
            s.Cells[I(5, 0)] = Cell.Of(CellType.Rotator);
            s.Cells[I(2, 1)] = Cell.Of(CellType.Wall);
            s.Cells[I(3, 1)] = Cell.Of(CellType.Reward);
            s.Cells[I(0, 2)] = Cell.Of(CellType.Reward);
            s.Cells[I(1, 2)] = Cell.Of(CellType.Rotator);
            s.Cells[I(2, 2)] = Cell.Pipe(PipeShape.Straight, 1);
            s.Cells[I(3, 2)] = Cell.Of(CellType.Reward);
            s.Cells[I(5, 2)] = Cell.Pipe(PipeShape.Corner, 1); // right + down
            s.Cells[I(2, 3)] = Cell.Of(CellType.Wall);
            s.Cells[I(1, 4)] = Cell.Pipe(PipeShape.Straight, 0); // vertical
            s.Cells[I(4, 4)] = Cell.Of(CellType.Wall);
            return s;
        }

        static readonly int[] ReferencePath = { L, D, D, R, D, L, D, R, R, R, U, U, U, R, U, R, D, D, L, D, R, D };

        [Test]
        public void ReferenceStage_TracedPathClearsWithAllRewards()
        {
            var ps = new PlayState(new Board(Reference()));
            for (int k = 0; k < ReferencePath.Length; k++)
                Assert.AreNotEqual(MoveKind.Blocked, ps.Move(ReferencePath[k]), $"move {k} blocked");
            Assert.IsTrue(ps.IsFinished);
            Assert.AreEqual(4, ps.RewardsCollected);
            Assert.AreEqual(2, ps.Rotations);
            // Visited pipe keeps the orientation it was crossed with (horizontal after 1 rotation).
            Assert.AreEqual(1, ps.EffectiveOrientation(I(1, 4)) & 1);
            // Unvisited pipe follows both rotations: horizontal + 180° = horizontal.
            Assert.AreEqual(1, ps.EffectiveOrientation(I(2, 2)) & 1);
        }

        [Test]
        public void ReferenceStage_SolverFindsSolution()
        {
            var solver = new Solver(new Board(Reference()));
            Assert.AreEqual(Solver.Result.Solved, solver.Solve());
            var ps = new PlayState(new Board(Reference()));
            foreach (var d in solver.SolutionDirs) ps.Move(d);
            Assert.IsTrue(ps.IsFinished);
            Assert.AreEqual(4, ps.RewardsCollected);
        }

        [Test]
        public void Directional_EnterAndExitOnlyThroughOpenings()
        {
            var s = Empty(0, 0, 5, 4);
            s.Cells[I(1, 0)] = Cell.Pipe(PipeShape.Straight, 1); // horizontal
            s.Cells[I(0, 1)] = Cell.Pipe(PipeShape.Straight, 1); // horizontal, below start
            var ps = new PlayState(new Board(s));
            Assert.AreEqual(MoveKind.Blocked, ps.Move(D), "can't enter a horizontal pipe from above");
            Assert.AreEqual(MoveKind.Moved, ps.Move(R));
            Assert.AreEqual(MoveKind.Blocked, ps.Move(D), "can't leave a horizontal pipe downward");
            Assert.AreEqual(MoveKind.Moved, ps.Move(R));
            Assert.AreEqual(I(2, 0), ps.Position);
        }

        [Test]
        public void Corner_TurnsTheRoute()
        {
            var s = Empty(0, 0, 5, 4);
            s.Cells[I(1, 0)] = Cell.Pipe(PipeShape.Corner, 2); // down + left
            var ps = new PlayState(new Board(s));
            Assert.AreEqual(MoveKind.Moved, ps.Move(R));
            Assert.AreEqual(MoveKind.Blocked, ps.Move(R));
            Assert.AreEqual(MoveKind.Moved, ps.Move(D));
        }

        [Test]
        public void Rotator_RotatesUnvisitedPipes_AndBacktrackUndoes()
        {
            var s = Empty(0, 1, 5, 4);
            s.Cells[I(1, 1)] = Cell.Of(CellType.Rotator);
            s.Cells[I(3, 0)] = Cell.Pipe(PipeShape.Straight, 0);
            s.Cells[I(4, 0)] = Cell.Pipe(PipeShape.Corner, 3);
            var ps = new PlayState(new Board(s));
            Assert.AreEqual(MoveKind.Moved, ps.Move(R));
            Assert.AreEqual(1, ps.Rotations);
            Assert.AreEqual(1, ps.EffectiveOrientation(I(3, 0)));
            Assert.AreEqual(0, ps.EffectiveOrientation(I(4, 0)));
            Assert.AreEqual(MoveKind.Backtracked, ps.Move(L));
            Assert.AreEqual(0, ps.Rotations);
            Assert.AreEqual(0, ps.EffectiveOrientation(I(3, 0)));
            Assert.AreEqual(3, ps.EffectiveOrientation(I(4, 0)));
        }

        [Test]
        public void Trail_BlocksReentry_ButBacktrackIsUnlimited()
        {
            var s = Empty(0, 0, 5, 4);
            var ps = new PlayState(new Board(s));
            ps.Move(R); ps.Move(D); ps.Move(L); // (0,1)
            Assert.AreEqual(MoveKind.Blocked, ps.Move(U), "start is on the trail");
            Assert.AreEqual(MoveKind.Backtracked, ps.Move(R));
            Assert.AreEqual(MoveKind.Backtracked, ps.Move(U));
            Assert.AreEqual(MoveKind.Backtracked, ps.Move(L));
            Assert.AreEqual(I(0, 0), ps.Position);
            Assert.AreEqual(MoveKind.Blocked, ps.Move(U));
        }

        [Test]
        public void Walls_CannotBeEntered()
        {
            var s = Empty(0, 0, 5, 4);
            s.Cells[I(1, 0)] = Cell.Of(CellType.Wall);
            var ps = new PlayState(new Board(s));
            Assert.AreEqual(MoveKind.Blocked, ps.Move(R));
        }

        [Test]
        public void Teleport_MovesToPartner_UndoOnlyAfterLeavingPad()
        {
            var s = Empty(0, 0, 5, 0);
            s.Cells[I(1, 0)] = Cell.Pad(0);
            s.Cells[I(4, 4)] = Cell.Pad(0);
            s.Cells[I(3, 4)] = Cell.Of(CellType.Wall);
            var ps = new PlayState(new Board(s));
            Assert.AreEqual(MoveKind.Teleported, ps.Move(R));
            Assert.AreEqual(I(4, 4), ps.Position);
            Assert.IsTrue(ps.IsVisited(I(1, 0)) && ps.IsVisited(I(4, 4)));

            // Standing on the arrival pad: the reverse input does not undo the teleport.
            Assert.AreEqual(MoveKind.Blocked, ps.Move(L));
            Assert.AreEqual(I(4, 4), ps.Position);

            // Step off, then backtrack onto the pad: straight back to the cell before pad A.
            Assert.AreEqual(MoveKind.Moved, ps.Move(U));
            Assert.AreEqual(MoveKind.Backtracked, ps.Move(D));
            Assert.AreEqual(I(0, 0), ps.Position);
            Assert.IsFalse(ps.IsVisited(I(1, 0)) || ps.IsVisited(I(4, 4)));
        }

        [Test]
        public void Rewards_UncollectWhenBacktracked()
        {
            var s = Empty(0, 0, 5, 4);
            s.Cells[I(1, 0)] = Cell.Of(CellType.Reward);
            var ps = new PlayState(new Board(s));
            ps.Move(R);
            Assert.AreEqual(1, ps.RewardsCollected);
            ps.Move(L);
            Assert.AreEqual(0, ps.RewardsCollected);
        }
    }
}
