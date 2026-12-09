using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>One board cell (prefab Assets/_Game/UI/Prefabs/Cell). BoardView colours it from the theme.</summary>
    public class CellView : MonoBehaviour
    {
        [Tooltip("Outer square.")] public Image Edge;
        [Tooltip("Inner square.")] public Image Fill;
        public Image Icon, Dim;
        [Tooltip("Pulsing outline shown while an aimed gadget can be used on this cell.")] public Image Target;
        public TMP_Text Label;

        [System.NonSerialized] public float Angle, TargetAngle, Punch;
        [System.NonSerialized] public float Scale = 1f, BaseScale = 1f;
        public RectTransform Rt => (RectTransform)transform;
    }
}
