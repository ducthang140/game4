using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class GadgetTests
    {
        static int I(int x, int y) => y * Board.W + x;
        const int U = 0, R = 1, D = 2, L = 3;

        /// <summary>Start top-left, finish bottom-right, a few specials.</summary>
        static Cell[] Layout()
        {
            var c = new Cell[Board.N];
            c[I(0, 0)] = Cell.Of(CellType.Start);
            c[I(5, 4)] = Cell.Of(CellType.Finish);
            c[I(2, 0)] = Cell.Of(CellType.Reward);
            c[I(3, 0)] = Cell.Of(CellType.Wall);
            c[I(0, 2)] = Cell.Of(CellType.Rotator);
            c[I(1, 2)] = Cell.Pipe(PipeShape.Straight, 1);
            c[I(4, 2)] = Cell.Pad(0);
            c[I(4, 4)] = Cell.Pad(0);
            c[I(5, 0)] = Cell.Of(CellType.Reward);
            return c;
        }

        [Test]
        public void UnlockStages()
        {
            Assert.AreEqual(0, Gadgets.UnlockStage(GadgetType.Claim));
            Assert.AreEqual(10, Gadgets.UnlockStage(GadgetType.Teleport));
            Assert.AreEqual(20, Gadgets.UnlockStage(GadgetType.Clear));
        }

        [Test]
        public void ClearEligibility()
        {
            var p = new PlayState(new Board(Layout()));
            p.Move(R); // (1,0) visited
            Assert.IsFalse(Gadgets.CanClear(p, I(0, 0)), "start");
            Assert.IsFalse(Gadgets.CanClear(p, I(5, 4)), "finish");
            Assert.IsFalse(Gadgets.CanClear(p, I(2, 0)), "reward");
            Assert.IsFalse(Gadgets.CanClear(p, I(1, 0)), "empty / visited");
            Assert.IsFalse(Gadgets.CanClear(p, I(2, 3)), "empty");
            Assert.IsTrue(Gadgets.CanClear(p, I(3, 0)), "wall");
            Assert.IsTrue(Gadgets.CanClear(p, I(0, 2)), "rotator");
            Assert.IsTrue(Gadgets.CanClear(p, I(1, 2)), "pipe");
            Assert.IsTrue(Gadgets.CanClear(p, I(4, 2)), "pad");
        }

        [Test]
        public void ClearingPadClearsPartner()
        {
            var c = Gadgets.ApplyClear(Layout(), I(4, 2));
            Assert.AreEqual(CellType.Empty, c[I(4, 2)].Type);
            Assert.AreEqual(CellType.Empty, c[I(4, 4)].Type);
            Assert.AreEqual(CellType.Teleport, Layout()[I(4, 2)].Type, "input untouched");
        }

        [Test]
        public void PadEligibility()
        {
            var p = new PlayState(new Board(Layout()));
            p.Move(D); // (0,1) visited
            Assert.IsTrue(Gadgets.CanPlacePad(p, I(2, 3)));
            Assert.IsFalse(Gadgets.CanPlacePad(p, I(2, 3), I(2, 3)), "same cell as first pad");
            Assert.IsFalse(Gadgets.CanPlacePad(p, I(0, 1)), "visited");
            Assert.IsFalse(Gadgets.CanPlacePad(p, I(3, 0)), "wall");
            Assert.IsFalse(Gadgets.CanPlacePad(p, I(4, 2)), "existing pad");
            Assert.IsFalse(Gadgets.CanPlacePad(p, I(2, 0)), "reward");
        }

        [Test]
        public void NewPadsUseFreePairAndTeleport()
        {
            var c = Gadgets.ApplyPads(Layout(), I(1, 0), I(2, 4));
            Assert.AreEqual(1, c[I(1, 0)].Pair);
            Assert.AreEqual(1, c[I(2, 4)].Pair);
            var p = new PlayState(new Board(c));
            Assert.AreEqual(MoveKind.Teleported, p.Move(R));
            Assert.AreEqual(I(2, 4), p.Position);
        }

        [Test]
        public void ClaimCountsOnce()
        {
            var p = new PlayState(new Board(Layout()));
            Assert.IsTrue(Gadgets.CanClaim(p, I(2, 0)));
            p.Claim(I(2, 0));
            Assert.IsFalse(Gadgets.CanClaim(p, I(2, 0)), "already claimed");
            Assert.AreEqual(1, p.RewardsCollected);
            p.Move(R); p.Move(R); // walk over the claimed reward
            Assert.AreEqual(1, p.RewardsCollected);
            Assert.IsFalse(Gadgets.CanClaim(p, I(2, 0)));
            p.Reset();
            Assert.AreEqual(0, p.RewardsCollected);
            Assert.IsFalse(p.IsClaimed(I(2, 0)));
        }

        [Test]
        public void ClaimSkipsVisitedRewards()
        {
            var p = new PlayState(new Board(Layout()));
            p.Move(R); p.Move(R);
            Assert.IsFalse(Gadgets.CanClaim(p, I(2, 0)));
            Assert.IsTrue(Gadgets.CanClaim(p, I(5, 0)));
            Assert.IsFalse(Gadgets.CanClaim(p, I(3, 0)), "not a reward");
        }

        [Test]
        public void RebaseKeepsTrailAndClaims()
        {
            var cells = Layout();
            var p = new PlayState(new Board(cells));
            // Down through the rotator, then right through the pipe; teleport later.
            Assert.AreEqual(MoveKind.Moved, p.Move(D));
            Assert.AreEqual(MoveKind.Moved, p.Move(D));  // rotator (0,2): rot 1, pipe now vertical
            Assert.AreEqual(MoveKind.Moved, p.Move(D));  // (0,3)
            Assert.AreEqual(MoveKind.Moved, p.Move(R));  // (1,3)
            Assert.AreEqual(MoveKind.Moved, p.Move(R));  // (2,3)
            Assert.AreEqual(MoveKind.Moved, p.Move(R));  // (3,3)
            Assert.AreEqual(MoveKind.Moved, p.Move(U));  // (3,2)
            Assert.AreEqual(MoveKind.Teleported, p.Move(R)); // pad (4,2) -> (4,4)
            p.Claim(I(5, 0));

            var changed = Gadgets.ApplyClear(cells, I(3, 0)); // wall off the trail
            var q = p.Rebase(new Board(changed));
            Assert.AreEqual(p.Position, q.Position);
            Assert.AreEqual(p.Rotations, q.Rotations);
            Assert.AreEqual(p.Visited, q.Visited);
            Assert.AreEqual(p.Steps.Count, q.Steps.Count);
            Assert.IsTrue(q.IsClaimed(I(5, 0)));
            Assert.AreEqual(p.RewardsCollected, q.RewardsCollected);

            // The rebased state keeps playing from the same spot.
            Assert.AreEqual(MoveKind.Finished, q.Move(R)); // (5,4) is the finish
        }

        [Test]
        public void HasTargetNeedsTwoEmptyCellsForPads()
        {
            var c = new Cell[Board.N];
            for (int i = 0; i < c.Length; i++) c[i] = Cell.Of(CellType.Wall);
            c[0] = Cell.Of(CellType.Start);
            c[1] = Cell.Of(CellType.Finish);
            c[2] = Cell.Of(CellType.Empty);
            var p = new PlayState(new Board(c));
            Assert.IsFalse(Gadgets.HasTarget(GadgetType.Teleport, p));
            Assert.IsTrue(Gadgets.HasTarget(GadgetType.Clear, p));
            Assert.IsFalse(Gadgets.HasTarget(GadgetType.Claim, p));
        }
    }
}
