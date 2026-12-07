using System;

namespace GridPuzzle
{
    /// <summary>Directions in clockwise order. Rotating clockwise = +1 (mod 4).</summary>
    public enum Dir { Up = 0, Right = 1, Down = 2, Left = 3 }

    public enum CellType { Empty = 0, Wall = 1, Start = 2, Finish = 3, Reward = 4, Directional = 5, Rotator = 6, Teleport = 7 }

    /// <summary>Straight: openings {o, o+2}. Corner: openings {o, o+1} (o=0 is Up+Right).</summary>
    public enum PipeShape { Straight = 0, Corner = 1 }

    [Serializable]
    public struct Cell
    {
        public CellType Type;
        public PipeShape Shape;   // Directional only
        public int Orientation;   // Directional only: base orientation 0..3 before any rotation
        public int Pair;          // Teleport only: pair id (also colour index)

        public static Cell Of(CellType t) => new Cell { Type = t };
        public static Cell Pipe(PipeShape s, int o) => new Cell { Type = CellType.Directional, Shape = s, Orientation = o & 3 };
        public static Cell Pad(int pair) => new Cell { Type = CellType.Teleport, Pair = pair };
    }

    public static class DirUtil
    {
        public static readonly int[] Dx = { 0, 1, 0, -1 };
        public static readonly int[] Dy = { -1, 0, 1, 0 };
        public static int Opposite(int d) => (d + 2) & 3;
        public static int Bit(int d) => 1 << d;
    }
}
