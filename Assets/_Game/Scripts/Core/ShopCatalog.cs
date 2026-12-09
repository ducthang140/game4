namespace GridPuzzle
{
    /// <summary>
    /// Every price in the game. Coin amounts all end in 0, and no product's coins divide evenly by a gadget price
    /// (so a purchase always leaves some coins over). Coin packs share one coins-per-dollar rate (~131/$).
    /// Real-money products are looked up by Id once IAP is added.
    /// </summary>
    public static class ShopCatalog
    {
        /// <summary>Uses granted by one rewarded ad in the refill popup.</summary>
        public const int AdRewardUses = 1;

        public static int GadgetPrice(GadgetType t)
        {
            switch (t)
            {
                case GadgetType.Clear: return 270;
                case GadgetType.Teleport: return 180;
                default: return 60;
            }
        }

        public static string GadgetName(GadgetType t)
        {
            switch (t)
            {
                case GadgetType.Clear: return "CLEAR";
                case GadgetType.Teleport: return "TELEPORT";
                default: return "CLAIM";
            }
        }

        public sealed class Product
        {
            public string Id, Title, PriceLabel;
            public decimal PriceUsd;
            public int Coins;
            /// <summary>Uses granted per GadgetType index (null = none).</summary>
            public int[] Gadgets;
            public bool RemovesAds;
            /// <summary>Can be bought once ever.</summary>
            public bool OneTime;
            /// <summary>Can be bought once per day.</summary>
            public bool Daily;

            public int GadgetUses(GadgetType t) => Gadgets == null ? 0 : Gadgets[(int)t];
            public bool HasGadgets => Gadgets != null;
        }

        static int[] Each(int n) => new[] { n, n, n };

        public static readonly Product[] Products =
        {
            new Product { Id = "coins_s", Title = "HANDFUL OF COINS", PriceLabel = "$0.99", PriceUsd = 0.99m, Coins = 130 },
            new Product { Id = "coins_m", Title = "POUCH OF COINS", PriceLabel = "$4.99", PriceUsd = 4.99m, Coins = 650 },
            new Product { Id = "coins_l", Title = "CHEST OF COINS", PriceLabel = "$9.99", PriceUsd = 9.99m, Coins = 1310 },
            new Product { Id = "daily_deal", Title = "DAILY DEAL", PriceLabel = "$1.99", PriceUsd = 1.99m, Coins = 140, Gadgets = Each(2), Daily = true },
            new Product { Id = "toolkit", Title = "TOOLKIT", PriceLabel = "$4.99", PriceUsd = 4.99m, Coins = 340, Gadgets = Each(3) },
            new Product { Id = "no_ads", Title = "REMOVE ADS", PriceLabel = "$4.99", PriceUsd = 4.99m, RemovesAds = true, OneTime = true },
        };

        public static Product Find(string id)
        {
            foreach (var p in Products) if (p.Id == id) return p;
            return null;
        }
    }
}
