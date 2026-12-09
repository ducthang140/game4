using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Art bible: "neon circuit board" — deep navy page, dark idle cells that light up cyan along the trail,
    /// warm orange rewards, teal start/finish. Every colour in the game comes from here.
    /// </summary>
    public static class Palette
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        public static readonly Color Page = Hex("#07111C");
        public static readonly Color Frame = Hex("#0D1E2E");
        public static readonly Color FrameEdge = Hex("#24425C");

        public static readonly Color CellIdle = Hex("#14324A");
        public static readonly Color CellIdleEdge = Hex("#2A5574");
        public static readonly Color CellLit = Hex("#2E9BE6");
        public static readonly Color CellLitEdge = Hex("#8FD6FF");

        public static readonly Color Wall = Hex("#0A1826");
        public static readonly Color WallIcon = Hex("#26425A");

        public static readonly Color RewardIdle = Hex("#7A4314");
        public static readonly Color RewardLit = Hex("#F28C28");
        public static readonly Color RewardIcon = Hex("#FFC27A");

        public static readonly Color Coin = Hex("#FFD166");

        public static readonly Color Start = Hex("#2FD3A5");
        public static readonly Color FinishIdle = Hex("#1B7F6B");
        public static readonly Color FinishLit = Hex("#3FF0BE");

        public static readonly Color IconIdle = Hex("#6FB8E0");
        public static readonly Color IconLit = Color.white;

        public static readonly Color Token = Color.white;
        public static readonly Color TokenRing = Hex("#2FD3A5");
        public static readonly Color TrailArrow = new Color(1f, 1f, 1f, 0.85f);

        public static readonly Color Text = Hex("#E6F4FF");
        public static readonly Color TextDim = Hex("#7FA6C2");
        public static readonly Color Button = Hex("#173A57");
        public static readonly Color ButtonPressed = Hex("#2E9BE6");
        public static readonly Color Dim = new Color(0.01f, 0.03f, 0.06f, 0.72f);
        public static readonly Color Overlay = new Color(0.02f, 0.05f, 0.09f, 0.82f);

        static readonly Color[] TeleportColors = { Hex("#E05CFF"), Hex("#FFD84A"), Hex("#6DFF8A"), Hex("#FF6B6B") };
        public static Color Teleport(int pair) => TeleportColors[((pair % TeleportColors.Length) + TeleportColors.Length) % TeleportColors.Length];
    }
}
