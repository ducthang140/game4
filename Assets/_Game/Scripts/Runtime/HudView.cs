using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Stage title, reward counter, restart button and the Stage Clear panel.</summary>
    public class HudView : MonoBehaviour
    {
        Text stageText, rewardText, clearRewards, hintText, coinText, clearCoins, clearMath;
        Image[] streakPips;
        GameObject clearPanel;
        RectTransform clearCard;
        float clearAnim;

        public void Init(RectTransform safe, System.Action onRestart, System.Action onNext, System.Action onMenu, System.Action onStore)
        {
            var top = new Vector2(0.5f, 1f);
            stageText = UIKit.Text("Stage", safe, "STAGE 1", 64, Palette.Text, new Vector2(500, 90), new Vector2(310, -110), new Vector2(0f, 1f), TextAnchor.MiddleLeft);
            stageText.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            var pill = UIKit.Image("Rewards", safe, SpriteFactory.Panel, Palette.Frame, new Vector2(260, 96), new Vector2(-190, -110), new Vector2(1f, 1f));
            UIKit.Image("Icon", pill.transform, SpriteFactory.Diamond, Palette.RewardLit, new Vector2(58, 58), new Vector2(-80, 0));
            rewardText = UIKit.Text("Count", pill.transform, "0 / 0", 46, Palette.Text, new Vector2(160, 80), new Vector2(30, 0));

            var restart = UIKit.Button("Restart", safe, new Vector2(220, 84), new Vector2(0, -220), top, Palette.Button, onRestart);
            UIKit.Text("Label", restart.transform, "RESTART", 34, Palette.TextDim, new Vector2(220, 84));

            var menu = UIKit.Button("Menu", safe, new Vector2(180, 84), new Vector2(-270, -220), top, Palette.Button, onMenu);
            UIKit.Text("Label", menu.transform, "MENU", 34, Palette.TextDim, new Vector2(180, 84));

            var coins = UIKit.Button("Coins", safe, new Vector2(220, 84), new Vector2(270, -220), top, Palette.Button, onStore);
            UIKit.Image("Coin", coins.transform, SpriteFactory.Coin, Palette.Coin, new Vector2(48, 48), new Vector2(-70, 0));
            coinText = UIKit.Text("Count", coins.transform, "0", 36, Palette.Text, new Vector2(140, 84), new Vector2(25, 0));
            Wallet.Changed += RefreshCoins;
            RefreshCoins();

            hintText = UIKit.Text("Hint", safe, "Collect all rewards, then reach the goal", 34, Palette.TextDim, new Vector2(1000, 60), new Vector2(0, -300), top, TextAnchor.MiddleCenter, false);

            // Stage clear overlay
            var overlay = UIKit.Image("ClearPanel", safe.parent, null, Palette.Overlay, Vector2.zero);
            var ort = overlay.rectTransform;
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = ort.offsetMax = Vector2.zero;
            overlay.raycastTarget = true; // swallow taps on the board while cleared
            clearPanel = overlay.gameObject;

            var card = UIKit.Image("Card", ort, SpriteFactory.Panel, Palette.Frame, new Vector2(780, 700), new Vector2(0, 80));
            card.gameObject.AddComponent<Outline>().effectColor = Palette.FinishLit;
            clearCard = card.rectTransform;
            UIKit.Text("Title", clearCard, "STAGE CLEAR!", 84, Palette.FinishLit, new Vector2(760, 120), new Vector2(0, 240));
            UIKit.Image("Icon", clearCard, SpriteFactory.Diamond, Palette.RewardLit, new Vector2(70, 70), new Vector2(-110, 125));
            clearRewards = UIKit.Text("Rewards", clearCard, "0 / 0", 56, Palette.Text, new Vector2(300, 90), new Vector2(60, 125));

            // Coins earned, the multiplier maths, and the perfect-clear streak.
            UIKit.Image("Coin", clearCard, SpriteFactory.Coin, Palette.Coin, new Vector2(70, 70), new Vector2(-110, 30));
            clearCoins = UIKit.Text("Coins", clearCard, "+0", 64, Palette.Coin, new Vector2(300, 90), new Vector2(60, 30));
            clearMath = UIKit.Text("Math", clearCard, "", 34, Palette.TextDim, new Vector2(700, 50), new Vector2(0, -35));
            streakPips = new Image[Economy.MaxMultiplier];
            for (int i = 0; i < streakPips.Length; i++)
                streakPips[i] = UIKit.Image("Pip" + i, clearCard, SpriteFactory.Diamond, Palette.RewardIdle, new Vector2(40, 40), new Vector2((i - 2) * 56, -90));

            var next = UIKit.Button("Next", clearCard, new Vector2(420, 130), new Vector2(0, -240), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, onNext);
            UIKit.Text("Label", next.transform, "NEXT STAGE", 52, Color.white, new Vector2(420, 130));
            clearPanel.SetActive(false);
        }

        public void SetStage(int index, int total)
        {
            stageText.text = $"STAGE {index + 1}";
            string hint = HintFor(index);
            hintText.gameObject.SetActive(hint != null);
            if (hint != null) hintText.text = hint;
        }

        public void SetDaily(System.DateTime date)
        {
            stageText.text = $"DAILY · {MenuView.ShortDate(date)}";
            hintText.gameObject.SetActive(false);
        }

        /// <summary>A one-line tip on the first stages of each teaching band.</summary>
        static string HintFor(int index)
        {
            switch (index)
            {
                case 0: return "Collect all rewards, then reach the goal";
                case 1: return "Pipes: enter one end, leave by the other";
                case 5: return "Rotators turn every unused pipe 90°";
                case 3: return "Stuck? The diamond gadget claims any reward";
                case 10: return "Teleports link pads of the same colour";
                case 11: return "New gadget: place your own pair of pads";
                case 15: return "Teleports and pipes together";
                case 20: return "New gadget: clear any cell but rewards and goals";
                default: return null;
            }
        }

        public void SetRewards(int got, int total) => rewardText.text = $"{got} / {total}";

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
            clearRewards.text = $"{got} / {total}";
            clearRewards.color = got == total ? Palette.RewardIcon : Palette.Text;

            clearCoins.text = $"+{pay.Coins}";
            if (pay.Perfect && pay.Multiplier > 1) { clearMath.text = $"{got} × {pay.Multiplier}  ·  PERFECT STREAK"; clearMath.color = Palette.Coin; }
            else if (pay.Perfect) { clearMath.text = "PERFECT!  Keep it up for a multiplier"; clearMath.color = Palette.TextDim; }
            else if (prevStreak > 0) { clearMath.text = "STREAK LOST"; clearMath.color = Palette.TextDim; }
            else { clearMath.text = "Collect every reward to start a streak"; clearMath.color = Palette.TextDim; }

            var dim = new Color(Palette.RewardIdle.r, Palette.RewardIdle.g, Palette.RewardIdle.b, 0.35f);
            int lit = Mathf.Min(pay.NewStreak, Economy.MaxMultiplier);
            for (int i = 0; i < streakPips.Length; i++)
            {
                streakPips[i].color = i < lit ? Palette.Coin : dim;
                streakPips[i].rectTransform.localScale = Vector3.one * (i < lit ? 1.15f : 1f);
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
