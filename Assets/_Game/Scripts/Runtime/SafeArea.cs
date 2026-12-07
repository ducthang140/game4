using UnityEngine;

namespace GridPuzzle
{
    /// <summary>Fits this RectTransform to Screen.safeArea (notches, home indicators).</summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect applied;

        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == applied || Screen.width == 0 || Screen.height == 0) return;
            applied = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
