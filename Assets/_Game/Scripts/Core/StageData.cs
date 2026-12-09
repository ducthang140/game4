using System;

namespace GridPuzzle
{
    /// <summary>A serializable stage layout. Index = y * Width + x, y = 0 is the top row.</summary>
    [Serializable]
    public class StageData
    {
        public const int W = 6;
        public const int H = 5;
        public const int N = W * H;

        public Cell[] Cells = new Cell[N];
        /// <summary>The intended solution as a list of Dir values (one per forward move).</summary>
        public int[] Solution = Array.Empty<int>();

        // Stats written by the generator (for the baker / debugging).
        public int Seed;
        public int WallCount;
        public int DecoyCount;
        public int SolutionCount;
        public float ForcedRatio;
        public string Mechanics = "";
        /// <summary>Mechanics this stage is meant to use (MechanicSet flags); 0 = unknown.</summary>
        public int Set;
        public float Difficulty;
        public float TargetRatio;
        /// <summary>Walls ÷ (special + reward cells). Lower = harder.</summary>
        public float Ratio;
        public int EmptyCount;
        /// <summary>Steps of the intended solution with more than one legal forward move.</summary>
        public int DecisionPoints;
        public int Tempting;
        // How rewards read along the intended solution (see StageValidator.Measure).
        public int RewardHints;
        public int RewardLures;
        public int RewardTrail;

        public StageData Clone()
        {
            var c = (StageData)MemberwiseClone();
            c.Cells = (Cell[])Cells.Clone();
            c.Solution = (int[])Solution.Clone();
            return c;
        }

        public int CountOf(CellType t)
        {
            int n = 0;
            foreach (var c in Cells) if (c.Type == t) n++;
            return n;
        }

        /// <summary>Reward, directional, rotator and teleport cells.</summary>
        public int SpecialCount =>
            CountOf(CellType.Reward) + CountOf(CellType.Directional) + CountOf(CellType.Rotator) + CountOf(CellType.Teleport);

        /// <summary>Compact text form for logs / tests. Pipes show their base orientation.</summary>
        public string ToAscii()
        {
            var sb = new System.Text.StringBuilder();
            for (int y = 0; y < H; y++)
            {
                for (int x = 0; x < W; x++)
                {
                    var c = Cells[y * W + x];
                    string s;
                    switch (c.Type)
                    {
                        case CellType.Wall: s = "X "; break;
                        case CellType.Start: s = "S "; break;
                        case CellType.Finish: s = "F "; break;
                        case CellType.Reward: s = "$ "; break;
                        case CellType.Rotator: s = "@ "; break;
                        case CellType.Teleport: s = "T" + c.Pair; break;
                        case CellType.Directional:
                            s = c.Shape == PipeShape.Straight
                                ? ((c.Orientation & 1) == 0 ? "| " : "= ")
                                : new[] { "└ ", "┌ ", "┐ ", "┘ " }[c.Orientation & 3];
                            break;
                        default: s = ". "; break;
                    }
                    sb.Append(s).Append(' ');
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
