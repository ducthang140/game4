using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Shown after a successful store purchase: lists everything the product granted. OK or a tap outside closes it.
    /// Lives on Canvas/PurchasePopup (the dim background); rows are spawned from the PurchaseRow prefab.
    /// </summary>
    public class PurchasePopup : MonoBehaviour
    {
        [SerializeField] RectTransform card;
        [SerializeField] TMP_Text productTitle;
        [SerializeField] RectTransform list;
        [SerializeField] IconLabel rowPrefab;
        [SerializeField] Button okButton;
        [SerializeField] string coinsLabel = "Coins", adsRemovedLabel = "Ads removed";

        readonly List<GameObject> rows = new List<GameObject>();
        float anim;

        public bool Visible => gameObject.activeSelf;

        public void Bind()
        {
            var tap = GetComponent<CellTap>();
            if (tap == null) tap = gameObject.AddComponent<CellTap>();
            tap.OnTap = Hide; // tap outside the card
            okButton.onClick.AddListener(Hide);
            gameObject.SetActive(false);
        }

        public void Show(ShopCatalog.Product p)
        {
            foreach (var r in rows) Destroy(r);
            rows.Clear();
            for (int i = list.childCount - 1; i >= 0; i--) Destroy(list.GetChild(i).gameObject);
            productTitle.text = p.Title;

            if (p.Coins > 0) AddRow(Palette.Theme.coinIcon, Palette.Coin, Palette.Coin, $"+{p.Coins}", coinsLabel);
            if (p.HasGadgets)
                for (int i = 0; i < Gadgets.Count; i++)
                {
                    var t = (GadgetType)i;
                    int n = p.GadgetUses(t);
                    if (n > 0) AddRow(GadgetBar.IconOf(t), GadgetBar.IconTint, GadgetBar.ColorOf(t), $"+{n}", ShopCatalog.GadgetName(t));
                }
            if (p.RemovesAds) AddRow(Palette.Theme.noAdsIcon, Palette.Good, Palette.Good, "", adsRemovedLabel);

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            anim = 1f;
        }

        public void Hide() => gameObject.SetActive(false);

        void AddRow(Sprite icon, Color iconTint, Color amountColor, string amount, string label)
        {
            var row = Instantiate(rowPrefab, list);
            row.name = "Row" + rows.Count;
            row.Set(icon, iconTint, amount, label);
            if (row.Amount != null) row.Amount.color = amountColor;
            rows.Add(row.gameObject);
        }

        void Update()
        {
            if (anim <= 0 || card == null) return;
            anim = Mathf.MoveTowards(anim, 0, Time.unscaledDeltaTime * 4f);
            float t = 1f - anim;
            float back = 1f + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); // ease-out-back, as on the clear card
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, back);
        }
    }
}
