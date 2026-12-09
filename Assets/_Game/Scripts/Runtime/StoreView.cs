using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// The real-money store: coin packs, gadget + coin bundles and Remove Ads, all from ShopCatalog.
    /// Purchases go through StorePurchases (a stub until IAP is integrated).
    /// </summary>
    public class StoreView : MonoBehaviour
    {
        class Row
        {
            public ShopCatalog.Product Product;
            public Button Buy;
            public Text Price;
        }

        GameObject root;
        Text balance;
        readonly List<Row> rows = new List<Row>();
        System.Action<ShopCatalog.Product> purchased;

        public bool Visible => root.activeSelf;

        /// <summary>purchased is called with the product after a successful purchase.</summary>
        public void Init(Transform canvas, System.Action<ShopCatalog.Product> purchased)
        {
            this.purchased = purchased;
            var bg = UIKit.Stretch("Store", canvas).gameObject.AddComponent<Image>();
            bg.color = Palette.Page;
            bg.raycastTarget = true; // block everything underneath
            root = bg.gameObject;
            var safe = UIKit.Stretch("SafeArea", root.transform);
            safe.gameObject.AddComponent<SafeArea>();

            var top = new Vector2(0.5f, 1f);
            UIKit.Text("Title", safe, "STORE", 72, Palette.Text, new Vector2(400, 100), new Vector2(-300, -110), top, TextAnchor.MiddleLeft);
            var pill = UIKit.Image("Coins", safe, SpriteFactory.Panel, Palette.Frame, new Vector2(260, 96), new Vector2(90, -110), top);
            UIKit.Image("Coin", pill.transform, SpriteFactory.Coin, Palette.Coin, new Vector2(54, 54), new Vector2(-82, 0));
            balance = UIKit.Text("Count", pill.transform, "0", 44, Palette.Text, new Vector2(170, 80), new Vector2(30, 0));
            var close = UIKit.Button("Close", safe, new Vector2(110, 96), new Vector2(400, -110), top, Palette.Button, Hide);
            UIKit.Image("X", close.transform, SpriteFactory.Cross, Palette.TextDim, new Vector2(44, 44));

            float y = -230;
            Section(safe, "COINS", ref y);
            foreach (var p in ShopCatalog.Products) if (!p.HasGadgets && !p.RemovesAds) AddRow(safe, p, ref y);
            Section(safe, "BUNDLES", ref y);
            foreach (var p in ShopCatalog.Products) if (p.HasGadgets) AddRow(safe, p, ref y);
            Section(safe, "NO ADS", ref y);
            foreach (var p in ShopCatalog.Products) if (p.RemovesAds) AddRow(safe, p, ref y);

            Wallet.Changed += Refresh;
            root.SetActive(false);
        }

        void OnDestroy() => Wallet.Changed -= Refresh;

        void Section(RectTransform parent, string label, ref float y)
        {
            y -= 20;
            UIKit.Text(label, parent, label, 36, Palette.TextDim, new Vector2(960, 50), new Vector2(0, y), new Vector2(0.5f, 1f), TextAnchor.MiddleLeft);
            y -= 60;
        }

        void AddRow(RectTransform parent, ShopCatalog.Product p, ref float y)
        {
            const float h = 150;
            y -= h / 2;
            var panel = UIKit.Image(p.Id, parent, SpriteFactory.Panel, Palette.Frame, new Vector2(960, h), new Vector2(0, y), new Vector2(0.5f, 1f));
            var rt = panel.rectTransform;
            UIKit.Text("Title", rt, p.Title, 40, Palette.Text, new Vector2(600, 56), new Vector2(-170, 32), null, TextAnchor.MiddleLeft);

            // Contents: coins, then each gadget's uses.
            float x = -440;
            if (p.Coins > 0) x = Item(rt, SpriteFactory.Coin, Palette.Coin, p.Coins.ToString(), x);
            if (p.HasGadgets)
                for (int i = 0; i < Gadgets.Count; i++)
                {
                    var t = (GadgetType)i;
                    if (p.GadgetUses(t) > 0) x = Item(rt, GadgetBar.IconOf(t), GadgetBar.ColorOf(t), $"×{p.GadgetUses(t)}", x);
                }
            if (p.RemovesAds)
                UIKit.Text("Desc", rt, "No ads between campaign stages", 30, Palette.TextDim, new Vector2(600, 44), new Vector2(-170, -30), null, TextAnchor.MiddleLeft);
            if (p.Daily)
                UIKit.Text("Tag", rt, "ONCE A DAY", 26, Palette.Coin, new Vector2(300, 40), new Vector2(60, 32), null, TextAnchor.MiddleLeft);

            var row = new Row { Product = p };
            row.Buy = UIKit.Button("Buy", rt, new Vector2(260, 104), new Vector2(330, 0), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, () => StorePurchases.Buy(p, ok => { if (ok) purchased?.Invoke(p); }));
            row.Price = UIKit.Text("Price", row.Buy.transform, p.PriceLabel, 40, Color.white, new Vector2(250, 90));
            rows.Add(row);
            y -= h / 2 + 16;
        }

        /// <summary>An icon followed by a label, returns the x for the next item.</summary>
        static float Item(RectTransform parent, Sprite icon, Color color, string label, float x)
        {
            UIKit.Image("Icon", parent, icon, color, new Vector2(42, 42), new Vector2(x + 21, -30));
            var t = UIKit.Text("Count", parent, label, 34, Palette.Text, new Vector2(120, 44), new Vector2(x + 52 + 60, -30), null, TextAnchor.MiddleLeft);
            return x + 52 + Mathf.Max(60, t.preferredWidth) + 30;
        }

        public void Show()
        {
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => root.SetActive(false);

        void Refresh()
        {
            if (root == null || !root.activeSelf) return;
            balance.text = Wallet.Coins.ToString();
            foreach (var r in rows)
            {
                bool canBuy = Wallet.CanBuy(r.Product);
                r.Buy.interactable = canBuy && StorePurchases.Available;
                r.Price.fontSize = canBuy && StorePurchases.Available ? 40 : 28;
                r.Price.text = !canBuy ? (r.Product.Daily ? "BACK TOMORROW" : "OWNED")
                    : StorePurchases.Available ? r.Product.PriceLabel : "SOON";
            }
        }
    }
}
