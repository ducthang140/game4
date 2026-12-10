using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Opens when the player taps a gadget that has no uses left: buy one use with coins, or watch a
    /// rewarded ad for one. This is the only place coins are spent. Tapping outside the card closes it.
    /// Lives on Canvas/RefillPopup (the dim background); the card swallows its own taps.
    /// </summary>
    public class RefillPopup : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] TMP_Text title;
        [SerializeField] Image icon;
        [SerializeField] TMP_Text balance;
        [SerializeField] Button buy;
        [SerializeField] TMP_Text buyLabel;
        [SerializeField] Button getCoins;
        [SerializeField] Button ad;
        [SerializeField] TMP_Text adLabel;

        GadgetType gadget;
        System.Action openStore;
        System.Action<GadgetType> refilled;
        float anim;

        public bool Visible => gameObject.activeSelf;

        public void Bind(System.Action openStore, System.Action<GadgetType> refilled)
        {
            this.openStore = openStore;
            this.refilled = refilled;
            var tap = GetComponent<CellTap>();
            if (tap == null) tap = gameObject.AddComponent<CellTap>();
            tap.OnTap = Hide; // tap outside the card
            buy.onClick.AddListener(Buy);
            getCoins.onClick.AddListener(() => this.openStore());
            ad.onClick.AddListener(WatchAd);
            gameObject.SetActive(false);
        }

        void OnEnable() => Wallet.Changed += Refresh;
        void OnDisable() => Wallet.Changed -= Refresh;

        public void Show(GadgetType t)
        {
            gadget = t;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            anim = 1f;
            AudioService.Play(Sound.Popup);
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        void Refresh()
        {
            if (!gameObject.activeSelf) return;
            int price = ShopCatalog.GadgetPrice(gadget);
            bool afford = Wallet.Coins >= price;
            title.text = $"Out of {ShopCatalog.GadgetName(gadget)}";
            icon.sprite = GadgetBar.IconOf(gadget);
            icon.color = GadgetBar.IconTint;
            balance.text = Wallet.Coins.ToString();
            buyLabel.text = $"Buy 1  ·  {price}";
            buy.interactable = afford;
            buyLabel.color = afford ? Palette.Theme.accentText : Palette.TextDim;
            getCoins.gameObject.SetActive(!afford);
            bool adOk = AdService.RewardedAvailable;
            ad.interactable = adOk;
            adLabel.color = adOk ? Palette.Text : Palette.TextDim;
            adLabel.text = adOk ? $"Watch ad  ·  +{ShopCatalog.AdRewardUses}" : "Watch ad  ·  soon";
        }

        void Buy()
        {
            if (!Wallet.TrySpend(ShopCatalog.GadgetPrice(gadget))) return;
            Wallet.AddGadgetUses(gadget, 1);
            Hide();
            refilled(gadget);
        }

        void WatchAd()
        {
            var t = gadget;
            AdService.ShowRewarded(ok =>
            {
                if (!ok) return;
                Wallet.AddGadgetUses(t, ShopCatalog.AdRewardUses);
                Hide();
                refilled(t);
            });
        }

        void Update()
        {
            if (anim <= 0 || card == null) return;
            anim = Mathf.MoveTowards(anim, 0, Time.unscaledDeltaTime * 5f);
            float t = 1f - anim;
            float back = 1f + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); // ease-out-back
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, back);
        }
    }
}
