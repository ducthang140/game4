using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace GridPuzzle.Tests
{
    public class EconomyTests
    {
        [Test]
        public void MultiplierFollowsPerfectStreak()
        {
            // P P P P P P N P with 4/4 rewards (perfect) or 3/4 (not).
            bool[] perfect = { true, true, true, true, true, true, false, true };
            int[] expected = { 1, 2, 3, 4, 5, 5, 1, 1 };
            int streak = 0;
            for (int k = 0; k < perfect.Length; k++)
            {
                int got = perfect[k] ? 4 : 3;
                var pay = Economy.ForClear(got, 4, streak);
                Assert.AreEqual(expected[k], pay.Multiplier, $"clear {k}");
                Assert.AreEqual(got * expected[k], pay.Coins, $"clear {k}");
                Assert.AreEqual(perfect[k], pay.Perfect);
                streak = pay.NewStreak;
            }
            Assert.AreEqual(1, streak);
        }

        [Test]
        public void NonPerfectPaysFlatAndResets()
        {
            var pay = Economy.ForClear(2, 5, 7);
            Assert.AreEqual(2, pay.Coins);
            Assert.AreEqual(1, pay.Multiplier);
            Assert.AreEqual(0, pay.NewStreak);
        }

        [Test]
        public void NoRewardStageLeavesStreak()
        {
            var pay = Economy.ForClear(0, 0, 3);
            Assert.AreEqual(0, pay.Coins);
            Assert.AreEqual(3, pay.NewStreak);
        }

        static IEnumerable<int> GadgetPrices() =>
            new[] { GadgetType.Claim, GadgetType.Teleport, GadgetType.Clear }.Select(ShopCatalog.GadgetPrice);

        [Test]
        public void CatalogShape()
        {
            var ps = ShopCatalog.Products;
            Assert.AreEqual(ps.Length, ps.Select(p => p.Id).Distinct().Count(), "unique ids");
            Assert.AreEqual(3, ps.Count(p => p.Coins > 0 && !p.HasGadgets && !p.RemovesAds), "coin packs");
            Assert.AreEqual(2, ps.Count(p => p.HasGadgets), "gadget bundles");
            Assert.AreEqual(1, ps.Count(p => p.RemovesAds), "remove ads");
            Assert.IsTrue(ps.Single(p => p.RemovesAds).OneTime);
            Assert.AreEqual(4.99m, ps.Single(p => p.RemovesAds).PriceUsd);
            Assert.IsTrue(ShopCatalog.GadgetPrice(GadgetType.Claim) < ShopCatalog.GadgetPrice(GadgetType.Teleport));
            Assert.IsTrue(ShopCatalog.GadgetPrice(GadgetType.Teleport) < ShopCatalog.GadgetPrice(GadgetType.Clear));
        }

        [Test]
        public void CoinPacksShareOneRate()
        {
            var rates = ShopCatalog.Products.Where(p => p.Coins > 0 && !p.HasGadgets && !p.RemovesAds)
                .Select(p => (double)p.Coins / (double)p.PriceUsd).ToArray();
            double min = rates.Min(), max = rates.Max();
            Assert.IsTrue(max / min <= 1.03, $"coin-per-dollar rates differ: {min:0.0}..{max:0.0}");
        }

        [Test]
        public void CoinAmountsEndInZeroAndNeverDivideEvenly()
        {
            foreach (int price in GadgetPrices())
                Assert.AreEqual(0, price % 10, $"gadget price {price}");
            foreach (var p in ShopCatalog.Products.Where(p => p.Coins > 0))
            {
                Assert.AreEqual(0, p.Coins % 10, $"{p.Id} coins");
                foreach (int price in GadgetPrices())
                    Assert.AreNotEqual(0, p.Coins % price, $"{p.Id}: {p.Coins} divides by {price}");
            }
        }
    }
}
