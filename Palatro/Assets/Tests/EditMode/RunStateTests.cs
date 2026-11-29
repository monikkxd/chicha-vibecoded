using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Palatro.Core.Jokers;

namespace Palatro.Core.Tests
{
    public class RunStateTests
    {
        static Card C(Section section, Sector sector, int level) => StandardDeck.Make(section, sector, level);

        static Offer Easy(string name = "Fácil") => new Offer(name, Sector.Technology, 1);
        static Offer Impossible() => new Offer("Imposible", Sector.Technology, long.MaxValue);

        /// <summary>Sin barajar: la mano son las 8 primeras cartas del mazo estándar (todas de Formación).</summary>
        static RunState Run(int money, params Offer[] offers) =>
            new RunState(StandardDeck.Create(), null, new FixedOffers(offers), money);

        /// <summary>Empieza la oferta actual si hace falta, coloca una carta en el hueco 1 y envía.</summary>
        static void PlayOneCardAndSend(RunState run)
        {
            if (run.Phase == RunPhase.ChoosingOffer) run.PlayCurrent();
            var round = run.CurrentRound;
            var card = round.Hand.First(c => round.CheckPlace(c, 0) == null);
            round.TryPlace(card, 0, out _);
            run.Send();
        }

        [Test]
        public void Economy_InterestIsOnePerFive_CappedAtFive()
        {
            Assert.AreEqual(0, Economy.InterestFor(4));
            Assert.AreEqual(1, Economy.InterestFor(5));
            Assert.AreEqual(2, Economy.InterestFor(14));
            Assert.AreEqual(5, Economy.InterestFor(25));
            Assert.AreEqual(5, Economy.InterestFor(100));
        }

        [Test]
        public void Starts_ChoosingThePochaOfAnte1()
        {
            var run = Run(0, Easy());
            Assert.AreEqual(RunPhase.ChoosingOffer, run.Phase);
            Assert.AreEqual(1, run.Ante);
            Assert.AreEqual(OfferTier.Small, run.CurrentTier);
            CollectionAssert.AreEqual(new[] { OfferStatus.Current, OfferStatus.Upcoming, OfferStatus.Upcoming }, run.AnteStatuses);
            Assert.IsNull(run.CurrentRound);
            Assert.IsTrue(run.CanSkip);
        }

        [Test]
        public void WinOnFirstRoll_PaysRewardPlusTwoUnusedRolls()
        {
            var run = Run(0, Easy());
            PlayOneCardAndSend(run);

            Assert.AreEqual(RunPhase.OfferCleared, run.Phase);
            Assert.AreEqual(4, run.LastPayout.OfferReward);
            Assert.AreEqual(2, run.LastPayout.UnusedRolls);
            Assert.AreEqual(0, run.LastPayout.Interest);
            Assert.AreEqual(6, run.Money);
            Assert.AreEqual(OfferStatus.Cleared, run.AnteStatuses[0]);
        }

        [Test]
        public void Interest_UsesMoneyBeforePayout()
        {
            var run = Run(12, Easy());
            PlayOneCardAndSend(run);
            Assert.AreEqual(2, run.LastPayout.Interest);
            Assert.AreEqual(12 + 4 + 2 + 2, run.Money);
        }

        [Test]
        public void Reconversion_PaysOncePerOffer()
        {
            // Formación y Experiencia de sectores distintos en el hueco 1, oferta que pide 2 envíos.
            var deck = new List<Card> { C(Section.Education, Sector.Technology, 3), C(Section.Experience, Sector.Sales, 3) };
            deck.AddRange(StandardDeck.Create());
            var offer = new Offer("Dos envíos", Sector.Operations, 300); // cada envío: 120 + 100 = 220
            var run = new RunState(deck, null, new FixedOffers(offer));
            run.PlayCurrent();

            var round = run.CurrentRound;
            round.TryPlace(round.Hand[0], 0, out _);
            round.TryPlace(round.Hand[0], 0, out _);
            run.Send();
            Assert.AreEqual(RunPhase.InOffer, run.Phase);
            run.Send();

            Assert.AreEqual(RunPhase.OfferCleared, run.Phase);
            Assert.AreEqual(4, run.LastPayout.ReconversionReward);
            Assert.AreEqual(4 + 1 + 4, run.Money); // oferta + 1 tirada sobrante + Reconversión
        }

        [Test]
        public void LosingAnOffer_EndsTheRun()
        {
            var run = Run(0, Impossible());
            run.PlayCurrent();
            run.Send();
            run.Send();
            Assert.AreEqual(RunPhase.InOffer, run.Phase);
            run.Send();
            Assert.AreEqual(RunPhase.Defeat, run.Phase);
            Assert.AreEqual(0, run.Money);
            Assert.Throws<System.InvalidOperationException>(() => run.LeaveShop());
            Assert.Throws<System.InvalidOperationException>(() => run.PlayCurrent());
        }

        [Test]
        public void LeaveShop_GoesToTheNextOfferOfTheAnte_WithAFreshRound()
        {
            var run = Run(0, Easy("Pocha"), Easy("Tocha"), Easy("Jefe"));
            PlayOneCardAndSend(run);
            run.LeaveShop();

            Assert.AreEqual(RunPhase.ChoosingOffer, run.Phase);
            Assert.AreEqual(OfferTier.Big, run.CurrentTier);
            Assert.AreEqual("Tocha", run.CurrentOffer.Company);
            CollectionAssert.AreEqual(new[] { OfferStatus.Cleared, OfferStatus.Current, OfferStatus.Upcoming }, run.AnteStatuses);

            run.PlayCurrent();
            Assert.AreEqual(1, run.CurrentRound.Roll);
            Assert.AreEqual(8, run.CurrentRound.Hand.Count);
            Assert.AreEqual(40, run.CurrentRound.DrawPileCount);
            Assert.IsFalse(run.CurrentRound.Board.OccupiedSlots().Any());
        }

        [Test]
        public void ClearingTheBoss_StartsTheNextAnte()
        {
            var run = Run(0, Easy());
            for (int i = 0; i < 3; i++)
            {
                PlayOneCardAndSend(run);
                Assert.AreEqual(RunPhase.OfferCleared, run.Phase);
                run.LeaveShop();
            }
            Assert.AreEqual(2, run.Ante);
            Assert.AreEqual(OfferTier.Small, run.CurrentTier);
            Assert.AreEqual(2, run.CurrentOffer.Ante);
            CollectionAssert.AreEqual(new[] { OfferStatus.Current, OfferStatus.Upcoming, OfferStatus.Upcoming }, run.AnteStatuses);
            Assert.AreEqual(3, run.OffersCleared);
        }

        [Test]
        public void Skip_GivesAFreeJoker_AndMovesOn()
        {
            var run = Run(0, Easy());
            var reward = run.Skip();

            Assert.IsTrue(reward.Equipped);
            Assert.AreEqual(1, run.Jokers.Count);
            Assert.AreSame(reward.Joker, run.Jokers[0]);
            Assert.AreEqual(0, run.Money);
            Assert.AreEqual(OfferTier.Big, run.CurrentTier);
            Assert.AreEqual(OfferStatus.Skipped, run.AnteStatuses[0]);
            Assert.AreEqual(RunPhase.ChoosingOffer, run.Phase);
        }

        [Test]
        public void Skip_WithFullBar_PaysTheJokerPrice()
        {
            var run = Run(0, Easy());
            foreach (var id in JokerCatalog.AllIds.Take(RunState.MaxJokers)) run.AddJoker(JokerCatalog.Create(id, null));
            var reward = run.Skip();
            Assert.IsFalse(reward.Equipped);
            Assert.AreEqual(RunState.MaxJokers, run.Jokers.Count);
            Assert.AreEqual(reward.Joker.Price, run.Money);
        }

        [Test]
        public void TheBoss_CannotBeSkipped()
        {
            var run = Run(0, Easy());
            run.Skip();
            run.Skip();
            Assert.AreEqual(OfferTier.Boss, run.CurrentTier);
            Assert.IsFalse(run.CanSkip);
            Assert.Throws<System.InvalidOperationException>(() => run.Skip());
        }

        [Test]
        public void CannotSendOrPlayAtTheWrongTime()
        {
            var run = Run(0, Easy());
            Assert.Throws<System.InvalidOperationException>(() => run.Send());
            Assert.Throws<System.InvalidOperationException>(() => run.LeaveShop());
            run.PlayCurrent();
            Assert.Throws<System.InvalidOperationException>(() => run.PlayCurrent());
            Assert.IsFalse(run.CanSkip);
        }

        [Test]
        public void TrySpend_FailsWithoutEnoughMoney()
        {
            var run = Run(5, Easy());
            Assert.IsFalse(run.TrySpend(6));
            Assert.IsTrue(run.TrySpend(5));
            Assert.AreEqual(0, run.Money);
        }

        [Test]
        public void StandardRun_StartsWithAGeneratedAnte()
        {
            var run = RunState.NewStandard(new System.Random(1));
            Assert.AreEqual(1, run.Ante);
            Assert.AreEqual(48, run.Deck.Count);
            Assert.AreEqual(Economy.StartingMoney, run.Money);
            CollectionAssert.AreEqual(new[] { OfferTier.Small, OfferTier.Big, OfferTier.Boss }, run.AnteOffers.Select(o => o.Tier));
            CollectionAssert.AreEqual(new long[] { 9_000, 16_000, 28_000 }, run.AnteOffers.Select(o => o.MinScore));
            Assert.AreNotEqual(OfferModifier.None, run.AnteOffers[2].Modifier);
        }
    }
}
