namespace Palatro.Core.Scoring
{
    /// <summary>
    /// Paso 2: los modificadores de oferta que afectan a la puntuación. Los que solo cambian
    /// el bucle (tiradas, descartes, qué se puede colocar) están en OfferRules y no hacen nada aquí.
    /// </summary>
    public sealed class OfferModifierEffect : IScoringEffect
    {
        public const string SourceId = "offer";

        public OfferModifier Modifier { get; }
        public ScoringPhase Phase => ScoringPhase.OfferModifiers;
        public int Order => 0;

        public OfferModifierEffect(OfferModifier modifier) => Modifier = modifier;

        public void Apply(ScoringContext ctx)
        {
            switch (Modifier)
            {
                case OfferModifier.JuniorWithTenYearsExperience:
                    ctx.MinLevelForChips = 3;
                    ctx.NoteRule(SourceId, "Buscamos junior con 10 años de experiencia: nivel 1 y 2 no puntúan");
                    break;

                case OfferModifier.DegreeNotValued:
                    ctx.SectionsWithoutChips.Add(Section.Education);
                    ctx.NoteRule(SourceId, "No valoramos tanto la titulación: Formación no da fichas");
                    break;

                case OfferModifier.VersatileProfileWanted:
                    foreach (var id in ComboIds.CoherenceFamily) ctx.DisabledCombos.Add(id);
                    ctx.NoteRule(SourceId, "Buscamos perfil polivalente: los combos de coherencia no puntúan");
                    break;

                case OfferModifier.ReadsBottomUp:
                    // Se invierten los tres huecos estándar: 1 pasa a ×0,5 y 3 a ×2.
                    foreach (var section in CVBoard.Sections)
                    {
                        double first = ctx.GetSlotMultiplier(section, 0);
                        double third = ctx.GetSlotMultiplier(section, 2);
                        ctx.SetSlotMultiplier(section, 0, third, SourceId, $"Lee de abajo arriba ({Names.Of(section)} h1)");
                        ctx.SetSlotMultiplier(section, 2, first, SourceId, $"Lee de abajo arriba ({Names.Of(section)} h3)");
                    }
                    break;
            }
        }
    }
}
