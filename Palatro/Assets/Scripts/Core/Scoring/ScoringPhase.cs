namespace Palatro.Core.Scoring
{
    /// <summary>
    /// Fases del orden de evaluación. El paso 1 del documento (inicializar fichas = 0, mult = 1)
    /// lo hace el propio ScoringContext al crearse, así que no tiene fase.
    /// </summary>
    public enum ScoringPhase
    {
        OfferModifiers = 0,      // 2. Modificadores de la oferta y cambios de regla
        CardScored = 1,          // 3. Cada carta en orden de lectura
        SectionCombos = 2,       // 4. Combos verticales
        CrossSectionCombos = 3,  // 5. Combos horizontales (aditivos, luego multiplicativos)
        Jokers = 4,              // 6. Jokers de izquierda a derecha
        FinalMultiply = 5        // 7. fichas × mult
    }

    /// <summary>
    /// Un efecto que se engancha a una fase: jokers, modificadores de oferta y combos.
    /// En la fase CardScored, Apply se llama una vez por carta, con ctx.CurrentSlot puesto.
    /// </summary>
    public interface IScoringEffect
    {
        ScoringPhase Phase { get; }

        /// <summary>
        /// Orden dentro de la fase entre los efectos del sistema. Los jokers ignoran este
        /// valor: se disparan siempre según su posición en la barra.
        /// </summary>
        int Order { get; }

        void Apply(ScoringContext ctx);
    }
}
