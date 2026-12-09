using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// The three gadget buttons: icon, a badge with the uses left ("+" when empty), an accent ring while aimed,
    /// and a lock label until unlocked. Lives on Canvas/…/GameScreen/GadgetRow.
    /// </summary>
    public class GadgetBar : MonoBehaviour
    {
        [System.Serializable]
        public class Slot
        {
            public GadgetType type;
            public Button button;
            public Image icon;
            [Tooltip("Shown while this gadget is being aimed.")] public GameObject armedRing;
            public Image badge;
            public TMP_Text badgeText;
            [Tooltip("Shown until the gadget unlocks.")] public GameObject lockRoot;
            public TMP_Text lockText;
        }

        [SerializeField] Slot[] slots = new Slot[Gadgets.Count];
        [SerializeField, Range(0f, 1f)] float lockedAlpha = 0.45f;

        readonly float[] punch = new float[Gadgets.Count];

        public static Sprite IconOf(GadgetType t) => Palette.GadgetIcon(t);
        public static Color ColorOf(GadgetType t) => Palette.GadgetColor(t);
        public static Color IconTint => Palette.Theme.gadgetIconTint;

        public void Bind(System.Action<GadgetType> onPress)
        {
            foreach (var s in slots)
            {
                var t = s.type;
                s.button.onClick.AddListener(() => onPress(t));
                s.icon.sprite = IconOf(t);
            }
        }

        Slot SlotOf(GadgetType t)
        {
            foreach (var s in slots) if (s.type == t) return s;
            return null;
        }

        /// <summary>uses[i] / unlocked[i] are indexed by GadgetType; armed is the gadget being aimed, if any.</summary>
        public void Refresh(int[] uses, bool[] unlocked, GadgetType? armed)
        {
            foreach (var s in slots)
            {
                int i = (int)s.type;
                bool usable = unlocked[i] && uses[i] > 0;
                var c = IconTint;
                s.icon.color = unlocked[i] ? c : new Color(c.r, c.g, c.b, lockedAlpha);
                s.lockRoot.SetActive(!unlocked[i]);
                if (s.lockText != null) s.lockText.text = $"Stage {Gadgets.UnlockStage(s.type)}";
                s.badge.gameObject.SetActive(unlocked[i]);
                // Out of uses: "+" hints that tapping opens the refill popup.
                s.badgeText.text = usable ? uses[i].ToString() : "+";
                s.badge.color = usable ? Palette.Badge : Palette.Good;
                s.armedRing.SetActive(armed == s.type);
            }
        }

        /// <summary>A short bounce on a gadget button (e.g. after a refill).</summary>
        public void Punch(GadgetType t) => punch[(int)t] = 1f;

        void Update()
        {
            for (int i = 0; i < punch.Length; i++)
            {
                if (punch[i] <= 0) continue;
                var s = SlotOf((GadgetType)i);
                if (s == null) { punch[i] = 0; continue; }
                punch[i] = Mathf.MoveTowards(punch[i], 0, Time.unscaledDeltaTime * 4f);
                s.button.transform.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(punch[i] * Mathf.PI));
            }
        }
    }
}
