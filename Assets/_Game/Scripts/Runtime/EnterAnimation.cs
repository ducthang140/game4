using UnityEngine;

namespace GridPuzzle
{
    /// <summary>
    /// Slides and fades a screen's elements into place, each from its own offset after its own delay.
    /// Positions are relative to where the elements sit in the scene; runs on unscaled time.
    /// </summary>
    public class EnterAnimation : MonoBehaviour
    {
        [System.Serializable]
        public struct Item
        {
            public RectTransform target;
            [Tooltip("Where it starts, relative to its resting position.")] public Vector2 offset;
            [Tooltip("Seconds after Play before it starts moving.")] public float delay;
        }

        [SerializeField] Item[] items;
        [Tooltip("Seconds each element takes to settle.")]
        [SerializeField, Range(0.1f, 1f)] float duration = 0.45f;
        [Tooltip("Overshoot past the resting position (0 = none).")]
        [SerializeField, Range(0f, 2f)] float overshoot = 1.1f;

        Vector2[] home;
        CanvasGroup[] groups;
        float start = -1f;

        void Init()
        {
            if (home != null) return;
            home = new Vector2[items.Length];
            groups = new CanvasGroup[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i].target == null) continue;
                home[i] = items[i].target.anchoredPosition;
                groups[i] = items[i].target.GetComponent<CanvasGroup>();
                if (groups[i] == null) groups[i] = items[i].target.gameObject.AddComponent<CanvasGroup>();
            }
        }

        /// <summary>Starts the entrance; returns its total length in seconds.</summary>
        public float Play()
        {
            Init();
            start = Time.unscaledTime;
            float total = 0f;
            foreach (var it in items) total = Mathf.Max(total, it.delay + duration);
            Apply(0f);
            return total;
        }

        void Update()
        {
            if (start < 0f) return;
            if (!Apply(Time.unscaledTime - start)) start = -1f;
        }

        void OnDisable()
        {
            if (start < 0f || home == null) return;
            start = -1f;
            Apply(float.MaxValue); // never leave elements stranded off their spots
        }

        /// <summary>Places every element for the elapsed time; false once all have settled.</summary>
        bool Apply(float elapsed)
        {
            bool running = false;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                if (it.target == null) continue;
                float t = Mathf.Clamp01((elapsed - it.delay) / duration);
                if (t < 1f) running = true;
                float u = t - 1f, k = 1f + (overshoot + 1f) * u * u * u + overshoot * u * u; // ease-out-back
                it.target.anchoredPosition = home[i] + it.offset * (1f - k);
                groups[i].alpha = Mathf.Clamp01(t * 2.5f);
            }
            return running;
        }
    }
}
