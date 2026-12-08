#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Testing only: jump to any stage. The whole file is compiled out of release builds
    /// (it exists only in the Editor and in Development Builds). PageUp / PageDown also step through stages.
    /// Jumping to a stage also marks the stages before it as cleared (so jumping past 20 unlocks the daily);
    /// the DAY buttons open the daily stage of the previous / next calendar date.
    /// </summary>
    public class DebugStagePicker : MonoBehaviour
    {
        GameController game;
        GameObject panel;
        InputField field;
        Text stats;

        public void Init(RectTransform safe, GameController game)
        {
            this.game = game;
            var top = new Vector2(0.5f, 1f);

            var tab = UIKit.Button("DebugStageTab", safe, new Vector2(190, 52), new Vector2(0, -36), top, Palette.Frame, Toggle);
            UIKit.Text("Label", tab.transform, "STAGES", 28, Palette.TextDim, new Vector2(190, 52));

            var p = UIKit.Image("DebugStagePanel", safe, SpriteFactory.Panel, Palette.Frame, new Vector2(960, 350), new Vector2(0, -250), top);
            p.raycastTarget = true;
            p.gameObject.AddComponent<Outline>().effectColor = Palette.FrameEdge;
            panel = p.gameObject;
            var prt = p.rectTransform;

            UIKit.Text("Title", prt, "TEST: STAGE SELECT", 26, Palette.TextDim, new Vector2(900, 36), new Vector2(0, 148));

            float y = 85;
            StepButton(prt, "«10", -390, y, -10);
            StepButton(prt, "‹", -270, y, -1);
            StepButton(prt, "›", 150, y, +1);
            StepButton(prt, "10»", 270, y, +10);

            var fieldImg = UIKit.Image("StageField", prt, SpriteFactory.Panel, Palette.Page, new Vector2(200, 90), new Vector2(-60, y));
            fieldImg.raycastTarget = true;
            var text = UIKit.Text("Text", fieldImg.transform, "", 46, Palette.Text, new Vector2(180, 80));
            text.supportRichText = false;
            field = fieldImg.gameObject.AddComponent<InputField>();
            field.textComponent = text;
            field.contentType = InputField.ContentType.IntegerNumber;
            field.characterLimit = 4;
            field.onEndEdit.AddListener(_ => Go());

            var go = UIKit.Button("Go", prt, new Vector2(110, 90), new Vector2(395, y), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, Go);
            UIKit.Text("Label", go.transform, "GO", 40, Color.white, new Vector2(110, 90));

            DayButton(prt, "‹ DAY", -150, -15, -1);
            DayButton(prt, "DAY ›", 150, -15, +1);

            stats = UIKit.Text("Stats", prt, "", 28, Palette.Text, new Vector2(920, 100), new Vector2(0, -125), null, TextAnchor.MiddleCenter, false);

            panel.SetActive(false);
            game.StageLoaded += Refresh;
        }

        void OnDestroy()
        {
            if (game != null) game.StageLoaded -= Refresh;
        }

        void StepButton(RectTransform parent, string label, float x, float y, int delta)
        {
            var b = UIKit.Button(label, parent, new Vector2(100, 90), new Vector2(x, y), new Vector2(0.5f, 0.5f), Palette.Button, () => Jump(game.StageIndex + delta));
            UIKit.Text("Label", b.transform, label, 40, Palette.Text, new Vector2(100, 90));
        }

        void DayButton(RectTransform parent, string label, float x, float y, int delta)
        {
            var b = UIKit.Button(label, parent, new Vector2(240, 80), new Vector2(x, y), new Vector2(0.5f, 0.5f), Palette.Button, () =>
            {
                var from = game.CurrentMode == GameController.Mode.Daily ? game.DailyDate : GameController.Today;
                game.LoadDaily(from.AddDays(delta));
            });
            UIKit.Text("Label", b.transform, label, 34, Palette.Text, new Vector2(240, 80));
        }

        void Toggle()
        {
            panel.SetActive(!panel.activeSelf);
            if (panel.activeSelf) Refresh();
        }

        void Go()
        {
            if (int.TryParse(field.text, out int n)) Jump(n - 1);
        }

        void Jump(int index)
        {
            int count = game.StageCount;
            if (count != int.MaxValue) index = Mathf.Clamp(index, 0, count - 1);
            index = Mathf.Max(0, index);
            game.Cleared = Mathf.Max(game.Cleared, index);   // testing: treat earlier stages as cleared
            game.LoadStage(index);
        }

        void Refresh()
        {
            if (field == null || game.Stage == null) return;
            var s = game.Stage;
            field.SetTextWithoutNotify((game.StageIndex + 1).ToString());
            string daily = "";
            if (game.CurrentMode == GameController.Mode.Daily)
            {
                int day = DailySchedule.DayIndex(game.DailyDate);
                daily = $"DAILY {MenuView.ShortDate(game.DailyDate)} (day {day}, week {DailySchedule.Cycle(day) + 1}/7)\n";
            }
            stats.text = daily + $"{(MechanicSet)s.Set}  ({s.Mechanics})   difficulty {s.Difficulty:0.00}\n" +
                         $"X/S {s.Ratio:0.00} = {s.WallCount}/{s.SpecialCount}   empty {s.EmptyCount}   decisions {s.DecisionPoints}";
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || field.isFocused) return;
            if (kb.pageUpKey.wasPressedThisFrame) Jump(game.StageIndex + 1);
            if (kb.pageDownKey.wasPressedThisFrame) Jump(game.StageIndex - 1);
        }
    }
}
#endif
