using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Four on-screen direction buttons (D-pad), plus arrow keys / WASD for testing in the editor.</summary>
    public class ControlsView : MonoBehaviour
    {
        [SerializeField] Button up, down, left, right;

        System.Action<Dir> onMove;
        System.Action onConfirm;

        public void Bind(System.Action<Dir> move, System.Action confirm)
        {
            onMove = move;
            onConfirm = confirm;
            // Moves have their own step sounds: no UI click on the D-pad.
            foreach (var b in new[] { up, down, left, right })
            {
                var p = b.GetComponent<PressScale>();
                if (p != null) p.clickSound = false;
            }
            up.onClick.AddListener(() => onMove(Dir.Up));
            down.onClick.AddListener(() => onMove(Dir.Down));
            left.onClick.AddListener(() => onMove(Dir.Left));
            right.onClick.AddListener(() => onMove(Dir.Right));
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || onMove == null) return;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) onMove(Dir.Up);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) onMove(Dir.Down);
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) onMove(Dir.Left);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) onMove(Dir.Right);
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) onConfirm();
        }
    }
}
