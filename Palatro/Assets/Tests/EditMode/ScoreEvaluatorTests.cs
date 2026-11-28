using System.Linq;
using NUnit.Framework;
using Palatro.Core.Scoring;

namespace Palatro.Core.Tests
{
    public class ScoreEvaluatorTests
    {
        const Section Edu = Section.Education;
        const Section Exp = Section.Experience;
        const Section Skl = Section.Skills;
        const Sector Tec = Sector.Technology;
        const Sector Cre = Sector.Creativity;
        const Sector Ven = Sector.Sales;
        const Sector Ops = Sector.Operations;

        static Card C(Section section, Sector sector, int level) => StandardDeck.Make(section, sector, level);

        static Offer OfferFor(Sector sector, OfferModifier modifier = OfferModifier.None, int requiredEducation = 0) =>
            new Offer("Empresa de prueba", sector, 1000, modifier, requiredEducation);

        /// <summary>Tablero a partir de (carta, hueco 0-based).</summary>
        static CVBoard Board(params (Card card, int slot)[] placements)
        {
            var board = new CVBoard();
            foreach (var (card, slot) in placements) board.Place(card, slot);
            return board;
        }

        // ---------------------------------------------------------------- básicos

        [Test]
        public void EmptyBoard_ScoresZero()
        {
            var r = ScoreEvaluator.Evaluate(new CVBoard(), OfferFor(Tec));
            Assert.AreEqual(0, r.Points);
            Assert.AreEqual(0, r.Chips);
            Assert.AreEqual(1, r.Mult);
        }

        [Test]
        public void SlotMultipliers_Are2_1_Half()
        {
            // Oferta de Creatividad: ninguna carta tiene bonus de sector.
            var board = Board(
                (C(Skl, Ops, 4), 0),   // 50 × 2   = 100
                (C(Skl, Ven, 2), 1),   // 30 × 1   = 30
                (C(Skl, Tec, 3), 2));  // 40 × 0,5 = 20
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Cre));

            Assert.AreEqual(150, r.Chips);
            Assert.IsTrue(r.Fired(ComboIds.VersatileProfile)); // 3 sectores distintos en Habilidades
            Assert.AreEqual(7, r.Mult);
            Assert.AreEqual(1050, r.Points);
        }

        [Test]
        public void RequestedSector_DoublesChips()
        {
            var r = ScoreEvaluator.Evaluate(Board((C(Edu, Tec, 1), 1)), OfferFor(Tec)); // 20 × 1 × 2
            Assert.AreEqual(40, r.Chips);
        }

        // ---------------------------------------------------------------- ejemplo del documento

        static CVBoard NubeNegraRoll1() => Board(
            (C(Edu, Tec, 3), 0),   // Máster en Tecnología
            (C(Exp, Tec, 3), 0),   // 5 años en Tecnología
            (C(Skl, Ops, 2), 0));  // Inglés intermedio (Operaciones), 30 fichas

        [Test]
        public void WorkedExample_Roll1()
        {
            var r = ScoreEvaluator.Evaluate(NubeNegraRoll1(), OfferFor(Tec));
            Assert.AreEqual(500, r.Chips);
            Assert.AreEqual(6, r.Mult);
            Assert.AreEqual(3000, r.Points);
            Assert.IsTrue(r.Fired(ComboIds.CoherentCareer));
        }

        [Test]
        public void WorkedExample_Roll2_HabilidadesHasNoCoherence()
        {
            // El documento da mult 45 y 32.400 puntos, pero en Habilidades solo hay una carta
            // de Tecnología (Python), así que ahí no hay Coherencia: (1+3+3+5) × 3 = 36.
            var board = NubeNegraRoll1();
            board.Place(C(Edu, Tec, 2), 1); // Grado en Tecnología
            board.Place(C(Exp, Tec, 2), 1); // 3 años en Tecnología
            board.Place(C(Skl, Tec, 3), 1); // Python avanzado

            var r = ScoreEvaluator.Evaluate(board, OfferFor(Tec));
            Assert.AreEqual(720, r.Chips);
            Assert.AreEqual(36, r.Mult);
            Assert.AreEqual(25920, r.Points);
            Assert.IsTrue(r.Fired(ComboIds.Vocation));
            Assert.IsFalse(r.Fired(ComboIds.BornForThis));
            Assert.AreEqual(2, r.Events.Count(e => e.SourceId == ComboIds.Coherence));
        }

        // ---------------------------------------------------------------- combos verticales

        [Test]
        public void Specialization_ReplacesCoherence()
        {
            var board = Board((C(Edu, Tec, 1), 0), (C(Edu, Tec, 2), 1), (C(Edu, Tec, 3), 2));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops));
            Assert.IsTrue(r.Fired(ComboIds.Specialization));
            Assert.IsFalse(r.Fired(ComboIds.Coherence));
            Assert.AreEqual(13, r.Mult);
            Assert.AreEqual(110, r.Chips); // 40 + 40 + 30
        }

        [Test]
        public void CareerProgression_StacksWithCoherence_AnySlotOrder()
        {
            var board = Board((C(Exp, Ven, 3), 0), (C(Exp, Tec, 1), 1), (C(Exp, Tec, 2), 2));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Cre));
            Assert.IsTrue(r.Fired(ComboIds.CareerProgression));
            Assert.IsTrue(r.Fired(ComboIds.Coherence));
            Assert.AreEqual(12, r.Mult);
        }

        [Test]
        public void CareerProgression_NeedsConsecutiveIndexes()
        {
            var board = Board((C(Exp, Tec, 1), 0), (C(Exp, Ven, 2), 1), (C(Exp, Cre, 4), 2));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops));
            Assert.IsFalse(r.Fired(ComboIds.CareerProgression));
        }

        [Test]
        public void EmptySlots_DoNotBreakCombos()
        {
            var board = Board((C(Edu, Tec, 1), 0), (C(Edu, Tec, 2), 2));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops));
            Assert.IsTrue(r.Fired(ComboIds.Coherence));
        }

        // ---------------------------------------------------------------- combos horizontales

        [Test]
        public void PerfectMonoSector_Reaches18xMultipliers()
        {
            var board = new CVBoard();
            foreach (var section in CVBoard.Sections)
                for (int i = 0; i < 3; i++)
                    board.Place(C(section, Tec, i + 1), i);

            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops));
            // (1 + 12 × 3 Especialización + 8 Progresión (niveles 1-2-3) + 5 Carrera) × 3 × 6
            Assert.AreEqual(900, r.Mult);
            Assert.IsTrue(r.Fired(ComboIds.CareerProgression));
            Assert.IsTrue(r.Fired(ComboIds.Vocation));
            Assert.IsTrue(r.Fired(ComboIds.BornForThis));
        }

        [Test]
        public void Reconversion_GivesMoneyButNoMult()
        {
            var board = Board((C(Edu, Tec, 3), 0), (C(Exp, Ven, 3), 0));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops));
            Assert.AreEqual(4, r.MoneyEarned);
            Assert.AreEqual(1, r.Mult);
            Assert.IsFalse(r.Fired(ComboIds.CoherentCareer));
        }

        [Test]
        public void Overqualified_HalvesTotalChips()
        {
            // Mercapollo pide un curso (20): el doctorado (80) pasa del doble.
            var board = Board((C(Edu, Tec, 4), 0));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops, requiredEducation: 20));
            Assert.IsTrue(r.Fired(ComboIds.Overqualified));
            Assert.AreEqual(80, r.Chips); // 160 × 0,5
        }

        [Test]
        public void Overqualified_NotTriggeredAtExactlyDouble()
        {
            var board = Board((C(Edu, Tec, 2), 0)); // grado, 40 = 2 × 20
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops, requiredEducation: 20));
            Assert.IsFalse(r.Fired(ComboIds.Overqualified));
        }

        // ---------------------------------------------------------------- ofertas trampa

        [Test]
        public void Junior_LowLevelsGiveNoChips_ButStillCountForCombos()
        {
            var board = Board((C(Edu, Tec, 1), 0), (C(Exp, Tec, 1), 0), (C(Edu, Tec, 3), 1));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Tec, OfferModifier.JuniorWithTenYearsExperience));
            Assert.AreEqual(120, r.Chips);         // solo el máster: 60 × 1 × 2
            Assert.AreEqual(9, r.Mult);            // 1 + 3 (Coherencia) + 5 (Carrera Coherente)
            Assert.AreEqual(1080, r.Points);
        }

        [Test]
        public void DegreeNotValued_EducationGivesNoChips_ButCountsForCombos()
        {
            var board = Board((C(Edu, Tec, 3), 0), (C(Exp, Tec, 3), 0));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops, OfferModifier.DegreeNotValued));
            Assert.AreEqual(100, r.Chips);
            Assert.AreEqual(6, r.Mult);
        }

        [Test]
        public void ReadsBottomUp_InvertsSlotMultipliers()
        {
            var board = Board((C(Edu, Tec, 1), 0), (C(Edu, Ven, 2), 1), (C(Edu, Cre, 3), 2));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops, OfferModifier.ReadsBottomUp));
            Assert.AreEqual(10 + 40 + 120, r.Chips);
        }

        [Test]
        public void VersatileProfileWanted_NullifiesCoherenceCombos()
        {
            var board = Board((C(Edu, Tec, 3), 0), (C(Edu, Tec, 2), 1), (C(Exp, Tec, 3), 0));
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Ops, OfferModifier.VersatileProfileWanted));
            Assert.AreEqual(1, r.Mult);
            Assert.IsTrue(r.WasNullified(ComboIds.Coherence));
            Assert.IsTrue(r.WasNullified(ComboIds.CoherentCareer));
            Assert.AreEqual(260, r.Points);
        }

        // ---------------------------------------------------------------- jokers y registro

        sealed class AddMultJoker : IScoringEffect
        {
            public ScoringPhase Phase => ScoringPhase.Jokers;
            public int Order => 0;
            public void Apply(ScoringContext ctx) => ctx.AddMult("test_add", "+4 mult", 4);
        }

        sealed class TimesMultJoker : IScoringEffect
        {
            public ScoringPhase Phase => ScoringPhase.Jokers;
            public int Order => 99; // los jokers ignoran Order: manda la barra
            public void Apply(ScoringContext ctx) => ctx.MultiplyMult("test_times", "×2 mult", 2);
        }

        [Test]
        public void Jokers_FireLeftToRight_AndOrderMatters()
        {
            var board = Board((C(Edu, Ops, 1), 0)); // 20 × 2 = 40 fichas, sin combos
            var offer = OfferFor(Tec);

            var addThenTimes = ScoreEvaluator.Evaluate(board, offer, new IScoringEffect[] { new AddMultJoker(), new TimesMultJoker() });
            var timesThenAdd = ScoreEvaluator.Evaluate(board, offer, new IScoringEffect[] { new TimesMultJoker(), new AddMultJoker() });

            Assert.AreEqual(10, addThenTimes.Mult); // (1 + 4) × 2
            Assert.AreEqual(6, timesThenAdd.Mult);  // 1 × 2 + 4
            Assert.AreEqual(400, addThenTimes.Points);
            Assert.AreEqual(240, timesThenAdd.Points);
        }

        [Test]
        public void EventLog_TellsTheTruth()
        {
            var board = NubeNegraRoll1();
            var r = ScoreEvaluator.Evaluate(board, OfferFor(Tec));

            var cardEvents = r.Events.Where(e => e.SourceId == ScoreEvaluator.CardSourceId).ToList();
            Assert.AreEqual(3, cardEvents.Count);
            Assert.AreEqual(new[] { Edu, Exp, Skl }, cardEvents.Select(e => e.Slot.Value.Section).ToArray());

            var last = r.Events.Last();
            Assert.AreEqual(ScoreOperation.Total, last.Operation);
            Assert.AreEqual(r.Points, (long)last.Value);
            Assert.AreEqual(r.Chips, last.ChipsAfter);
            Assert.AreEqual(r.Mult, last.MultAfter);

            // Los eventos van en orden de fase.
            var phases = r.Events.Select(e => (int)e.Phase).ToList();
            CollectionAssert.IsOrdered(phases);
        }

        [Test]
        public void Evaluate_DoesNotModifyBoard()
        {
            var board = NubeNegraRoll1();
            var before = board.OccupiedSlots().Select(s => s.Card).ToList();
            ScoreEvaluator.Evaluate(board, OfferFor(Tec, OfferModifier.ReadsBottomUp));
            CollectionAssert.AreEqual(before, board.OccupiedSlots().Select(s => s.Card).ToList());
        }
    }
}
