using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Code-side access to the UITheme asset (Resources/UITheme). Colours and icons chosen at runtime come from here;
    /// edit the asset, not this file.
    /// </summary>
    public static class Palette
    {
        static UITheme theme;
        public static UITheme Theme
        {
            get
            {
                if (theme == null) theme = Resources.Load<UITheme>("UITheme");
                if (theme == null) theme = ScriptableObject.CreateInstance<UITheme>(); // defaults if the asset is missing
                return theme;
            }
        }

        public static Color Page => Theme.page;
        public static Color Frame => Theme.card;
        public static Color FrameEdge => Theme.cardEdge;
        public static Color Text => Theme.text;
        public static Color TextDim => Theme.textDim;
        public static Color Accent => Theme.accent;
        public static Color Badge => Theme.badge;
        public static Color Good => Theme.good;
        public static Color Button => Theme.button;
        public static Color ButtonPressed => Theme.accent;
        public static Color Dim => Theme.dim;
        public static Color Overlay => Theme.overlay;

        public static Color CellIdle => Theme.cellIdle;
        public static Color CellIdleEdge => Theme.cellIdleEdge;
        public static Color CellLit => Theme.cellLit;
        public static Color CellLitEdge => Theme.cellLitEdge;
        public static Color Wall => Theme.wall;
        public static Color WallIcon => Theme.wallIcon;
        public static Color WallEdge => Theme.wallEdge;
        public static Color EmptyMark => Theme.emptyMark;
        public static Color Target => Theme.target;
        public static Color RewardIdle => Theme.rewardIdle;
        public static Color RewardLit => Theme.rewardLit;
        public static Color RewardIcon => Theme.rewardIcon;
        public static Color Coin => Theme.coin;
        public static Color Start => Theme.start;
        public static Color FinishIdle => Theme.finishIdle;
        public static Color FinishLit => Theme.finishLit;
        public static Color IconIdle => Theme.iconIdle;
        public static Color IconLit => Theme.iconLit;
        public static Color Token => Theme.token;
        public static Color TokenRing => Theme.tokenRing;
        public static Color TrailArrow => Theme.trailArrow;

        public static Color Teleport(int pair)
        {
            var c = Theme.teleport;
            if (c == null || c.Length == 0) return Color.magenta;
            return c[((pair % c.Length) + c.Length) % c.Length];
        }

        public static Sprite GadgetIcon(GadgetType t) => Theme.gadgetIcons != null && (int)t < Theme.gadgetIcons.Length ? Theme.gadgetIcons[(int)t] : null;
        public static Color GadgetColor(GadgetType t) => Theme.gadgetColors != null && (int)t < Theme.gadgetColors.Length ? Theme.gadgetColors[(int)t] : Color.white;
    }
}
