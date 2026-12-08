using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Three gadget buttons in a column left of the D-pad: icon, uses left, and a lock label until unlocked.</summary>
    public class GadgetBar : MonoBehaviour
    {
        class Slot
        {
            public Image Bg, Icon;
            public Text Count;
        }

        readonly Slot[] slots = new Slot[Gadgets.Count];

        public void Init(RectTransform safe, System.Action<GadgetType> onPress)
        {
            var anchor = new Vector2(0f, 0f);
            // Top to bottom: Claim (first unlock), Teleport, Clear.
            Make(safe, GadgetType.Claim, SpriteFactory.Diamond, new Vector2(80, 510), anchor, onPress);
            Make(safe, GadgetType.Teleport, SpriteFactory.Ring, new Vector2(80, 340), anchor, onPress);
            Make(safe, GadgetType.Clear, SpriteFactory.Cross, new Vector2(80, 170), anchor, onPress);
        }

        void Make(RectTransform parent, GadgetType t, Sprite icon, Vector2 pos, Vector2 anchor, System.Action<GadgetType> onPress)
        {
            var size = new Vector2(140, 150);
            var b = UIKit.Button("Gadget" + t, parent, size, pos, anchor, Palette.Button, () => onPress(t));
            var s = new Slot
            {
                Bg = b.GetComponent<Image>(),
                Icon = UIKit.Image("Icon", b.transform, icon, Palette.IconIdle, Vector2.one * 70, new Vector2(0, 18)),
                Count = UIKit.Text("Count", b.transform, "", 30, Palette.Text, new Vector2(140, 44), new Vector2(0, -46)),
            };
            slots[(int)t] = s;
        }

        /// <summary>uses[i] / unlocked[i] are indexed by GadgetType; armed is the gadget being aimed, if any.</summary>
        public void Refresh(int[] uses, bool[] unlocked, GadgetType? armed)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                var t = (GadgetType)i;
                bool usable = unlocked[i] && uses[i] > 0;
                s.Count.text = unlocked[i] ? $"×{uses[i]}" : $"STAGE {Gadgets.UnlockStage(t)}";
                s.Count.color = usable ? Palette.Text : Palette.TextDim;
                s.Count.fontSize = unlocked[i] ? 34 : 24;
                s.Icon.color = !usable ? Palette.CellIdleEdge : t == GadgetType.Claim ? Palette.RewardIcon
                    : t == GadgetType.Teleport ? Palette.Teleport(0) : Palette.IconLit;
                s.Bg.color = armed == t ? Palette.ButtonPressed : Palette.Button;
            }
        }
    }
}
