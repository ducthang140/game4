#if UNITY_EDITOR || DEVELOPMENT_BUILD
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Testing only: jump to any stage. The whole file is compiled out of release builds
    /// (it exists only in the Editor and in Development Builds), so its small UI is built from code
    /// rather than living in the scene. PageUp / PageDown also step through stages.
    /// Jumping to a stage also marks the stages before it as cleared (so jumping past 20 unlocks the daily);
    /// the Day buttons open the daily stage of the previous / next calendar date.
    /// </summary>
    public class DebugStagePicker : MonoBehaviour
    {
        GameController game;
        GameObject panel;
        TMP_InputField field;
        TMP_Text stats;
        Sprite panelSprite;

        public void Init(RectTransform parent, GameController game)
        {
            this.game = game;
            panelSprite = Palette.Theme.cellShape;

            // A small tab in the bottom-left corner opens the panel.
            var tab = Button(parent, "DebugStageTab", "Stages", 26, new Vector2(170, 56), new Vector2(105, 48), new Vector2(0, 0), Palette.Frame, Palette.TextDim, Toggle);

            var p = Img(parent, "DebugStagePanel", Palette.Frame, new Vector2(960, 360), new Vector2(0, 0), new Vector2(0.5f, 0.5f));
            p.raycastTarget = true;
            p.gameObject.AddComponent<Outline>().effectColor = Palette.FrameEdge;
            panel = p.gameObject;
            var prt = p.rectTransform;

            Label(prt, "Test: stage select", 28, Palette.TextDim, new Vector2(900, 40), new Vector2(0, 150));

            float y = 85;
            StepButton(prt, "«10", -390, y, -10);
            StepButton(prt, "‹", -270, y, -1);
            StepButton(prt, "›", 150, y, +1);
            StepButton(prt, "10»", 270, y, +10);

            var fieldImg = Img(prt, "StageField", Palette.Page, new Vector2(200, 90), new Vector2(-60, y), new Vector2(0.5f, 0.5f));
            fieldImg.raycastTarget = true;
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(fieldImg.transform, false);
            viewport.anchorMin = Vector2.zero; viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(10, 0); viewport.offsetMax = new Vector2(-10, 0);
            var text = Label(viewport, "", 46, Palette.Text, Vector2.zero, Vector2.zero);
            text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.richText = false;
            field = fieldImg.gameObject.AddComponent<TMP_InputField>();
            field.textViewport = viewport;
            field.textComponent = text;
            field.contentType = TMP_InputField.ContentType.IntegerNumber;
            field.characterLimit = 4;
            field.onEndEdit.AddListener(_ => Go());

            Button(prt, "Go", "Go", 40, new Vector2(110, 90), new Vector2(395, y), new Vector2(0.5f, 0.5f), Palette.Accent, Color.white, Go);

            DayButton(prt, "‹ Day", -150, -15, -1);
            DayButton(prt, "Day ›", 150, -15, +1);

            stats = Label(prt, "", 26, Palette.Text, new Vector2(920, 110), new Vector2(0, -125));
            stats.fontStyle = FontStyles.Normal;

            panel.SetActive(false);
            game.StageLoaded += Refresh;
        }

        Image Img(Transform parent, string name, Color color, Vector2 size, Vector2 pos, Vector2 anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.GetComponent<Image>();
            img.sprite = panelSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 2f;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        TMP_Text Label(Transform parent, string s, float size, Color color, Vector2 rectSize, Vector2 pos)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = rectSize;
            rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = s;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        GameObject Button(Transform parent, string name, string label, float fontSize, Vector2 size, Vector2 pos, Vector2 anchor, Color bg, Color fg, System.Action onClick)
        {
            var img = Img(parent, name, bg, size, pos, anchor);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.onClick.AddListener(() => onClick());
            Label(img.transform, label, fontSize, fg, size, Vector2.zero);
            return img.gameObject;
        }

        void OnDestroy()
        {
            if (game != null) game.StageLoaded -= Refresh;
        }

        void StepButton(RectTransform parent, string label, float x, float y, int delta) =>
            Button(parent, label, label, 40, new Vector2(100, 90), new Vector2(x, y), new Vector2(0.5f, 0.5f), Palette.CellIdle, Palette.Text, () => Jump(game.StageIndex + delta));

        void DayButton(RectTransform parent, string label, float x, float y, int delta) =>
            Button(parent, label, label, 34, new Vector2(240, 80), new Vector2(x, y), new Vector2(0.5f, 0.5f), Palette.CellIdle, Palette.Text, () =>
            {
                var from = game.CurrentMode == GameController.Mode.Daily ? game.DailyDate : GameController.Today;
                game.LoadDaily(from.AddDays(delta));
            });

        void Toggle()
        {
            panel.SetActive(!panel.activeSelf);
            if (panel.activeSelf) { panel.transform.SetAsLastSibling(); Refresh(); }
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
                daily = $"Daily {MenuView.ShortDate(game.DailyDate)} (day {day}, week {DailySchedule.Cycle(day) + 1}/7)\n";
            }
            stats.text = daily + $"{(MechanicSet)s.Set}  ({s.Mechanics})   difficulty {s.Difficulty:0.00}\n" +
                         $"X/S {s.Ratio:0.00} = {s.WallCount}/{s.SpecialCount}   empty {s.EmptyCount}   decisions {s.DecisionPoints}   reward hints {s.RewardHints} lures {s.RewardLures}";
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || field == null || field.isFocused) return;
            if (kb.pageUpKey.wasPressedThisFrame) Jump(game.StageIndex + 1);
            if (kb.pageDownKey.wasPressedThisFrame) Jump(game.StageIndex - 1);
        }
    }
}
#endif
