using System.Collections.Generic;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class ShopTests
    {
        [Test]
        public void SparksPayAsInThePrototype()
        {
            var w = Sparks.First(stars: 10, medals: 2, today: "2026-12-17");
            Assert.That(w.N, Is.EqualTo(300));
            var parts = new List<string>();
            Assert.That(w.Result(true, 2, 1, null, 0, "2026-12-17", parts), Is.EqualTo(90)); // two new stars and a medal; no small win with new stars
            Assert.That(w.Result(true, 0, 0, null, 0, "2026-12-17", parts), Is.EqualTo(5));
            for (int i = 0; i < 30; i++) w.Result(true, 0, 0, null, 0, "2026-12-17", parts);
            Assert.That(w.Wins, Is.EqualTo(20), "small wins stop at 20 a day");
            Assert.That(w.Result(true, 0, 0, null, 0, "2026-12-18", parts), Is.EqualTo(5), "a new day pays again");
            Assert.That(w.Result(true, 0, 0, "2026-12-18", 4, "2026-12-18", parts), Is.EqualTo(60), "the daily: 30 + 10 per day of the streak after the first");
            Assert.That(w.Result(true, 0, 0, "2026-12-18", 4, "2026-12-18", parts), Is.EqualTo(5), "the daily pays once a day");
            Assert.That(w.Result(true, 0, 0, "2026-12-19", 12, "2026-12-19", parts), Is.EqualTo(100));
            Assert.That(w.Result(false, 0, 0, null, 0, "2026-12-19", parts), Is.Zero);
            Assert.That(Sparks.Load(w.Save()).Save(), Is.EqualTo(w.Save()));
        }

        [Test]
        public void ColoursAndEffectsCostSparks()
        {
            var w = new Sparks { N = 500 }; var s = new Shop();
            Assert.That(s.BuyColour("gold", w), Is.EqualTo(Shop.Buy.Ok));
            Assert.That(w.N, Is.EqualTo(200)); Assert.That(s.Col, Is.EqualTo("gold"));
            Assert.That(s.BuyEffect("petals", w), Is.EqualTo(Shop.Buy.Poor));
            Assert.That(s.BuyColour("gold", w), Is.EqualTo(Shop.Buy.Owned));
            Assert.That(s.Wear("blue"), Is.True); Assert.That(s.Wear("violet"), Is.False);
            var again = Shop.Load(s.Save());
            Assert.That(again.Save(), Is.EqualTo(s.Save()));
        }

        [Test]
        public void AdsBetweenBattlesAreRare()
        {
            var a = new Ads(); a.Left("2026-12-17"); // the first day played
            for (int i = 0; i < 5; i++) a.Battle(true);
            Assert.That(a.Due("2026-12-17", 10_000_000, 20), Is.False, "never on the first day");
            Assert.That(a.Due("2026-12-18", 10_000_000, 5), Is.False, "never in the first 10 levels");
            Assert.That(a.Due("2026-12-18", 10_000_000, 20), Is.True);
            a.ShownBetween(10_000_000);
            a.Battle(true); a.Battle(true); a.Battle(true);
            Assert.That(a.Due("2026-12-18", 10_000_000 + 60_000, 20), Is.False, "at most once in 4 minutes");
            Assert.That(a.Due("2026-12-18", 10_000_000 + Ads.GapMs, 20), Is.True);
            a.Battle(false); a.Battle(false);
            Assert.That(a.Due("2026-12-18", 10_000_000 + Ads.GapMs, 20), Is.False, "not after two losses in a row");
            var iap = new Iap(); var w = new Sparks(); var shop = new Shop();
            Assert.That(iap.Grant("starter", w, shop, a), Is.True);
            Assert.That(w.N, Is.EqualTo(1000)); Assert.That(shop.Own, Does.Contain("gold")); Assert.That(a.Off, Is.True); Assert.That(iap.Got("noads"), Is.True);
            Assert.That(iap.Grant("starter", w, shop, a), Is.False, "once");
            Assert.That(Ads.Load(a.Save()).Save(), Is.EqualTo(a.Save()));
        }
    }
}
