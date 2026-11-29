namespace Palatro.Core
{
    /// <summary>Nombres en castellano para mostrar y para los registros de puntuación.</summary>
    public static class Names
    {
        public static string Of(Section section)
        {
            switch (section)
            {
                case Section.Education: return "Formación";
                case Section.Experience: return "Experiencia";
                default: return "Habilidades";
            }
        }

        public static string Of(OfferTier tier)
        {
            switch (tier)
            {
                case OfferTier.Small: return "Empresa pocha";
                case OfferTier.Big: return "Empresa tocha";
                default: return "Jefe de la tanda";
            }
        }

        public static string Of(OfferModifier modifier)
        {
            switch (modifier)
            {
                case OfferModifier.JuniorWithTenYearsExperience: return "Buscamos junior con 10 años de experiencia";
                case OfferModifier.DegreeNotValued: return "No valoramos tanto la titulación";
                case OfferModifier.VersatileProfileWanted: return "Buscamos perfil polivalente";
                case OfferModifier.ProvenExperienceRequired: return "Imprescindible experiencia demostrable";
                case OfferModifier.ReadsBottomUp: return "El reclutador lee de abajo arriba";
                case OfferModifier.SevenPhaseProcess: return "Proceso de siete fases";
                case OfferModifier.WeAreAFamily: return "Somos una familia";
                default: return "";
            }
        }

        /// <summary>Qué hace el modificador, en una línea.</summary>
        public static string EffectOf(OfferModifier modifier)
        {
            switch (modifier)
            {
                case OfferModifier.JuniorWithTenYearsExperience: return "Las cartas de nivel 1 y 2 no dan fichas";
                case OfferModifier.DegreeNotValued: return "Formación no da fichas, pero cuenta para combos";
                case OfferModifier.VersatileProfileWanted: return "Los combos de coherencia no puntúan";
                case OfferModifier.ProvenExperienceRequired: return "Experiencia solo acepta nivel 3 o más";
                case OfferModifier.ReadsBottomUp: return "El hueco 1 vale ×0,5 y el 3 vale ×2";
                case OfferModifier.SevenPhaseProcess: return "Solo dos tiradas";
                case OfferModifier.WeAreAFamily: return "Sin descartes ni cambios de cartas colocadas";
                default: return "";
            }
        }

        public static string Of(Sector sector)
        {
            switch (sector)
            {
                case Sector.Technology: return "Tecnología";
                case Sector.Creativity: return "Creatividad";
                case Sector.Sales: return "Ventas";
                default: return "Operaciones";
            }
        }
    }
}
