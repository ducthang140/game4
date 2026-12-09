using UnityEngine;

namespace GridPuzzle
{
    /// <summary>The player's coins, gadget uses, perfect-clear streak and purchases, saved in PlayerPrefs.</summary>
    public static class Wallet
    {
        public const string CoinsKey = "gridpuzzle.coins";
        public const string StreakKey = "gridpuzzle.perfect.streak";
        public const string NoAdsKey = "gridpuzzle.noads";
        public const string BoughtKey = "gridpuzzle.bought.";          // + product id: 1 (one-time) or yyyymmdd (daily)
        public const string GadgetUsesKey = "gridpuzzle.gadget.uses.";  // + GadgetType index

        /// <summary>Raised after any change to coins, uses, streak or purchases.</summary>
        public static event System.Action Changed;

        public static int Coins => PlayerPrefs.GetInt(CoinsKey, 0);
        public static int Streak
        {
            get => PlayerPrefs.GetInt(StreakKey, 0);
            set { PlayerPrefs.SetInt(StreakKey, Mathf.Max(0, value)); Save(); }
        }
        public static bool NoAds => PlayerPrefs.GetInt(NoAdsKey, 0) == 1;

        public static void Add(int coins)
        {
            if (coins == 0) return;
            PlayerPrefs.SetInt(CoinsKey, Mathf.Max(0, Coins + coins));
            Save();
        }

        public static bool TrySpend(int coins)
        {
            if (coins < 0 || Coins < coins) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - coins);
            Save();
            return true;
        }

        public static int GadgetUses(GadgetType t) => PlayerPrefs.GetInt(GadgetUsesKey + (int)t, 0);

        public static void AddGadgetUses(GadgetType t, int n)
        {
            if (n == 0) return;
            PlayerPrefs.SetInt(GadgetUsesKey + (int)t, Mathf.Max(0, GadgetUses(t) + n));
            Save();
        }

        /// <summary>Owned for good (one-time) or bought today (daily).</summary>
        public static bool Owns(string id)
        {
            var p = ShopCatalog.Find(id);
            int v = PlayerPrefs.GetInt(BoughtKey + id, 0);
            if (p != null && p.Daily) return v == DailySchedule.Stamp(GameController.Today);
            return v != 0;
        }

        public static bool CanBuy(ShopCatalog.Product p) => !((p.OneTime || p.Daily) && Owns(p.Id));

        /// <summary>Gives the contents of a product (called once its payment has gone through).</summary>
        public static void Grant(ShopCatalog.Product p)
        {
            if (p.Coins > 0) PlayerPrefs.SetInt(CoinsKey, Coins + p.Coins);
            if (p.HasGadgets)
                for (int i = 0; i < Gadgets.Count; i++)
                    PlayerPrefs.SetInt(GadgetUsesKey + i, GadgetUses((GadgetType)i) + p.GadgetUses((GadgetType)i));
            if (p.RemovesAds) PlayerPrefs.SetInt(NoAdsKey, 1);
            if (p.Daily) PlayerPrefs.SetInt(BoughtKey + p.Id, DailySchedule.Stamp(GameController.Today));
            else if (p.OneTime) PlayerPrefs.SetInt(BoughtKey + p.Id, 1);
            Save();
        }

        static void Save()
        {
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
