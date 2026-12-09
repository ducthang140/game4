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
        readonly float[] punch = new float[Gadgets.Count];

        public static Sprite IconOf(GadgetType t) =>
            t == GadgetType.Claim ? SpriteFactory.Diamond : t == GadgetType.Teleport ? SpriteFactory.Ring : SpriteFactory.Cross;

        public static Color ColorOf(GadgetType t) =>
            t == GadgetType.Claim ? Palette.RewardIcon : t == GadgetType.Teleport ? Palette.Teleport(0) : Palette.IconLit;

        public void Init(RectTransform safe, System.Action<GadgetType> onPress)
        {
            var anchor = new Vector2(0f, 0f);
            // Top to bottom: Claim (first unlock), Teleport, Clear.
            Make(safe, GadgetType.Claim, IconOf(GadgetType.Claim), new Vector2(80, 510), anchor, onPress);
            Make(safe, GadgetType.Teleport, IconOf(GadgetType.Teleport), new Vector2(80, 340), anchor, onPress);
            Make(safe, GadgetType.Clear, IconOf(GadgetType.Clear), new Vector2(80, 170), anchor, onPress);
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
                // Out of uses: "+" hints that tapping opens the refill popup.
                s.Count.text = !unlocked[i] ? $"STAGE {Gadgets.UnlockStage(t)}" : uses[i] > 0 ? $"×{uses[i]}" : "+";
                s.Count.color = usable ? Palette.Text : unlocked[i] ? Palette.Coin : Palette.TextDim;
                s.Count.fontSize = !unlocked[i] ? 24 : uses[i] > 0 ? 34 : 44;
                s.Icon.color = usable ? ColorOf(t) : Palette.CellIdleEdge;
                s.Bg.color = armed == t ? Palette.ButtonPressed : Palette.Button;
            }
        }

        /// <summary>A short bounce on a gadget button (e.g. after a refill).</summary>
        public void Punch(GadgetType t) => punch[(int)t] = 1f;

        void Update()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (punch[i] <= 0 || slots[i] == null) continue;
                punch[i] = Mathf.MoveTowards(punch[i], 0, Time.unscaledDeltaTime * 4f);
                slots[i].Bg.rectTransform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(punch[i] * Mathf.PI));
            }
        }
    }
}
