using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// The art bible as an asset: every colour and icon the code picks at runtime (cell states, gadget icons,
    /// badges, locked/armed states). Static layout colours live on the scene and prefab objects themselves.
    /// Edit Assets/_Game/UI/Resources/UITheme.asset in the Inspector; changes show up in Play Mode.
    /// </summary>
    [CreateAssetMenu(fileName = "UITheme", menuName = "Grid Puzzle/UI Theme")]
    public class UITheme : ScriptableObject
    {
        [Header("Page and cards")]
        public Color page = Hex("#F8F2EE");
        public Color card = Color.white;
        public Color cardEdge = Hex("#EADBD4");
        public Color text = Hex("#8A5A52");
        public Color textDim = Hex("#B9988F");
        public Color accent = Hex("#F5A14B");
        public Color accentText = Color.white;
        public Color badge = Hex("#E5483D");
        public Color good = Hex("#5DBB63");
        public Color button = Color.white;
        public Color dim = new Color(0.97f, 0.95f, 0.93f, 0.78f);
        public Color overlay = new Color(0.27f, 0.17f, 0.14f, 0.55f);

        [Header("Cells")]
        public Color cellIdle = Hex("#F3E9E4");
        public Color cellIdleEdge = Hex("#E6D6CF");
        public Color cellLit = Hex("#9FCBF2");
        public Color cellLitEdge = Hex("#7DB3E6");
        public Color wall = Hex("#C6ACA5");
        public Color wallEdge = Hex("#D8C3BD");
        public Color wallIcon = Color.white;
        public Color rewardIdle = Hex("#FBE0C4");
        public Color rewardLit = Hex("#F6B26B");
        public Color rewardIcon = Hex("#E8893A");
        public Color coin = Hex("#F7B731");
        public Color start = Hex("#9BD8A4");
        public Color finishIdle = Hex("#C6EBC9");
        public Color finishLit = Hex("#6CC77A");
        public Color iconIdle = Hex("#A57E76");
        public Color iconLit = Color.white;
        public Color token = Color.white;
        public Color tokenRing = Hex("#F5A14B");
        public Color trailArrow = Hex("#3F7FC2");
        [Tooltip("Mark on empty cells (idle; turns iconLit when the trail lights it).")]
        public Color emptyMark = Hex("#DCCAC2");
        [Tooltip("Pulsing outline on cells an aimed gadget can be used on.")]
        public Color target = Hex("#F5A14B");
        [Tooltip("Veil over cells an aimed gadget can't be used on (keep the alpha low so they stay readable).")]
        public Color untargetableDim = new Color(0.97f, 0.95f, 0.93f, 0.45f);

        [Header("Streak tracks")]
        public Color trackFuture = Hex("#F3E9E4");
        public Color trackFutureText = Hex("#C4A8A0");
        public Color trackPassed = Hex("#FBD9B0");
        public Color trackPassedText = Hex("#B5713A");
        public Color trackCurrent = Hex("#5DBB63");
        public Color trackCurrentText = Color.white;
        public Color dayRewardDay4 = Hex("#F48A7E");
        public Color dayRewardDay7 = Hex("#E8A23A");
        public Color[] teleport = { Hex("#F59BD8"), Hex("#F2C94C"), Hex("#7FD39A"), Hex("#F48A7E") };

        [Header("Cell tiles (whole-cell art; lit = on the walked path)")]
        public CellTile emptyTile;
        public CellTile wallTile;
        public CellTile rewardTile;
        public CellTile rotatorTile;
        public CellTile pipeStraightTile;
        public CellTile pipeCornerTile;
        [Tooltip("One per teleport pair colour; pairs past the end wrap around.")]
        public CellTile[] teleportTiles;
        [Tooltip("Blank white tile, tinted for the start and finish cells.")]
        public Sprite plainTile;
        [Tooltip("Added to the pipe tiles' rotation so their art lines up with the pipe's openings.")]
        public float pipeTileRotation = 90f;

        [Header("Start and finish cells")]
        public Color startTile = Hex("#AB7F6E");
        public Color startText = Hex("#FFF5EF");
        public Color finishTile = Hex("#9DBF8E");
        public Color finishText = Color.white;
        public Color finishLitTile = Hex("#6FA35E");
        public Color finishLitText = Color.white;

        [Header("Icons (used where a cell tile is missing)")]
        public Sprite cellShape;
        public Sprite wallIconSprite;
        public Sprite rewardIconSprite;
        public Sprite emptyIcon;
        public Sprite rotatorIcon;
        public Sprite teleportIcon;
        public Sprite finishIcon;
        public Sprite pipeStraight;
        public Sprite pipeCorner;
        public Sprite coinIcon;
        public Sprite noAdsIcon;

        [Header("Gadgets (indexed by GadgetType: Clear, Teleport, Claim)")]
        public Sprite[] gadgetIcons = new Sprite[3];
        [Tooltip("Tint on gadget icons (white keeps the tile art's own colours).")]
        public Color gadgetIconTint = Color.white;
        [Tooltip("Accent per gadget: amount text in the store and purchase popup.")]
        public Color[] gadgetColors = { Hex("#A57E76"), Hex("#F59BD8"), Hex("#E8893A") };

        [System.Serializable]
        public struct CellTile
        {
            public Sprite unlit, lit;
            public bool Valid => unlit != null;
            public Sprite Get(bool isLit) => isLit && lit != null ? lit : unlit;
        }

        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    }
}
