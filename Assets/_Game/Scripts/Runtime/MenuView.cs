using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Main menu: CAMPAIGN (shows the current stage) and DAILY STAGE (locked until stage 20 is cleared;
    /// shows the date and the consecutive-day streak as 7 pips; disabled once today's daily is cleared).
    /// </summary>
    public class MenuView : MonoBehaviour
    {
        static readonly string[] Months = { "JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC" };
        static readonly Color Locked = new Color(1f, 1f, 1f, 0.35f);

        GameController game;
        GameObject root;
        Text campaignSub, dailyLabel, dailySub;
        Button daily;
        Image dailyImage;
        Image[] pips;
        Text coins;

        public static string ShortDate(System.DateTime d) => $"{d.Day} {Months[d.Month - 1]}";

        public void Init(Transform canvas, GameController game)
        {
            this.game = game;
            var bg = UIKit.Stretch("Menu", canvas).gameObject.AddComponent<Image>();
            bg.color = Palette.Page;
            bg.raycastTarget = true; // block the board and HUD underneath
            root = bg.gameObject;
            var safe = UIKit.Stretch("SafeArea", root.transform);
            safe.gameObject.AddComponent<SafeArea>();

            UIKit.Text("Title", safe, Application.productName.ToUpperInvariant(), 96, Palette.Text, new Vector2(1000, 140), new Vector2(0, 560));
            UIKit.Image("TitleIcon", safe, SpriteFactory.Diamond, Palette.RewardLit, new Vector2(90, 90), new Vector2(0, 430));

            // Campaign
            var campaign = UIKit.Button("Campaign", safe, new Vector2(760, 260), new Vector2(0, 120), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, game.StartCampaign);
            UIKit.Text("Label", campaign.transform, "CAMPAIGN", 76, Color.white, new Vector2(740, 110), new Vector2(0, 40));
            campaignSub = UIKit.Text("Stage", campaign.transform, "STAGE 1", 48, Palette.Text, new Vector2(740, 80), new Vector2(0, -55));

            // Daily
            daily = UIKit.Button("Daily", safe, new Vector2(760, 260), new Vector2(0, -210), new Vector2(0.5f, 0.5f), Palette.Button, game.StartDaily);
            dailyImage = daily.GetComponent<Image>();
            dailyLabel = UIKit.Text("Label", daily.transform, "DAILY STAGE", 68, Palette.Text, new Vector2(740, 100), new Vector2(0, 62));
            dailySub = UIKit.Text("Sub", daily.transform, "", 40, Palette.TextDim, new Vector2(740, 64), new Vector2(0, -8));
            // Shop
            var shop = UIKit.Button("Shop", safe, new Vector2(760, 150), new Vector2(0, -470), new Vector2(0.5f, 0.5f), Palette.Button, game.OpenStore);
            UIKit.Image("Coin", shop.transform, SpriteFactory.Coin, Palette.Coin, new Vector2(64, 64), new Vector2(-150, 0));
            UIKit.Text("Label", shop.transform, "SHOP", 64, Palette.Text, new Vector2(300, 100), new Vector2(30, 0));

            // Coin balance
            var pill = UIKit.Image("Coins", safe, SpriteFactory.Panel, Palette.Frame, new Vector2(260, 96), new Vector2(-170, -110), new Vector2(1f, 1f));
            UIKit.Image("Coin", pill.transform, SpriteFactory.Coin, Palette.Coin, new Vector2(54, 54), new Vector2(-82, 0));
            coins = UIKit.Text("Count", pill.transform, "0", 44, Palette.Text, new Vector2(170, 80), new Vector2(30, 0));
            Wallet.Changed += RefreshCoins;

            pips = new Image[7];
            for (int i = 0; i < 7; i++)
                pips[i] = UIKit.Image("Pip" + i, daily.transform, SpriteFactory.Diamond, Palette.RewardIdle, new Vector2(46, 46), new Vector2((i - 3) * 62, -82));

            Hide();
        }

        public void Show()
        {
            root.SetActive(true);
            Refresh();
        }

        public void Hide() => root.SetActive(false);

        public bool Visible => root.activeSelf;

        void OnDestroy() => Wallet.Changed -= RefreshCoins;

        void RefreshCoins()
        {
            if (coins != null) coins.text = Wallet.Coins.ToString();
        }

        void Refresh()
        {
            campaignSub.text = $"STAGE {game.CampaignIndex + 1}";
            RefreshCoins();

            bool unlocked = game.DailyUnlocked, done = game.DailyDoneToday;
            bool playable = unlocked && !done;
            daily.interactable = playable;
            dailyImage.color = playable ? Palette.Button : Palette.Frame;
            dailyLabel.color = playable ? Palette.Text : Palette.TextDim;

            var today = GameController.Today;
            int streak = game.DailyStreakShown;
            var dim = new Color(Palette.RewardIdle.r, Palette.RewardIdle.g, Palette.RewardIdle.b, 0.35f);
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(unlocked);
                // One lit pip per consecutive daily cleared.
                bool lit = i < streak;
                pips[i].color = lit ? Palette.RewardLit : dim;
                pips[i].rectTransform.localScale = Vector3.one * (lit ? 1.15f : 1f);
            }

            if (!unlocked)
            {
                dailySub.text = $"CLEAR STAGE {GameController.DailyUnlockStage} TO UNLOCK";
                dailySub.color = Palette.TextDim;
            }
            else if (done)
            {
                dailySub.text = $"{ShortDate(today)}  ·  DONE";
                dailySub.color = Palette.FinishLit;
            }
            else
            {
                dailySub.text = ShortDate(today);
                dailySub.color = Palette.TextDim;
            }
        }
    }
}
