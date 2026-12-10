using UnityEngine;
using UnityEngine.EventSystems;

namespace GridPuzzle
{
    /// <summary>Forwards a pointer click to OnTap. With no OnTap it just swallows the click (e.g. on a popup card).</summary>
    public class CellTap : MonoBehaviour, IPointerClickHandler
    {
        public System.Action OnTap;
        /// <summary>
        /// Only fire when the click landed on this object itself, not on a child that let it through
        /// (a slider has no click handler, so its taps would otherwise reach a popup's dim background).
        /// </summary>
        [System.NonSerialized] public bool directOnly;

        public void OnPointerClick(PointerEventData e)
        {
            if (directOnly && e.pointerCurrentRaycast.gameObject != gameObject) return;
            OnTap?.Invoke();
        }
    }
}
