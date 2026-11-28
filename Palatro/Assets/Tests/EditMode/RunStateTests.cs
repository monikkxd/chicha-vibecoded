using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Palatro.Core.Tests
{
    public class RunStateTests
    {
        static Card C(Section section, Sector sector, int level) => StandardDeck.Make(section, sector, level);

        static Offer Easy(string name = "Fácil") => new Offer(name, Sector.Technology, 1);
        static Offer Impossible() => new Offer("Imposible", Sector.Technology, long.MaxValue);

        /// <summary>Sin barajar: la mano son las 8 primeras cartas del mazo estándar (todas de Formación).</summary>
        static RunState Run(IReadOnlyList<Offer> offers, int money = 0) =>
            new RunState(offers, StandardDeck.Create(), null, money);

        /// <summary>Coloca la primera carta de la mano en el hueco 1 y envía.</summary>
        static void PlayOneCardAndSend(RunState run)
        {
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
        public void WinOnFirstRoll_PaysRewardPlusTwoUnusedRolls()
        {
            var run = Run(new[] { Easy(), Easy() });
            PlayOneCardAndSend(run);

            Assert.AreEqual(RunPhase.OfferCleared, run.Phase);
            Assert.AreEqual(4, run.LastPayout.OfferReward);
            Assert.AreEqual(2, run.LastPayout.UnusedRolls);
            Assert.AreEqual(0, run.LastPayout.Interest);
            Assert.AreEqual(6, run.Money);
        }

        [Test]
        public void Interest_UsesMoneyBeforePayout()
        {
            var run = Run(new[] { Easy(), Easy() }, money: 12);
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
            var run = new RunState(new[] { offer, Easy() }, deck, null);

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
            var run = Run(new[] { Impossible(), Easy() });
            run.Send();
            run.Send();
            Assert.AreEqual(RunPhase.InOffer, run.Phase);
            run.Send();
            Assert.AreEqual(RunPhase.Defeat, run.Phase);
            Assert.AreEqual(0, run.Money);
            Assert.Throws<System.InvalidOperationException>(() => run.NextOffer());
        }

        [Test]
        public void NextOffer_StartsFreshRoundWithFullDeck()
        {
            var run = Run(new[] { Easy("A"), Easy("B") });
            PlayOneCardAndSend(run);
            run.NextOffer();

            Assert.AreEqual(RunPhase.InOffer, run.Phase);
            Assert.AreEqual("B", run.CurrentOffer.Company);
            Assert.AreEqual(1, run.CurrentRound.Roll);
            Assert.AreEqual(8, run.CurrentRound.Hand.Count);
            Assert.AreEqual(40, run.CurrentRound.DrawPileCount);
            Assert.IsFalse(run.CurrentRound.Board.OccupiedSlots().Any());
        }

        [Test]
        public void ClearingLastOffer_IsVictory()
        {
            var run = Run(new[] { Easy("A"), Easy("B") });
            PlayOneCardAndSend(run);
            run.NextOffer();
            PlayOneCardAndSend(run);
            Assert.AreEqual(RunPhase.Victory, run.Phase);
        }

        [Test]
        public void CannotSendOrAdvanceAtWrongTime()
        {
            var run = Run(new[] { Easy("A"), Easy("B") });
            Assert.Throws<System.InvalidOperationException>(() => run.NextOffer());
            PlayOneCardAndSend(run);
            Assert.Throws<System.InvalidOperationException>(() => run.Send());
        }

        [Test]
        public void TrySpend_FailsWithoutEnoughMoney()
        {
            var run = Run(new[] { Easy() }, money: 5);
            Assert.IsFalse(run.TrySpend(6));
            Assert.IsTrue(run.TrySpend(5));
            Assert.AreEqual(0, run.Money);
        }

        [Test]
        public void StandardRun_StartsAtMercapollo()
        {
            var run = RunState.NewStandard(new System.Random(1));
            Assert.AreEqual("Mercapollo", run.CurrentOffer.Company);
            Assert.AreEqual(48, run.Deck.Count);
            Assert.AreEqual(Economy.StartingMoney, run.Money);
        }
    }
}
