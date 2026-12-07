using UnityEngine;
using UnityEngine.InputSystem;

namespace GridPuzzle
{
    /// <summary>Four on-screen direction buttons (D-pad), plus arrow keys / WASD for testing in the editor.</summary>
    public class ControlsView : MonoBehaviour
    {
        System.Action<Dir> onMove;
        System.Action onConfirm;

        public void Init(RectTransform safe, System.Action<Dir> move, System.Action confirm)
        {
            onMove = move;
            onConfirm = confirm;
            var bottom = new Vector2(0.5f, 0f);
            const float size = 190, spread = 205, centerY = 340;
            Make(safe, Dir.Up, new Vector2(0, centerY + spread), size, bottom);
            Make(safe, Dir.Down, new Vector2(0, centerY - spread), size, bottom);
            Make(safe, Dir.Left, new Vector2(-spread, centerY), size, bottom);
            Make(safe, Dir.Right, new Vector2(spread, centerY), size, bottom);
        }

        void Make(RectTransform parent, Dir d, Vector2 pos, float size, Vector2 anchor)
        {
            var b = UIKit.Button("Btn" + d, parent, Vector2.one * size, pos, anchor, Palette.Button, () => onMove(d));
            var icon = UIKit.Image("Arrow", b.transform, SpriteFactory.Triangle, Palette.CellLitEdge, Vector2.one * size * 0.42f);
            icon.rectTransform.localEulerAngles = new Vector3(0, 0, -90f * (int)d);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) onMove(Dir.Up);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) onMove(Dir.Down);
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) onMove(Dir.Left);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) onMove(Dir.Right);
            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) onConfirm();
        }
    }
}
