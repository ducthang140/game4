using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Rewarded-ad stub. Real ads are not integrated yet: in the editor and development builds a short
    /// "AD (TEST)" overlay plays and the reward is granted; in release builds rewarded ads are unavailable.
    /// Rewarded ads ignore the Remove Ads purchase, which only removes the (future) campaign interstitial.
    /// </summary>
    public class AdService : MonoBehaviour
    {
        const float TestAdSeconds = 1.5f;
        static AdService instance;
        GameObject overlay;
        Text countdown;
        System.Action<bool> pending;
        float left;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool RewardedAvailable => instance != null;
#else
        public static bool RewardedAvailable => false;
#endif

        public static bool Showing => instance != null && instance.pending != null;

        public void Init(Transform canvas)
        {
            instance = this;
            var bg = UIKit.Stretch("TestAd", canvas).gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.94f);
            bg.raycastTarget = true;
            overlay = bg.gameObject;
            UIKit.Text("Label", overlay.transform, "AD (TEST)", 80, Palette.Text, new Vector2(900, 120), new Vector2(0, 60));
            countdown = UIKit.Text("Count", overlay.transform, "", 48, Palette.TextDim, new Vector2(900, 80), new Vector2(0, -50));
            overlay.SetActive(false);
        }

        /// <summary>Shows a rewarded ad; done(true) when the player earned the reward.</summary>
        public static void ShowRewarded(System.Action<bool> done)
        {
            if (!RewardedAvailable || Showing) { done?.Invoke(false); return; }
            instance.pending = done ?? (_ => { });
            instance.left = TestAdSeconds;
            instance.overlay.SetActive(true);
            instance.overlay.transform.SetAsLastSibling();
        }

        // TODO(ads): campaign interstitial on advancing to the next stage, skipped when Wallet.NoAds.

        void Update()
        {
            if (pending == null) return;
            left -= Time.unscaledDeltaTime;
            countdown.text = $"{Mathf.CeilToInt(Mathf.Max(0, left))}";
            if (left > 0) return;
            overlay.SetActive(false);
            var cb = pending;
            pending = null;
            cb(true);
        }
    }

    /// <summary>
    /// In-app purchase stub. Unity IAP is not integrated yet: in the editor and development builds a purchase
    /// is granted straight away for testing; in release builds the store's buy buttons are disabled.
    /// </summary>
    public static class StorePurchases
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool Available => true;
#else
        public static bool Available => false;
#endif

        public static void Buy(ShopCatalog.Product p, System.Action<bool> done)
        {
            if (!Available || p == null || !Wallet.CanBuy(p)) { done?.Invoke(false); return; }
            Wallet.Grant(p);
            done?.Invoke(true);
        }
    }
}
