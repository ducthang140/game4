using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Visual press feedback: the button squashes slightly while held and springs back.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [Range(0.7f, 1f)] public float pressedScale = 0.93f;
        public float speed = 18f;
        [Tooltip("Play the UI click on press. Off for buttons whose action has its own sound (the D-pad).")]
        public bool clickSound = true;

        float current = 1f, target = 1f;
        Selectable selectable;

        void Awake() => selectable = GetComponent<Selectable>();

        public void OnPointerDown(PointerEventData e)
        {
            if (selectable != null && !selectable.IsInteractable()) return;
            target = pressedScale;
            if (clickSound) AudioService.Play(Sound.Click);
        }

        public void OnPointerUp(PointerEventData e) => target = 1f;
        public void OnPointerExit(PointerEventData e) => target = 1f;

        void OnDisable()
        {
            if (current != 1f) transform.localScale = Vector3.one;
            current = target = 1f;
        }

        void Update()
        {
            if (Mathf.Approximately(current, target)) return;
            current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * speed * (1f - pressedScale) * 4f);
            transform.localScale = new Vector3(current, current, 1f);
        }
    }
}
