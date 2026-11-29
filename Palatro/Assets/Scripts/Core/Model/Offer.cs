using System;

namespace Palatro.Core
{
    /// <summary>Modificadores de las ofertas trampa.</summary>
    public enum OfferModifier
    {
        None = 0,
        /// <summary>"Buscamos junior con 10 años de experiencia": las cartas de nivel 1 y 2 aportan 0 fichas.</summary>
        JuniorWithTenYearsExperience,
        /// <summary>"No valoramos tanto la titulación": Formación aporta 0 fichas pero cuenta para combos.</summary>
        DegreeNotValued,
        /// <summary>"Buscamos perfil polivalente": los combos de coherencia y Vocación dan 0.</summary>
        VersatileProfileWanted,
        /// <summary>"Imprescindible experiencia demostrable": Experiencia solo acepta nivel 3 o superior.</summary>
        ProvenExperienceRequired,
        /// <summary>"El reclutador lee de abajo arriba": se invierte el multiplicador de hueco.</summary>
        ReadsBottomUp,
        /// <summary>"Proceso de siete fases": una tirada menos.</summary>
        SevenPhaseProcess,
        /// <summary>"Somos una familia": cero descartes y no se cambian cartas colocadas.</summary>
        WeAreAFamily,
    }

    /// <summary>Puesto de la oferta dentro de su tanda.</summary>
    public enum OfferTier
    {
        /// <summary>La empresa "pocha": la más fácil de la tanda. Se puede saltar.</summary>
        Small = 0,
        /// <summary>La empresa "tocha". Se puede saltar.</summary>
        Big = 1,
        /// <summary>El jefe de la tanda: oferta trampa con modificador. No se puede saltar.</summary>
        Boss = 2
    }

    /// <summary>Una oferta de trabajo (la "ciega").</summary>
    public sealed class Offer
    {
        public OfferTier Tier { get; }

        /// <summary>Tanda a la que pertenece (empieza en 1).</summary>
        public int Ante { get; }

        /// <summary>Las cartas del sector pedido valen ×2 fichas.</summary>
        public const double RequestedSectorBonus = 2.0;

        public string Company { get; }
        public Sector RequestedSector { get; }
        public long MinScore { get; }
        public OfferModifier Modifier { get; }

        /// <summary>
        /// Fichas de Formación que pide la oferta, para Sobrecualificado. 0 = no lo comprueba.
        /// (El documento no lo define en la tabla de ofertas; hay que darle valor a cada una.)
        /// </summary>
        public int RequiredEducationChips { get; }

        public Offer(string company, Sector requestedSector, long minScore,
                     OfferModifier modifier = OfferModifier.None, int requiredEducationChips = 0,
                     OfferTier tier = OfferTier.Small, int ante = 1)
        {
            Company = company ?? throw new ArgumentNullException(nameof(company));
            RequestedSector = requestedSector;
            MinScore = minScore;
            Modifier = modifier;
            RequiredEducationChips = requiredEducationChips;
            Tier = tier;
            Ante = ante;
        }

        public override string ToString() => $"{Company} ({Names.Of(RequestedSector)}, {MinScore})";
    }

    /// <summary>Reglas del bucle de la oferta que no son de puntuación.</summary>
    public static class OfferRules
    {
        public const int DefaultRolls = 3;
        public const int DefaultDiscards = 3;
        public const int HandSize = 8;

        public static int Rolls(Offer offer) =>
            offer.Modifier == OfferModifier.SevenPhaseProcess ? DefaultRolls - 1 : DefaultRolls;

        public static int Discards(Offer offer) =>
            offer.Modifier == OfferModifier.WeAreAFamily ? 0 : DefaultDiscards;

        public static bool CanSwapPlacedCards(Offer offer) =>
            offer.Modifier != OfferModifier.WeAreAFamily;

        /// <summary>
        /// Si la carta puede ir en ese hueco según la oferta. No mira si el hueco está
        /// abierto ni ocupado; eso es del bucle de la oferta.
        /// </summary>
        public static bool CanPlace(Offer offer, Card card)
        {
            if (offer.Modifier == OfferModifier.ProvenExperienceRequired
                && card.Section == Section.Experience && card.Level < 3)
                return false;
            return true;
        }
    }
}
