using System;
using System.Linq;
using NUnit.Framework;

namespace Palatro.Core.Tests
{
    public class ModelTests
    {
        [Test]
        public void StandardDeck_Has48SymmetricCards()
        {
            var deck = StandardDeck.Create();
            Assert.AreEqual(48, deck.Count);
            Assert.AreEqual(48, deck.Select(c => c.Name).Distinct().Count());

            foreach (var section in CVBoard.Sections)
                foreach (Sector sector in Enum.GetValues(typeof(Sector)))
                    CollectionAssert.AreEqual(new[] { 1, 2, 3, 4 },
                        deck.Where(c => c.Section == section && c.Sector == sector).Select(c => c.Level).ToArray());
        }

        [Test]
        public void StandardDeck_ChipsMatchDesignTable()
        {
            Assert.AreEqual(60, StandardDeck.Make(Section.Education, Sector.Technology, 3).BaseChips);
            Assert.AreEqual(80, StandardDeck.Make(Section.Experience, Sector.Sales, 4).BaseChips);
            Assert.AreEqual(30, StandardDeck.Make(Section.Skills, Sector.Operations, 2).BaseChips);
            Assert.AreEqual("Máster en Tecnología", StandardDeck.Make(Section.Education, Sector.Technology, 3).Name);
            Assert.AreEqual("3 años en Ventas", StandardDeck.Make(Section.Experience, Sector.Sales, 2).Name);
            Assert.AreEqual("Photoshop avanzado", StandardDeck.Make(Section.Skills, Sector.Creativity, 3).Name);
        }

        [Test]
        public void Board_PlaceReturnsReplacedCard()
        {
            var board = new CVBoard();
            var grado = StandardDeck.Make(Section.Education, Sector.Technology, 2);
            var master = StandardDeck.Make(Section.Education, Sector.Technology, 3);

            Assert.IsNull(board.Place(grado, 0));
            Assert.AreSame(grado, board.Place(master, 0));
            Assert.AreSame(master, board.Get(Section.Education, 0));
        }

        [Test]
        public void Board_CardOnlyGoesToItsOwnSection()
        {
            var board = new CVBoard();
            board.Place(StandardDeck.Make(Section.Skills, Sector.Sales, 1), 2);
            Assert.IsNotNull(board.Get(Section.Skills, 2));
            Assert.IsNull(board.Get(Section.Education, 2));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                board.Place(StandardDeck.Make(Section.Skills, Sector.Sales, 1), 3));
        }

        [Test]
        public void OfferRules_TrapModifiers()
        {
            var family = new Offer("Familia S.A.", Sector.Sales, 1, OfferModifier.WeAreAFamily);
            var seven = new Offer("Fases S.L.", Sector.Sales, 1, OfferModifier.SevenPhaseProcess);
            var proven = new Offer("Demostrable S.L.", Sector.Sales, 1, OfferModifier.ProvenExperienceRequired);

            Assert.AreEqual(0, OfferRules.Discards(family));
            Assert.IsFalse(OfferRules.CanSwapPlacedCards(family));
            Assert.AreEqual(2, OfferRules.Rolls(seven));
            Assert.IsFalse(OfferRules.CanPlace(proven, StandardDeck.Make(Section.Experience, Sector.Sales, 2)));
            Assert.IsTrue(OfferRules.CanPlace(proven, StandardDeck.Make(Section.Experience, Sector.Sales, 3)));
            Assert.IsTrue(OfferRules.CanPlace(proven, StandardDeck.Make(Section.Education, Sector.Sales, 1)));
        }
    }
}
