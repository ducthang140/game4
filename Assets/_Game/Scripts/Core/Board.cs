namespace GridPuzzle
{
    /// <summary>
    /// Immutable, precomputed view of a layout used by both gameplay (PlayState) and the Solver,
    /// so the two can never disagree about the rules.
    /// </summary>
    public sealed class Board
    {
        public const int W = StageData.W, H = StageData.H, N = StageData.N;

        /// <summary>Neighbour index per cell per direction, -1 off-grid.</summary>
        public static readonly int[,] Nb = BuildNeighbours();

        public readonly Cell[] Cells;
        public readonly int[] Partner;     // teleport partner index or -1
        public readonly long RewardMask;
        public readonly int Start, Finish, RewardCount;
        /// <summary>Solver variant: rotators behave like plain cells.</summary>
        public readonly bool RotatorsInert;

        public Board(Cell[] cells, bool rotatorsInert = false)
        {
            Cells = cells;
            RotatorsInert = rotatorsInert;
            Partner = new int[N];
            Start = Finish = -1;
            for (int i = 0; i < N; i++)
            {
                Partner[i] = -1;
                switch (cells[i].Type)
                {
                    case CellType.Start: Start = i; break;
                    case CellType.Finish: Finish = i; break;
                    case CellType.Reward: RewardMask |= 1L << i; RewardCount++; break;
                }
            }
            for (int i = 0; i < N; i++)
            {
                if (cells[i].Type != CellType.Teleport) continue;
                for (int j = 0; j < N; j++)
                    if (j != i && cells[j].Type == CellType.Teleport && cells[j].Pair == cells[i].Pair)
                    { Partner[i] = j; break; }
            }
        }

        public Board(StageData s) : this(s.Cells) { }

        static int[,] BuildNeighbours()
        {
            var nb = new int[N, 4];
            for (int i = 0; i < N; i++)
            {
                int x = i % W, y = i / W;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + DirUtil.Dx[d], ny = y + DirUtil.Dy[d];
                    nb[i, d] = (nx < 0 || ny < 0 || nx >= W || ny >= H) ? -1 : ny * W + nx;
                }
            }
            return nb;
        }

        /// <summary>Bitmask of open sides for a pipe at the given effective orientation.</summary>
        public static int Openings(PipeShape shape, int effOrientation)
        {
            int o = effOrientation & 3;
            return shape == PipeShape.Straight
                ? DirUtil.Bit(o) | DirUtil.Bit((o + 2) & 3)
                : DirUtil.Bit(o) | DirUtil.Bit((o + 1) & 3);
        }

        public int OpeningsAt(int cell, int rotations) =>
            Openings(Cells[cell].Shape, Cells[cell].Orientation + rotations);
    }

    public enum MoveKind { Blocked, Moved, Teleported, Finished, Backtracked }

    /// <summary>Result of a forward move from a minimal state.</summary>
    public struct Forward
    {
        public bool Ok;
        public int NewPos;
        public int NewRot;
        public long NewVisited;
        public int NewEntry;   // side of NewPos we came in through; -1 = none (start / teleport arrival)
        public bool Teleported;
        public int PadA;       // cell index of the entered pad when Teleported
        public bool Finished;
    }

    public static class Rules
    {
        /// <summary>
        /// The one forward-move rule. pos = current cell, entry = side we entered pos through (-1 if none),
        /// rot = rotation count so far, visited = bitmask of trail cells (including pos).
        /// </summary>
        public static Forward TryForward(Board b, int pos, int entry, int rot, long visited, int dir, long extraBlocked = 0)
        {
            var f = new Forward();
            var here = b.Cells[pos];

            // Leaving a directional cell: only through its other opening.
            if (here.Type == CellType.Directional)
            {
                int open = b.OpeningsAt(pos, rot);
                if ((open & DirUtil.Bit(dir)) == 0 || dir == entry) return f;
            }
            if (here.Type == CellType.Finish) return f;

            int n = Board.Nb[pos, dir];
            if (n < 0) return f;
            long nbit = 1L << n;
            if ((visited & nbit) != 0 || (extraBlocked & nbit) != 0) return f;

            var c = b.Cells[n];
            int side = DirUtil.Opposite(dir);
            switch (c.Type)
            {
                case CellType.Wall:
                    return f;
                case CellType.Directional:
                    if ((b.OpeningsAt(n, rot) & DirUtil.Bit(side)) == 0) return f;
                    break;
                case CellType.Teleport:
                {
                    int p = b.Partner[n];
                    if (p < 0) break; // unpaired pad acts as plain cell
                    long pbit = 1L << p;
                    if ((visited & pbit) != 0 || (extraBlocked & pbit) != 0) return f;
                    f.Ok = true; f.Teleported = true; f.PadA = n;
                    f.NewPos = p; f.NewRot = rot; f.NewEntry = -1;
                    f.NewVisited = visited | nbit | pbit;
                    return f;
                }
            }

            f.Ok = true;
            f.NewPos = n;
            f.NewEntry = side;
            f.NewVisited = visited | nbit;
            f.NewRot = (c.Type == CellType.Rotator && !b.RotatorsInert) ? rot + 1 : rot;
            f.Finished = n == b.Finish;
            return f;
        }

        public static int PopCount(long v)
        {
            int c = 0;
            while (v != 0) { v &= v - 1; c++; }
            return c;
        }
    }
}
