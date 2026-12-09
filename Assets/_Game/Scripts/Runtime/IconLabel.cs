using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>An icon with one or two labels: store content chips and purchase popup rows.</summary>
    public class IconLabel : MonoBehaviour
    {
        public Image Icon;
        public TMP_Text Amount, Label;
        [Tooltip("Keep empty labels in place so rows stacked in a list line up in columns.")]
        public bool keepColumns;

        public void Set(Sprite icon, Color color, string amount, string label)
        {
            if (Icon != null) { Icon.sprite = icon; Icon.color = color; }
            if (Amount != null) { Amount.text = amount; Amount.gameObject.SetActive(keepColumns || !string.IsNullOrEmpty(amount)); }
            if (Label != null) { Label.text = label; Label.gameObject.SetActive(keepColumns || !string.IsNullOrEmpty(label)); }
        }
    }
}
