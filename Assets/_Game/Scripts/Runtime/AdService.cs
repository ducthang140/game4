using UnityEngine;
using TMPro;

namespace GridPuzzle
{
    /// <summary>
    /// Rewarded-ad stub. Real ads are not integrated yet: in the editor and development builds a short
    /// "Ad (test)" overlay plays and the reward is granted; in release builds rewarded ads are unavailable.
    /// Rewarded ads ignore the Remove Ads purchase, which only removes the (future) campaign interstitial.
    /// </summary>
    public class AdService : MonoBehaviour
    {
        const float TestAdSeconds = 1.5f;
        static AdService instance;
        [Tooltip("Countdown label on the test ad overlay (this object is the overlay).")]
        [SerializeField] TMP_Text countdown;
        System.Action<bool> pending;
        float left;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public static bool RewardedAvailable => instance != null;
#else
        public static bool RewardedAvailable => false;
#endif

        public static bool Showing => instance != null && instance.pending != null;

        public void Bind()
        {
            instance = this;
            gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Shows a rewarded ad; done(true) when the player earned the reward.</summary>
        public static void ShowRewarded(System.Action<bool> done)
        {
            if (!RewardedAvailable || Showing) { done?.Invoke(false); return; }
            instance.pending = done ?? (_ => { });
            instance.left = TestAdSeconds;
            instance.gameObject.SetActive(true);
            instance.transform.SetAsLastSibling();
        }

        // TODO(ads): campaign interstitial on advancing to the next stage, skipped when Wallet.NoAds.

        void Update()
        {
            if (pending == null) return;
            left -= Time.unscaledDeltaTime;
            countdown.text = $"{Mathf.CeilToInt(Mathf.Max(0, left))}";
            if (left > 0) return;
            gameObject.SetActive(false);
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
