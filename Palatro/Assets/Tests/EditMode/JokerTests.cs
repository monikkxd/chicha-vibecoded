using System.Linq;
using NUnit.Framework;
using Palatro.Core.Jokers;
using Palatro.Core.Scoring;

namespace Palatro.Core.Tests
{
    public class JokerTests
    {
        const Section Edu = Section.Education;
        const Section Exp = Section.Experience;
        const Section Skl = Section.Skills;

        static Card C(Section section, Sector sector, int level) => StandardDeck.Make(section, sector, level);
        static Offer OfferFor(Sector sector, long minScore = 1000) => new Offer("Prueba", sector, minScore);

        /// <summary>Random que siempre devuelve el mismo valor.</summary>
        sealed class FixedRandom : System.Random
        {
            readonly double value;
            public FixedRandom(double value) => this.value = value;
            public override double NextDouble() => value;
        }

        static ScoreResult Score(CVBoard board, Offer offer, params Joker[] jokers) =>
            ScoreEvaluator.Evaluate(board, offer, jokers);

        /// <summary>Un curso de Operaciones en Formación h1: 40 fichas (oferta de Tecnología), sin combos.</summary>
        static CVBoard OneCard()
        {
            var board = new CVBoard();
            board.Place(C(Edu, Sector.Operations, 1), 0);
            return board;
        }

        [Test]
        public void Catalog_CreatesAllTwelve_WithUniqueIds()
        {
            var jokers = JokerCatalog.AllIds.Select(id => JokerCatalog.Create(id, new System.Random(1))).ToList();
            Assert.AreEqual(12, jokers.Count);
            Assert.AreEqual(12, jokers.Select(j => j.Id).Distinct().Count());
            Assert.IsTrue(jokers.All(j => j.Price >= 5 && j.Price <= 8));
        }

        [Test]
        public void LinkedInPremium_AddsFourMult()
        {
            Assert.AreEqual(5, Score(OneCard(), OfferFor(Sector.Technology), new LinkedInPremium()).Mult);
        }

        [Test]
        public void Forklift_OnlyInOperationsOffers()
        {
            Assert.AreEqual(40 + 0, Score(OneCard(), OfferFor(Sector.Technology), new ForkliftLicense()).Chips);
            Assert.AreEqual(80 + 80, Score(OneCard(), OfferFor(Sector.Operations), new ForkliftLicense()).Chips);
        }

        [Test]
        public void NativeEnglish_AddsChips_AndDiesInTechOffers()
        {
            var joker = new NativeEnglish();
            Assert.AreEqual(100, Score(OneCard(), OfferFor(Sector.Technology), joker).Chips);
            Assert.IsTrue(joker.DestroyedAtStartOf(OfferFor(Sector.Technology)));
            Assert.IsFalse(joker.DestroyedAtStartOf(OfferFor(Sector.Sales)));
        }

        [Test]
        public void BossCousin_OnlyBelow50000()
        {
            Assert.AreEqual(3, Score(OneCard(), OfferFor(Sector.Technology, 49_999), new BossCousin()).Mult);
            Assert.AreEqual(1, Score(OneCard(), OfferFor(Sector.Technology, 50_000), new BossCousin()).Mult);
        }

        [Test]
        public void DoneEverything_TwoPerDistinctSector()
        {
            var board = OneCard();
            board.Place(C(Exp, Sector.Sales, 1), 0);   // Reconversión: no da mult
            board.Place(C(Skl, Sector.Sales, 1), 0);
            Assert.AreEqual(1 + 4, Score(board, OfferFor(Sector.Technology), new DoneEverything()).Mult);
        }

        [Test]
        public void Erasmus_GrowsWithEachClearedOffer()
        {
            var joker = new ErasmusPrague();
            Assert.AreEqual(1, Score(OneCard(), OfferFor(Sector.Technology), joker).Mult);
            joker.OnOfferCleared();
            joker.OnOfferCleared();
            Assert.AreEqual(3, Score(OneCard(), OfferFor(Sector.Technology), joker).Mult);
        }

        [Test]
        public void MinimalistCv_NeedsAnEmptySection()
        {
            Assert.AreEqual(2, Score(OneCard(), OfferFor(Sector.Technology), new MinimalistCv()).Mult);

            var full = OneCard();
            full.Place(C(Exp, Sector.Sales, 1), 0);
            full.Place(C(Skl, Sector.Sales, 1), 0);
            Assert.AreEqual(1, Score(full, OfferFor(Sector.Technology), new MinimalistCv()).Mult);
        }

        [Test]
        public void ProactiveAndResolutive_ThreePerSkillCard()
        {
            var board = new CVBoard();
            board.Place(C(Skl, Sector.Sales, 1), 0);
            board.Place(C(Skl, Sector.Creativity, 1), 1);
            Assert.AreEqual(1 + 6, Score(board, OfferFor(Sector.Technology), new ProactiveAndResolutive()).Mult);
        }

        [Test]
        public void CanvaTemplate_ThirdSlotCountsAsOne()
        {
            var board = new CVBoard();
            board.Place(C(Edu, Sector.Operations, 1), 2); // 20 × 0,5 → 20 × 1
            Assert.AreEqual(20, Score(board, OfferFor(Sector.Technology), new CanvaTemplate()).Chips);
        }

        [Test]
        public void CanvaTemplate_DoesNotLowerBottomUpSlot()
        {
            var board = new CVBoard();
            board.Place(C(Edu, Sector.Operations, 1), 2); // lee de abajo arriba: ×2
            var offer = new Offer("Al revés", Sector.Technology, 1000, OfferModifier.ReadsBottomUp);
            Assert.AreEqual(40, Score(board, offer, new CanvaTemplate()).Chips);
        }

        [Test]
        public void FontArial9_AddsFourthSlotAtQuarter()
        {
            var joker = new FontArial9(Section.Skills);
            var round = new OfferRound(OfferFor(Sector.Technology), StandardDeck.Create(), null, new IScoringEffect[] { joker });
            joker.OnOfferStarted(round);

            Assert.AreEqual(4, round.Board.SlotCount(Section.Skills));
            Assert.AreEqual(3, round.Board.SlotCount(Section.Education));
            Assert.IsTrue(round.IsSlotOpen(Section.Skills, 3));

            round.Board.Place(C(Skl, Sector.Operations, 4), 3); // 50 × 0,25
            Assert.AreEqual(12.5, Score(round.Board, OfferFor(Sector.Technology), joker).Chips);
        }

        [Test]
        public void ReinventMyself_TurnsReconversionIntoDoubleMult()
        {
            var board = new CVBoard();
            board.Place(C(Edu, Sector.Technology, 1), 0);
            board.Place(C(Exp, Sector.Sales, 1), 0);
            var r = Score(board, OfferFor(Sector.Operations), new ReinventMyself());
            Assert.AreEqual(2, r.Mult);
            Assert.AreEqual(4, r.MoneyEarned);
        }

        [Test]
        public void MadeUpReferences_ResolvesRandomnessInsideTheLog()
        {
            var lucky = ScoreEvaluator.Evaluate(OneCard(), OfferFor(Sector.Technology),
                new IScoringEffect[] { new MadeUpReferences() }, new FixedRandom(0.5));
            Assert.AreEqual(1.5, lucky.Mult);
            Assert.AreEqual(60, lucky.Points);

            var caught = ScoreEvaluator.Evaluate(OneCard(), OfferFor(Sector.Technology),
                new IScoringEffect[] { new MadeUpReferences() }, new FixedRandom(0.1));
            Assert.AreEqual(0, caught.Points);
            Assert.IsTrue(caught.Events.Any(e => e.Operation == ScoreOperation.NullifyRoll));
            Assert.AreEqual(0, (long)caught.Events.Last().Value);
        }

        [Test]
        public void RuleChangeJokers_ApplyBeforeCards_EvenIfLastInBar()
        {
            var board = new CVBoard();
            board.Place(C(Edu, Sector.Operations, 1), 2);
            var r = Score(board, OfferFor(Sector.Technology), new LinkedInPremium(), new CanvaTemplate());
            Assert.AreEqual(20, r.Chips);
            var canvaEvent = r.Events.First(e => e.SourceId == CanvaTemplate.JokerId);
            var cardEvent = r.Events.First(e => e.SourceId == ScoreEvaluator.CardSourceId);
            Assert.Less(r.Events.ToList().IndexOf(canvaEvent), r.Events.ToList().IndexOf(cardEvent));
        }

        [Test]
        public void BarOrder_MattersBetweenAdditiveAndMultiplicative()
        {
            var offer = OfferFor(Sector.Technology, 1000);
            Assert.AreEqual((1 + 4) * 3, Score(OneCard(), offer, new LinkedInPremium(), new BossCousin()).Mult);
            Assert.AreEqual(1 * 3 + 4, Score(OneCard(), offer, new BossCousin(), new LinkedInPremium()).Mult);
        }
    }
}
