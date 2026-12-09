using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Main menu: Play (shows the current stage) and Daily stage (locked until stage 20 is cleared;
    /// shows the date and the consecutive-day streak as 7 pips; disabled once today's daily is cleared).
    /// Lives on Canvas/MenuScreen; the object is shown and hidden as a whole.
    /// </summary>
    public class MenuView : MonoBehaviour
    {
        static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

        [SerializeField] Button playButton;
        [SerializeField] TMP_Text playSub;
        [SerializeField] Button dailyButton;
        [Tooltip("Faded while the daily is locked or done.")]
        [SerializeField] CanvasGroup dailyContent;
        [SerializeField] TMP_Text dailySub;
        [SerializeField] GameObject dailyLock;
        [SerializeField] GameObject dailyDone;
        [System.Serializable]
        public struct DayTile
        {
            public Image tile;
            public TMP_Text number;
            [Tooltip("Shown once this day of the streak is cleared.")] public GameObject check;
            [Tooltip("Shown on the next day to clear.")] public GameObject next;
            [Tooltip("Optional reward marker (day 4 and day 7). Decorative only for now.")] public Image reward;
        }

        [SerializeField] GameObject trackRoot;
        [Tooltip("Days 1..7 of the daily streak.")]
        [SerializeField] DayTile[] days;
        [Tooltip("Reward icon alpha once its day is cleared.")]
        [SerializeField, Range(0f, 1f)] float claimedRewardAlpha = 0.35f;
        [SerializeField] Button shopButton;
        [SerializeField] Button coinsButton;
        [SerializeField] TMP_Text coins;
        [SerializeField, Range(0f, 1f)] float unavailableAlpha = 0.55f;

        GameController game;

        public static string ShortDate(System.DateTime d) => $"{d.Day} {Months[d.Month - 1]}";

        public void Bind(GameController game)
        {
            this.game = game;
            playButton.onClick.AddListener(game.StartCampaign);
            dailyButton.onClick.AddListener(game.StartDaily);
            shopButton.onClick.AddListener(game.OpenStore);
            if (coinsButton != null) coinsButton.onClick.AddListener(game.OpenStore);
            Wallet.Changed += RefreshCoins;
            Hide();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        public bool Visible => gameObject.activeSelf;

        void OnDestroy() => Wallet.Changed -= RefreshCoins;

        void RefreshCoins()
        {
            if (coins != null) coins.text = Wallet.Coins.ToString();
        }

        void Refresh()
        {
            playSub.text = $"Stage {game.CampaignIndex + 1}";
            RefreshCoins();

            bool unlocked = game.DailyUnlocked, done = game.DailyDoneToday;
            bool playable = unlocked && !done;
            dailyButton.interactable = playable;
            if (dailyContent != null) dailyContent.alpha = playable ? 1f : unavailableAlpha;
            if (dailyLock != null) dailyLock.SetActive(!unlocked);
            if (dailyDone != null) dailyDone.SetActive(unlocked && done);

            int streak = game.DailyStreakShown;
            var t = Palette.Theme;
            if (trackRoot != null) trackRoot.SetActive(unlocked);
            for (int i = 0; i < days.Length; i++)
            {
                var d = days[i];
                bool cleared = i < streak;
                d.tile.color = cleared ? t.accent : t.trackFuture;
                if (d.number != null) { d.number.gameObject.SetActive(!cleared); d.number.color = t.trackFutureText; }
                if (d.check != null) d.check.SetActive(cleared);
                if (d.next != null) d.next.SetActive(!cleared && i == streak && !done);
                if (d.reward != null)
                {
                    var c = d.reward.color;
                    d.reward.color = new Color(c.r, c.g, c.b, cleared ? claimedRewardAlpha : 1f);
                }
            }

            var today = GameController.Today;
            if (!unlocked)
            {
                dailySub.text = $"Clear stage {GameController.DailyUnlockStage} to unlock";
                dailySub.color = Palette.TextDim;
            }
            else if (done)
            {
                dailySub.text = $"{ShortDate(today)}  ·  Done";
                dailySub.color = Palette.Good;
            }
            else
            {
                dailySub.text = ShortDate(today);
                dailySub.color = Palette.TextDim;
            }
        }
    }
}
