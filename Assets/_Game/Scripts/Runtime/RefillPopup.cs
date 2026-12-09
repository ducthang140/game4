using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>
    /// Opens when the player taps a gadget that has no uses left: buy one use with coins, or watch a
    /// rewarded ad for one. This is the only place coins are spent. Tapping outside the card closes it.
    /// </summary>
    public class RefillPopup : MonoBehaviour
    {
        GameObject root;
        Text title, balance, buyLabel, adLabel;
        Image icon;
        Button buy, ad;
        GameObject getCoins;
        GadgetType gadget;
        System.Action openStore;
        System.Action<GadgetType> refilled;

        public bool Visible => root.activeSelf;

        public void Init(Transform canvas, System.Action openStore, System.Action<GadgetType> refilled)
        {
            this.openStore = openStore;
            this.refilled = refilled;

            var bg = UIKit.Stretch("RefillPopup", canvas).gameObject.AddComponent<Image>();
            bg.color = Palette.Overlay;
            bg.raycastTarget = true;
            bg.gameObject.AddComponent<CellTap>().OnTap = Hide; // tap outside the card
            root = bg.gameObject;

            var card = UIKit.Image("Card", root.transform, SpriteFactory.Panel, Palette.Frame, new Vector2(760, 680), new Vector2(0, 60));
            card.raycastTarget = true;
            card.gameObject.AddComponent<CellTap>(); // swallows taps on the card so they don't bubble up and close it
            card.gameObject.AddComponent<Outline>().effectColor = Palette.FrameEdge;
            var c = card.rectTransform;

            title = UIKit.Text("Title", c, "", 60, Palette.Text, new Vector2(720, 90), new Vector2(0, 260));
            icon = UIKit.Image("Icon", c, null, Color.white, new Vector2(110, 110), new Vector2(0, 150));
            UIKit.Image("Coin", c, SpriteFactory.Coin, Palette.Coin, new Vector2(48, 48), new Vector2(-60, 55));
            balance = UIKit.Text("Balance", c, "", 44, Palette.Text, new Vector2(300, 60), new Vector2(60, 55), null, TextAnchor.MiddleLeft);

            buy = UIKit.Button("Buy", c, new Vector2(580, 120), new Vector2(0, -55), new Vector2(0.5f, 0.5f), Palette.ButtonPressed, Buy);
            buyLabel = UIKit.Text("Label", buy.transform, "", 46, Color.white, new Vector2(460, 100), new Vector2(-30, 0));
            UIKit.Image("Coin", buy.transform, SpriteFactory.Coin, Palette.Coin, new Vector2(52, 52), new Vector2(225, 0));

            var gc = UIKit.Button("GetCoins", c, new Vector2(320, 60), new Vector2(0, -150), new Vector2(0.5f, 0.5f), Palette.Frame, () => openStore());
            UIKit.Text("Label", gc.transform, "GET COINS ›", 34, Palette.Coin, new Vector2(320, 60));
            getCoins = gc.gameObject;

            ad = UIKit.Button("Ad", c, new Vector2(580, 120), new Vector2(0, -250), new Vector2(0.5f, 0.5f), Palette.Button, WatchAd);
            adLabel = UIKit.Text("Label", ad.transform, "", 46, Palette.Text, new Vector2(560, 100));

            Wallet.Changed += Refresh;
            root.SetActive(false);
        }

        void OnDestroy() => Wallet.Changed -= Refresh;

        public void Show(GadgetType t)
        {
            gadget = t;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            Refresh();
        }

        public void Hide() => root.SetActive(false);

        void Refresh()
        {
            if (root == null || !root.activeSelf) return;
            int price = ShopCatalog.GadgetPrice(gadget);
            bool afford = Wallet.Coins >= price;
            title.text = $"OUT OF {ShopCatalog.GadgetName(gadget)}";
            icon.sprite = GadgetBar.IconOf(gadget);
            icon.color = GadgetBar.ColorOf(gadget);
            balance.text = Wallet.Coins.ToString();
            buyLabel.text = $"BUY 1  ·  {price}";
            buy.interactable = afford;
            getCoins.SetActive(!afford);
            bool adOk = AdService.RewardedAvailable;
            ad.interactable = adOk;
            adLabel.text = adOk ? $"WATCH AD  ·  +{ShopCatalog.AdRewardUses}" : "WATCH AD  ·  SOON";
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
    }
}
