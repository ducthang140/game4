using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Main menu: Play (shows the current stage) and Daily stage (locked until stage 20 is cleared;
    /// shows the consecutive-day streak as 7 day tiles; disabled once today's daily is cleared).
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
        [SerializeField] Button settingsButton;
        [SerializeField] Button coinsButton;
        [SerializeField] TMP_Text coins;
        [SerializeField, Range(0f, 1f)] float unavailableAlpha = 0.55f;
        [Header("Transitions")]
        [Tooltip("Slides the logo and buttons in when the menu opens.")]
        [SerializeField] EnterAnimation enter;
        [Tooltip("Scaled slightly while the menu fades in and out.")]
        [SerializeField] RectTransform content;
        [SerializeField, Range(0.05f, 0.6f)] float fadeTime = 0.22f;
        [Tooltip("Content scale at the start of fading in and at the end of fading out.")]
        [SerializeField, Range(0.9f, 1.1f)] float fadeScale = 1.04f;

        GameController game;
        CanvasGroup group;
        float fade = 1f, fadeTarget = 1f;

        public static string ShortDate(System.DateTime d) => $"{d.Day} {Months[d.Month - 1]}";

        public void Bind(GameController game)
        {
            this.game = game;
            playButton.onClick.AddListener(game.StartCampaign);
            dailyButton.onClick.AddListener(game.StartDaily);
            shopButton.onClick.AddListener(game.OpenStore);
            if (settingsButton != null) settingsButton.onClick.AddListener(game.OpenSettings);
            if (coinsButton != null) coinsButton.onClick.AddListener(game.OpenStore);
            Wallet.Changed += RefreshCoins;
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            Hide(animated: false);
        }

        /// <summary>Opens the menu: fades in over the game while the logo and buttons slide into place.</summary>
        public void Show()
        {
            // Re-opened while still fading out: fade back in from where it is, not from nothing.
            if (!gameObject.activeSelf) fade = 0f;
            gameObject.SetActive(true);
            group.blocksRaycasts = true;
            fadeTarget = 1f;
            ApplyFade();
            if (enter != null) enter.Play();
            Refresh();
        }

        /// <summary>Closes the menu; animated, it fades out (and stops taking taps at once) over the game.</summary>
        public void Hide(bool animated = true)
        {
            if (!animated || !gameObject.activeSelf)
            {
                fade = fadeTarget = 0f;
                gameObject.SetActive(false);
                return;
            }
            group.blocksRaycasts = false;
            fadeTarget = 0f;
        }

        /// <summary>True while the menu is open (not while it is fading out).</summary>
        public bool Visible => gameObject.activeSelf && fadeTarget > 0f;

        void Update()
        {
            if (Mathf.Approximately(fade, fadeTarget)) return;
            fade = Mathf.MoveTowards(fade, fadeTarget, Time.unscaledDeltaTime / fadeTime);
            ApplyFade();
            if (fade <= 0f && fadeTarget <= 0f) gameObject.SetActive(false);
        }

        void ApplyFade()
        {
            float e = fade * fade * (3f - 2f * fade); // smoothstep
            group.alpha = e;
            if (content != null) content.localScale = Vector3.one * Mathf.Lerp(fadeScale, 1f, e);
        }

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

            // The sub line only explains the lock; once unlocked the day track takes its place.
            dailySub.gameObject.SetActive(!unlocked);
            if (!unlocked)
            {
                dailySub.text = $"Clear stage {GameController.DailyUnlockStage} to unlock";
                dailySub.color = Palette.TextDim;
            }
        }
    }
}
