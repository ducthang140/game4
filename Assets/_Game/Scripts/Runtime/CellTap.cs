using UnityEngine;
using UnityEngine.EventSystems;

namespace GridPuzzle
{
    /// <summary>Forwards a pointer click to OnTap. With no OnTap it just swallows the click (e.g. on a popup card).</summary>
    public class CellTap : MonoBehaviour, IPointerClickHandler
    {
        public System.Action OnTap;
        public void OnPointerClick(PointerEventData e) => OnTap?.Invoke();
    }
}
