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
        /// <summary>Start wave: seconds after the wave starts that this cell pops in; -1 when no wave is running.</summary>
        [System.NonSerialized] public float IntroDelay = -1f;
        /// <summary>Extra size at the peak of a punch (0.05 = 5%) and how fast it decays (1 / seconds); BoardView sets both per pop.</summary>
        [System.NonSerialized] public float PunchAmp = 0.05f, PunchSpeed = 5f;
        public RectTransform Rt => (RectTransform)transform;
    }
}
