using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Uniformly scales this RectTransform (kept at its own design size) so it fits inside its parent,
    /// so the board grows on tall phones and tablets and shrinks on short screens.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FitInParent : MonoBehaviour
    {
        [Tooltip("Fraction of the parent rect to fill (leaves a margin).")]
        [Range(0.5f, 1f)] public float fill = 0.97f;
        [Tooltip("Never scale above this (0 = no limit).")]
        public float maxScale = 1.6f;

        Vector2 lastParent, lastSelf;

        void OnEnable() => Apply(true);
        void OnRectTransformDimensionsChange() => Apply(false);
        void Update() => Apply(false);

        void Apply(bool force)
        {
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            var p = parent.rect.size;
            var s = rt.rect.size;
            if (!force && p == lastParent && s == lastSelf) return;
            lastParent = p; lastSelf = s;
            if (s.x <= 0 || s.y <= 0 || p.x <= 0 || p.y <= 0) return;
            float k = Mathf.Min(p.x / s.x, p.y / s.y) * fill;
            if (maxScale > 0) k = Mathf.Min(k, maxScale);
            rt.localScale = new Vector3(k, k, 1f);
        }
    }
}
