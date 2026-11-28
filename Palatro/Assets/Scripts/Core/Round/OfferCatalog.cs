using System.Collections.Generic;

namespace Palatro.Core
{
    /// <summary>
    /// Las 8 ofertas de la tanda del MVP. Provisional: cuando existan los
    /// ScriptableObject OfferDefinition, estos datos pasarán a assets.
    /// </summary>
    public static class OfferCatalog
    {
        /// <remarks>
        /// RequiredEducationChips (para Sobrecualificado) no viene en el documento: son valores
        /// provisionales. Con 20, un Máster o un Doctorado ya sobrecualifican; con 30, solo el
        /// Doctorado; con 0 no se comprueba.
        /// </remarks>
        public static IReadOnlyList<Offer> Default { get; } = new[]
        {
            new Offer("Mercapollo", Sector.Operations, 9_000, OfferModifier.None, 20),
            new Offer("Chiringuito Digital S.L.", Sector.Creativity, 16_000),
            new Offer("Cárnicas Zeus", Sector.Sales, 28_000, OfferModifier.None, 30),
            new Offer("Sinergias Olimpo", Sector.Technology, 48_000, OfferModifier.JuniorWithTenYearsExperience),
            new Offer("NubeNegra Cloud Services", Sector.Technology, 85_000),
            new Offer("El Corte Infinito", Sector.Sales, 150_000),
            new Offer("AjoMax Logística", Sector.Operations, 260_000, OfferModifier.None, 30),
            new Offer("Tuentibank Global Partners", Sector.Creativity, 450_000, OfferModifier.ReadsBottomUp),
        };
    }
}
