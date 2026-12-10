using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Game screen header (stage, rewards, coins, menu/settings buttons, hint) and the stage clear overlay.</summary>
    public class HudView : MonoBehaviour
    {
        [System.Serializable]
        public struct MultiplierSegment
        {
            public Image image;
            public TMP_Text label;
        }

        [System.Serializable]
        public struct Hint
        {
            [Tooltip("Campaign stage index (0 = stage 1).")] public int stageIndex;
            [TextArea] public string text;
        }

        [Header("Header")]
        [SerializeField] TMP_Text stageLabel;
        [SerializeField] TMP_Text stageValue;
        [SerializeField] TMP_Text rewardText;
        [SerializeField] TMP_Text coinText;
        [SerializeField] Button menuButton;
        [Tooltip("Opens the settings window (which holds Restart during a stage).")]
        [UnityEngine.Serialization.FormerlySerializedAs("restartButton")]
        [SerializeField] Button settingsButton;
        [SerializeField] Button coinsButton;
        [SerializeField] string stageWord = "Stage";
        [SerializeField] string dailyWord = "Daily";

        [Header("Hint strip")]
        [SerializeField] GameObject hintRoot;
        [SerializeField] TMP_Text hintText;
        [Tooltip("A one-line tip on the first stages of each teaching band.")]
        [SerializeField] Hint[] hints =
        {
            new Hint { stageIndex = 0, text = "Collect all rewards, then reach the goal" },
            new Hint { stageIndex = 1, text = "Pipes: enter one end, leave by the other" },
            new Hint { stageIndex = 3, text = "Stuck? The gem gadget claims any reward" },
            new Hint { stageIndex = 5, text = "Rotators turn every unused pipe 90°" },
            new Hint { stageIndex = 10, text = "Teleports link pads of the same colour" },
            new Hint { stageIndex = 11, text = "New gadget: place your own pair of pads" },
            new Hint { stageIndex = 15, text = "Teleports and pipes together" },
            new Hint { stageIndex = 20, text = "New gadget: clear any cell but rewards and goals" },
        };

        [Header("Stage clear overlay")]
        [SerializeField] GameObject clearPanel;
        [SerializeField] RectTransform clearCard;
        [SerializeField] TMP_Text clearRewards;
        [SerializeField] TMP_Text clearCoins;
        [SerializeField] TMP_Text clearMath;
        [Tooltip("×1 … ×5 chevrons for the perfect-clear multiplier, left to right.")]
        [SerializeField] MultiplierSegment[] multiplierTrack;
        [SerializeField, Range(1f, 1.3f)] float currentSegmentScale = 1.12f;
        [SerializeField] Button nextButton;

        float clearAnim;

        [Header("Transitions")]
        [Tooltip("Slides the header, D-pad and gadgets in when a stage is opened from the menu.")]
        [SerializeField] EnterAnimation enter;

        /// <summary>Entrance from the menu (the board plays its own tile wave).</summary>
        public void PlayEnter()
        {
            if (enter != null) enter.Play();
        }

        public void Bind(System.Action onSettings, System.Action onNext, System.Action onMenu, System.Action onStore)
        {
            settingsButton.onClick.AddListener(() => onSettings());
            nextButton.onClick.AddListener(() => onNext());
            menuButton.onClick.AddListener(() => onMenu());
            coinsButton.onClick.AddListener(() => onStore());
            Wallet.Changed += RefreshCoins;
            RefreshCoins();
            clearPanel.SetActive(false);
        }

        public void SetStage(int index, int total)
        {
            stageLabel.text = stageWord;
            stageValue.text = (index + 1).ToString();
            string hint = HintFor(index);
            hintRoot.SetActive(hint != null);
            if (hint != null) hintText.text = hint;
        }

        public void SetDaily(System.DateTime date)
        {
            stageLabel.text = dailyWord;
            stageValue.text = MenuView.ShortDate(date);
            hintRoot.SetActive(false);
        }

        string HintFor(int index)
        {
            if (hints == null) return null;
            foreach (var h in hints)
                if (h.stageIndex == index && !string.IsNullOrEmpty(h.text)) return h.text;
            return null;
        }

        public void SetRewards(int got, int total) => rewardText.text = $"{got}/{total}";

        public bool ClearShown => clearPanel.activeSelf;

        void OnDestroy() => Wallet.Changed -= RefreshCoins;

        void RefreshCoins()
        {
            if (coinText != null) coinText.text = Wallet.Coins.ToString();
        }

        /// <summary>prevStreak = perfect clears in a row before this stage.</summary>
        public void ShowClear(bool show, int got = 0, int total = 0, Economy.Payout pay = default, int prevStreak = 0)
        {
            clearPanel.SetActive(show);
            if (!show) return;
            clearRewards.text = $"{got}/{total}";
            clearRewards.color = got == total ? Palette.RewardIcon : Palette.Text;

            clearCoins.text = $"+{pay.Coins}";
            if (pay.Perfect && pay.Multiplier > 1) { clearMath.text = $"{got} × {pay.Multiplier}  ·  Perfect streak"; clearMath.color = Palette.Accent; }
            else if (pay.Perfect) { clearMath.text = "Perfect! Keep it up for a multiplier"; clearMath.color = Palette.TextDim; }
            else if (prevStreak > 0) { clearMath.text = "Streak lost"; clearMath.color = Palette.TextDim; }
            else { clearMath.text = "Collect every reward to start a streak"; clearMath.color = Palette.TextDim; }

            // Passed multipliers pale, the one just earned highlighted, the rest neutral; none after a broken streak.
            var t = Palette.Theme;
            int current = pay.Perfect ? Mathf.Min(pay.NewStreak, Economy.MaxMultiplier) : 0;
            for (int i = 0; i < multiplierTrack.Length; i++)
            {
                var seg = multiplierTrack[i];
                int m = i + 1;
                bool isCurrent = m == current, passed = m < current;
                seg.image.color = isCurrent ? t.trackCurrent : passed ? t.trackPassed : t.trackFuture;
                seg.label.color = isCurrent ? t.trackCurrentText : passed ? t.trackPassedText : t.trackFutureText;
                seg.image.rectTransform.localScale = Vector3.one * (isCurrent ? currentSegmentScale : 1f);
                if (isCurrent) seg.image.transform.SetAsLastSibling();
            }
            clearAnim = 1f;
        }

        void Update()
        {
            if (clearAnim <= 0 || clearCard == null) return;
            clearAnim = Mathf.MoveTowards(clearAnim, 0, Time.unscaledDeltaTime * 4f);
            float t = 1f - clearAnim;
            float back = 1f + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); // ease-out-back
            clearCard.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, back);
        }
    }
}
