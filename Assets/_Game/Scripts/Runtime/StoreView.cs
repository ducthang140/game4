using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// The real-money store: coin packs, gadget + coin bundles and Remove Ads, all from ShopCatalog.
    /// Purchases go through StorePurchases (a stub until IAP is integrated).
    /// Lives on Canvas/StoreScreen; rows are spawned from prefabs into the scroll view's content.
    /// </summary>
    public class StoreView : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] TMP_Text balance;
        [SerializeField] Button closeButton;
        [SerializeField] TMP_Text sectionPrefab;
        [SerializeField] StoreRow rowPrefab;
        [SerializeField] IconLabel chipPrefab;
        [SerializeField] ScrollRect scroll;
        [SerializeField] string coinsSection = "Coins", bundlesSection = "Bundles", noAdsSection = "No ads";
        [SerializeField] string noAdsDesc = "No ads between campaign stages";
        [SerializeField] string dailyTag = "Once a day";
        [SerializeField] string ownedLabel = "Owned", tomorrowLabel = "Back tomorrow", soonLabel = "Soon";

        readonly List<StoreRow> rows = new List<StoreRow>();
        System.Action<ShopCatalog.Product> purchased;

        public bool Visible => gameObject.activeSelf;

        /// <summary>purchased is called with the product after a successful purchase.</summary>
        public void Bind(System.Action<ShopCatalog.Product> purchased)
        {
            this.purchased = purchased;
            closeButton.onClick.AddListener(Hide);
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            Section(coinsSection);
            foreach (var p in ShopCatalog.Products) if (!p.HasGadgets && !p.RemovesAds) AddRow(p);
            Section(bundlesSection);
            foreach (var p in ShopCatalog.Products) if (p.HasGadgets) AddRow(p);
            Section(noAdsSection);
            foreach (var p in ShopCatalog.Products) if (p.RemovesAds) AddRow(p);
            gameObject.SetActive(false);
        }

        void OnEnable() => Wallet.Changed += Refresh;
        void OnDisable() => Wallet.Changed -= Refresh;

        void Section(string label)
        {
            var t = Instantiate(sectionPrefab, content);
            t.name = "Section " + label;
            t.text = label;
        }

        void AddRow(ShopCatalog.Product p)
        {
            var row = Instantiate(rowPrefab, content);
            row.name = p.Id;
            row.Product = p;
            row.Title.text = p.Title;

            // Contents: coins, then each gadget's uses.
            for (int i = row.Chips.childCount - 1; i >= 0; i--) Destroy(row.Chips.GetChild(i).gameObject);
            if (p.Coins > 0) Instantiate(chipPrefab, row.Chips).Set(Palette.Theme.coinIcon, Palette.Coin, p.Coins.ToString(), null);
            if (p.HasGadgets)
                for (int i = 0; i < Gadgets.Count; i++)
                {
                    var t = (GadgetType)i;
                    if (p.GadgetUses(t) > 0) Instantiate(chipPrefab, row.Chips).Set(GadgetBar.IconOf(t), GadgetBar.IconTint, $"×{p.GadgetUses(t)}", null);
                }
            row.Chips.gameObject.SetActive(row.Chips.childCount > 0 || p.Coins > 0 || p.HasGadgets);
            row.Desc.gameObject.SetActive(p.RemovesAds);
            row.Desc.text = noAdsDesc;
            row.Tag.gameObject.SetActive(p.Daily);
            row.Tag.text = dailyTag;

            row.Buy.onClick.AddListener(() => StorePurchases.Buy(p, ok => { if (ok) purchased?.Invoke(p); }));
            rows.Add(row);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        void Refresh()
        {
            if (!gameObject.activeSelf) return;
            balance.text = Wallet.Coins.ToString();
            foreach (var r in rows)
            {
                bool canBuy = Wallet.CanBuy(r.Product);
                r.Buy.interactable = canBuy && StorePurchases.Available;
                r.Price.color = r.Buy.interactable ? Palette.Theme.accentText : Palette.TextDim;
                r.Price.text = !canBuy ? (r.Product.Daily ? tomorrowLabel : ownedLabel)
                    : StorePurchases.Available ? r.Product.PriceLabel : soonLabel;
            }
        }
    }
}
