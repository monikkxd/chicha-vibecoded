using System.Linq;
using NUnit.Framework;
using Palatro.Core.Jokers;

namespace Palatro.Core.Tests
{
    public class ShopTests
    {
        static Offer Easy(string name = "Fácil", Sector sector = Sector.Technology) => new Offer(name, sector, 1);

        /// <summary>Partida que ya ha superado la primera oferta y tiene la tienda abierta.</summary>
        static RunState ClearedRun(int money, params Offer[] offers)
        {
            if (offers.Length == 0) offers = new[] { Easy("A"), Easy("B"), Easy("C") };
            var run = new RunState(offers, StandardDeck.Create(), new System.Random(7), money);
            var round = run.CurrentRound;
            round.TryPlace(round.Hand.First(c => round.CheckPlace(c, 0) == null), 0, out _);
            run.Send();
            Assert.AreEqual(RunPhase.OfferCleared, run.Phase);
            return run;
        }

        [Test]
        public void ShopOpensAfterClearingAnOffer_WithTwoItems()
        {
            var run = ClearedRun(0);
            Assert.IsNotNull(run.Shop);
            Assert.AreEqual(Shop.ItemCount, run.Shop.Items.Count);
            run.NextOffer();
            Assert.IsNull(run.Shop);
        }

        [Test]
        public void NoShopAfterTheLastOffer()
        {
            var run = new RunState(new[] { Easy() }, StandardDeck.Create(), null);
            run.CurrentRound.TryPlace(run.CurrentRound.Hand[0], 0, out _);
            run.Send();
            Assert.AreEqual(RunPhase.Victory, run.Phase);
            Assert.IsNull(run.Shop);
        }

        [Test]
        public void Reroll_CostsTwo()
        {
            var run = ClearedRun(0);
            int money = run.Money;
            Assert.IsTrue(run.Shop.TryReroll(out _));
            Assert.AreEqual(money - Shop.RerollCost, run.Money);
        }

        [Test]
        public void Reroll_FailsWithoutMoney()
        {
            var run = ClearedRun(0);
            run.TrySpend(run.Money);
            Assert.IsFalse(run.Shop.TryReroll(out var error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void BuyCertificate_EquipsJoker()
        {
            var run = ClearedRun(20);
            var item = ShopItem.Certificate(new LinkedInPremium());
            run.Shop.ReplaceItems(new[] { item });
            int money = run.Money;

            Assert.IsTrue(run.Shop.TryBuy(item, null, out _));
            Assert.AreEqual(money - item.Price, run.Money);
            Assert.AreEqual(LinkedInPremium.JokerId, run.Jokers.Single().Id);
            Assert.IsFalse(run.Shop.TryBuy(item, null, out _)); // vendido
        }

        [Test]
        public void BuyCertificate_FailsWithFullBar()
        {
            var run = ClearedRun(100);
            foreach (var id in JokerCatalog.AllIds.Take(RunState.MaxJokers))
                run.AddJoker(JokerCatalog.Create(id, null));
            var item = ShopItem.Certificate(new ErasmusPrague());
            run.Shop.ReplaceItems(new[] { item });
            Assert.IsFalse(run.Shop.TryBuy(item, null, out var error));
            StringAssert.Contains("ranuras", error);
        }

        [Test]
        public void Buy_FailsWithoutMoney()
        {
            var run = ClearedRun(0);
            run.TrySpend(run.Money);
            var item = ShopItem.Strike();
            run.Shop.ReplaceItems(new[] { item });
            Assert.IsFalse(run.Shop.TryBuy(item, run.Deck[0], out _));
            Assert.AreEqual(48, run.Deck.Count);
        }

        [Test]
        public void Course_AddsCardToDeck_AndItShowsUpNextOffer()
        {
            var run = ClearedRun(20);
            var card = StandardDeck.Make(Section.Experience, Sector.Sales, 4);
            var item = ShopItem.Course(card);
            run.Shop.ReplaceItems(new[] { item });
            Assert.IsTrue(run.Shop.TryBuy(item, null, out _));
            Assert.AreEqual(49, run.Deck.Count);

            run.NextOffer();
            Assert.AreEqual(49, run.CurrentRound.Hand.Count + run.CurrentRound.DrawPileCount);
        }

        [Test]
        public void Master_UpgradesChosenCard()
        {
            var run = ClearedRun(20);
            var target = run.Deck.First(c => c.Section == Section.Education && c.Level == 2);
            var item = ShopItem.Master();
            run.Shop.ReplaceItems(new[] { item });

            Assert.IsTrue(run.Shop.TryBuy(item, target, out _));
            CollectionAssert.DoesNotContain(run.Deck, target);
            // El mazo estándar ya tenía una de nivel 3 de ese sector: ahora hay dos.
            Assert.AreEqual(2, run.Deck.Count(c => c.Section == target.Section && c.Sector == target.Sector && c.Level == 3));
            Assert.AreEqual(48, run.Deck.Count);
        }

        [Test]
        public void Master_RejectsMaxLevelCard()
        {
            var run = ClearedRun(20);
            var item = ShopItem.Master();
            run.Shop.ReplaceItems(new[] { item });
            var top = run.Deck.First(c => c.Level == Card.MaxLevel);
            Assert.IsFalse(run.Shop.IsValidTarget(item, top));
            Assert.IsFalse(run.Shop.TryBuy(item, top, out _));
        }

        [Test]
        public void Strike_RemovesCard_DownToMinimum()
        {
            var run = ClearedRun(1000);
            while (run.Deck.Count > Shop.MinDeckSize)
            {
                var item = ShopItem.Strike();
                run.Shop.ReplaceItems(new[] { item });
                Assert.IsTrue(run.Shop.TryBuy(item, run.Deck[0], out var error), error);
            }
            var last = ShopItem.Strike();
            run.Shop.ReplaceItems(new[] { last });
            Assert.IsFalse(run.Shop.TryBuy(last, run.Deck[0], out _));
            Assert.AreEqual(Shop.MinDeckSize, run.Deck.Count);
        }

        [Test]
        public void RandomStock_NeverOffersOwnedOrDuplicateJokers()
        {
            var run = ClearedRun(1000);
            foreach (var id in JokerCatalog.AllIds.Take(4)) run.AddJoker(JokerCatalog.Create(id, null));
            for (int i = 0; i < 200; i++)
            {
                run.Shop.TryReroll(out _);
                var ids = run.Shop.Items.Where(it => it.Joker != null).Select(it => it.Joker.Id).ToList();
                Assert.AreEqual(ids.Count, ids.Distinct().Count());
                Assert.IsFalse(ids.Any(id => run.Jokers.Any(j => j.Id == id)));
            }
        }

        [Test]
        public void JokerBar_CanBeReorderedAndTrimmedOnlyInShop()
        {
            var run = ClearedRun(0);
            run.AddJoker(new LinkedInPremium());
            run.AddJoker(new BossCousin());
            Assert.IsTrue(run.TryMoveJoker(1, 0, out _));
            Assert.AreEqual(BossCousin.JokerId, run.Jokers[0].Id);
            Assert.IsTrue(run.TryRemoveJoker(0, out _));
            Assert.AreEqual(LinkedInPremium.JokerId, run.Jokers.Single().Id);

            run.NextOffer();
            Assert.IsFalse(run.TryRemoveJoker(0, out _));
        }

        [Test]
        public void JokersScoreInsideTheRun()
        {
            var run = ClearedRun(0);
            run.AddJoker(new LinkedInPremium());
            run.NextOffer();
            var round = run.CurrentRound;
            round.TryPlace(round.Hand.First(c => round.CheckPlace(c, 0) == null), 0, out _);
            var result = run.Send();
            Assert.IsTrue(result.Fired(LinkedInPremium.JokerId));
        }

        [Test]
        public void NativeEnglish_IsDestroyedWhenATechOfferStarts()
        {
            var run = ClearedRun(0, Easy("A", Sector.Sales), Easy("B", Sector.Technology));
            run.AddJoker(new NativeEnglish());
            run.NextOffer();
            Assert.AreEqual(0, run.Jokers.Count);
            Assert.AreEqual(1, run.Notices.Count);
        }

        [Test]
        public void Erasmus_GrowsAcrossTheRun()
        {
            var run = ClearedRun(0);
            var erasmus = new ErasmusPrague();
            run.AddJoker(erasmus);
            run.NextOffer();
            var round = run.CurrentRound;
            round.TryPlace(round.Hand.First(c => round.CheckPlace(c, 0) == null), 0, out _);
            run.Send();
            Assert.AreEqual(1, erasmus.Bonus);
        }

        [Test]
        public void FontArial9_AddsSlotEachOffer()
        {
            var run = ClearedRun(0);
            run.AddJoker(new FontArial9(Section.Experience));
            run.NextOffer();
            Assert.AreEqual(4, run.CurrentRound.Board.SlotCount(Section.Experience));
        }
    }
}
