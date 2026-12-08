namespace GridPuzzle
{
    public enum GadgetType { Clear = 0, Teleport = 1, Claim = 2 }

    /// <summary>
    /// Rules for the player's limited-use gadgets. Gadgets only ever touch cells that are not on the trail,
    /// so the current trail stays valid after a layout change (see PlayState.Rebase).
    /// </summary>
    public static class Gadgets
    {
        public const int Count = 3;
        public const int StartingUses = 3;

        /// <summary>Number of campaign stages that must be cleared before the gadget unlocks.</summary>
        public static int UnlockStage(GadgetType t)
        {
            switch (t)
            {
                case GadgetType.Clear: return 20;
                case GadgetType.Teleport: return 10;
                default: return 0;
            }
        }

        public static bool CanClear(PlayState p, int i)
        {
            if (p.IsVisited(i)) return false;
            switch (p.Board.Cells[i].Type)
            {
                case CellType.Empty:
                case CellType.Start:
                case CellType.Finish:
                case CellType.Reward:
                    return false;
                default:
                    return true;
            }
        }

        public static bool CanPlacePad(PlayState p, int i, int firstPad = -1) =>
            i != firstPad && !p.IsVisited(i) && p.Board.Cells[i].Type == CellType.Empty;

        public static bool CanClaim(PlayState p, int i) =>
            p.Board.Cells[i].Type == CellType.Reward && !p.IsVisited(i) && !p.IsClaimed(i);

        /// <summary>Whether a gadget can be used on cell i (for Teleport, firstPad is the pad already chosen, or -1).</summary>
        public static bool CanUse(GadgetType t, PlayState p, int i, int firstPad = -1)
        {
            switch (t)
            {
                case GadgetType.Clear: return CanClear(p, i);
                case GadgetType.Teleport: return CanPlacePad(p, i, firstPad);
                default: return CanClaim(p, i);
            }
        }

        /// <summary>Whether there is at least one cell the gadget could be used on (a pad needs two empty cells).</summary>
        public static bool HasTarget(GadgetType t, PlayState p)
        {
            int n = 0;
            for (int i = 0; i < Board.N; i++)
                if (CanUse(t, p, i)) n++;
            return t == GadgetType.Teleport ? n >= 2 : n >= 1;
        }

        /// <summary>Copy of cells with cell i made empty. Clearing a teleport pad also clears its partner.</summary>
        public static Cell[] ApplyClear(Cell[] cells, int i)
        {
            var c = (Cell[])cells.Clone();
            if (c[i].Type == CellType.Teleport)
            {
                int pair = c[i].Pair;
                for (int j = 0; j < c.Length; j++)
                    if (c[j].Type == CellType.Teleport && c[j].Pair == pair) c[j] = Cell.Of(CellType.Empty);
            }
            c[i] = Cell.Of(CellType.Empty);
            return c;
        }

        /// <summary>The smallest pair id not used by any pad in the layout.</summary>
        public static int FreePair(Cell[] cells)
        {
            for (int pair = 0; ; pair++)
            {
                bool used = false;
                foreach (var c in cells)
                    if (c.Type == CellType.Teleport && c.Pair == pair) { used = true; break; }
                if (!used) return pair;
            }
        }

        /// <summary>Copy of cells with a new linked pair of pads at a and b.</summary>
        public static Cell[] ApplyPads(Cell[] cells, int a, int b)
        {
            var c = (Cell[])cells.Clone();
            int pair = FreePair(cells);
            c[a] = Cell.Pad(pair);
            c[b] = Cell.Pad(pair);
            return c;
        }
    }
}
