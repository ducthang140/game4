using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Shown after a successful store purchase: lists everything the product granted. OK or a tap outside closes it.</summary>
    public class PurchasePopup : MonoBehaviour
    {
        const float RowStep = 88f;

        GameObject root;
        RectTransform card;
        Text productTitle;
        RectTransform list;
        readonly List<GameObject> rows = new List<GameObject>();
        float anim;

        public bool Visible => root.activeSelf;

        public void Init(Transform canvas)
        {
            var bg = UIKit.Stretch("PurchasePopup", canvas).gameObject.AddComponent<Image>();
            bg.color = Palette.Overlay;
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<CellTap>().OnTap = Hide; // tap outside the card
            root = bg.gameObject;

            var c = UIKit.Image("Card", root.transform, SpriteFactory.Panel, Palette.Frame, new Vector2(760, 720), new Vector2(0, 60));
            c.raycastTarget = true;
            c.gameObject.AddComponent<CellTap>(); // swallow taps on the card
            c.gameObject.AddComponent<Outline>().effectColor = Palette.Coin;
            card = c.rectTransform;

            UIKit.Text("Title", card, "PURCHASE COMPLETE", 58, Palette.Coin, new Vector2(720, 90), new Vector2(0, 280));
            productTitle = UIKit.Text("Product", card, "", 40, Palette.TextDim, new Vector2(720, 60), new Vector2(0, 205));
            UIKit.Text("Received", card, "YOU RECEIVED", 30, Palette.TextDim, new Vector2(720, 44), new Vector2(0, 145));
            list = UIKit.Rect("Items", card, new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(600, 10));

            var ok = UIKit.Button("Ok", card, new Vector2(360, 120), new Vector2(0, -270), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, Hide);
            UIKit.Text("Label", ok.transform, "OK", 52, Color.white, new Vector2(360, 120));

            root.SetActive(false);
        }

        public void Show(ShopCatalog.Product p)
        {
            foreach (var r in rows) Destroy(r);
            rows.Clear();
            productTitle.text = p.Title;

            if (p.Coins > 0) AddRow(SpriteFactory.Coin, Palette.Coin, $"+{p.Coins}", "COINS");
            if (p.HasGadgets)
                for (int i = 0; i < Gadgets.Count; i++)
                {
                    var t = (GadgetType)i;
                    int n = p.GadgetUses(t);
                    if (n > 0) AddRow(GadgetBar.IconOf(t), GadgetBar.ColorOf(t), $"+{n}", ShopCatalog.GadgetName(t));
                }
            if (p.RemovesAds) AddRow(SpriteFactory.Cross, Palette.FinishLit, "", "ADS REMOVED");

            root.SetActive(true);
            root.transform.SetAsLastSibling();
            anim = 1f;
        }

        public void Hide() => root.SetActive(false);

        void AddRow(Sprite icon, Color color, string amount, string label)
        {
            var row = UIKit.Rect("Row" + rows.Count, list, new Vector2(0.5f, 1f), new Vector2(0, -rows.Count * RowStep), new Vector2(600, 76));
            UIKit.Image("Icon", row, icon, color, new Vector2(64, 64), new Vector2(-220, 0));
            bool hasAmount = amount.Length > 0;
            if (hasAmount) UIKit.Text("Amount", row, amount, 52, color, new Vector2(160, 76), new Vector2(-90, 0), null, TextAnchor.MiddleLeft);
            UIKit.Text("Label", row, label, 40, Palette.Text, new Vector2(320, 76), new Vector2(hasAmount ? 170 : 20, 0), null, TextAnchor.MiddleLeft);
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
