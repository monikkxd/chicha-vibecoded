using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Palatro.Core.Tests
{
    public class OfferRoundTests
    {
        static Card C(Section section, Sector sector, int level) => StandardDeck.Make(section, sector, level);

        static Offer OfferFor(long minScore, OfferModifier modifier = OfferModifier.None) =>
            new Offer("Prueba", Sector.Technology, minScore, modifier);

        /// <summary>Ronda sin barajar: la mano son las 8 primeras cartas del mazo estándar.</summary>
        static OfferRound Round(long minScore = 1_000_000, OfferModifier modifier = OfferModifier.None) =>
            new OfferRound(OfferFor(minScore, modifier), StandardDeck.Create(), null);

        static Card InHand(OfferRound round, Section section) => round.Hand.First(c => c.Section == section);

        [Test]
        public void Start_Draws8_AndKeepsTheRest()
        {
            var round = Round();
            Assert.AreEqual(8, round.Hand.Count);
            Assert.AreEqual(40, round.DrawPileCount);
            Assert.AreEqual(1, round.Roll);
            Assert.AreEqual(3, round.DiscardsLeft);
        }

        [Test]
        public void Shuffle_IsDeterministicWithSeed()
        {
            var a = new OfferRound(OfferFor(1), StandardDeck.Create(), new System.Random(42));
            var b = new OfferRound(OfferFor(1), StandardDeck.Create(), new System.Random(42));
            CollectionAssert.AreEqual(a.Hand.Select(c => c.Name), b.Hand.Select(c => c.Name));
        }

        [Test]
        public void Slots_OpenOnePerRoll()
        {
            var round = Round();
            Assert.IsTrue(round.IsSlotOpen(Section.Education, 0));
            Assert.IsFalse(round.IsSlotOpen(Section.Education, 1));

            round.Send();
            Assert.AreEqual(2, round.Roll);
            Assert.IsTrue(round.IsSlotOpen(Section.Skills, 1));
            Assert.IsFalse(round.IsSlotOpen(Section.Skills, 2));
        }

        [Test]
        public void Place_InClosedSlot_Fails()
        {
            var round = Round();
            var card = InHand(round, Section.Education);
            Assert.IsFalse(round.TryPlace(card, 1, out var error));
            Assert.IsNotNull(error);
            Assert.Contains(card, round.Hand.ToList());
        }

        [Test]
        public void Place_MovesCardFromHandToBoard_WithoutRefilling()
        {
            var round = Round();
            var card = InHand(round, Section.Education);
            Assert.IsTrue(round.TryPlace(card, 0, out _));
            Assert.AreSame(card, round.Board.Get(Section.Education, 0));
            Assert.AreEqual(7, round.Hand.Count);
        }

        [Test]
        public void Swap_SendsReplacedCardToDiscard()
        {
            var round = Round();
            var first = round.Hand.Where(c => c.Section == Section.Education).ElementAt(0);
            var second = round.Hand.Where(c => c.Section == Section.Education).ElementAt(1);

            round.TryPlace(first, 0, out _);
            Assert.IsTrue(round.TryPlace(second, 0, out _));
            Assert.AreSame(second, round.Board.Get(Section.Education, 0));
            CollectionAssert.Contains(round.DiscardPile.ToList(), first);
            CollectionAssert.DoesNotContain(round.Hand.ToList(), first);
        }

        [Test]
        public void Discard_DrawsSameAmount_AndCountsPerOffer()
        {
            var round = Round();
            for (int i = 0; i < 3; i++)
            {
                var two = round.Hand.Take(2).ToList();
                Assert.IsTrue(round.TryDiscard(two, out _));
                Assert.AreEqual(8, round.Hand.Count);
                round.Send(); // los descartes no se recuperan al cambiar de tirada
                if (round.State != RoundState.Playing) break;
            }
            Assert.AreEqual(0, round.DiscardsLeft);
        }

        [Test]
        public void Discard_FailsWithoutDiscardsLeft()
        {
            var round = Round();
            for (int i = 0; i < 3; i++) round.TryDiscard(new[] { round.Hand[0] }, out _);
            Assert.IsFalse(round.TryDiscard(new[] { round.Hand[0] }, out var error));
            Assert.IsNotNull(error);
        }

        [Test]
        public void Send_RefillsHandTo8()
        {
            var round = Round();
            round.TryPlace(InHand(round, Section.Education), 0, out _);
            round.Send();
            Assert.AreEqual(8, round.Hand.Count);
        }

        [Test]
        public void Send_AccumulatesAndWinsEarly()
        {
            var round = Round(minScore: 1);
            round.TryPlace(InHand(round, Section.Education), 0, out _);
            round.Send();
            Assert.AreEqual(RoundState.Won, round.State);
            Assert.AreEqual(2, round.UnusedRolls);
        }

        [Test]
        public void Send_LosesAfterLastRollBelowMinimum()
        {
            var round = Round();
            round.Send();
            round.Send();
            Assert.AreEqual(RoundState.Playing, round.State);
            round.Send();
            Assert.AreEqual(RoundState.Lost, round.State);
        }

        [Test]
        public void Accumulated_RescoresWholeCvEachRoll()
        {
            var round = Round();
            round.TryPlace(InHand(round, Section.Education), 0, out _);
            long first = round.Send().Points;
            long second = round.Send().Points;
            Assert.AreEqual(first, second);
            Assert.AreEqual(first * 2, round.Accumulated);
        }

        [Test]
        public void SevenPhaseProcess_HasTwoRolls()
        {
            var round = Round(modifier: OfferModifier.SevenPhaseProcess);
            round.Send();
            round.Send();
            Assert.AreEqual(RoundState.Lost, round.State);
        }

        [Test]
        public void WeAreAFamily_NoDiscardsNoSwaps()
        {
            var round = Round(modifier: OfferModifier.WeAreAFamily);
            Assert.AreEqual(0, round.DiscardsLeft);
            var edu = round.Hand.Where(c => c.Section == Section.Education).ToList();
            Assert.IsTrue(round.TryPlace(edu[0], 0, out _));
            Assert.IsFalse(round.TryPlace(edu[1], 0, out _));
        }

        [Test]
        public void ProvenExperience_RejectsLowLevelExperience()
        {
            var deck = new List<Card> { C(Section.Experience, Sector.Sales, 1), C(Section.Experience, Sector.Sales, 3) };
            var round = new OfferRound(OfferFor(1, OfferModifier.ProvenExperienceRequired), deck, null);
            Assert.IsFalse(round.TryPlace(round.Hand[0], 0, out _));
            Assert.IsTrue(round.TryPlace(round.Hand[1], 0, out _));
        }

        [Test]
        public void Catalog_HasEightOffers_WithTwoTraps()
        {
            Assert.AreEqual(8, OfferCatalog.Default.Count);
            Assert.AreEqual(2, OfferCatalog.Default.Count(o => o.Modifier != OfferModifier.None));
        }
    }
}
