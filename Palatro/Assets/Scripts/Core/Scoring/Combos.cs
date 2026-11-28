using System.Collections.Generic;
using System.Linq;

namespace Palatro.Core.Scoring
{
    /// <summary>Ids estables de los combos (SourceId de sus ScoreEvent).</summary>
    public static class ComboIds
    {
        // Verticales
        public const string Coherence = "coherencia";
        public const string Specialization = "especializacion";
        public const string CareerProgression = "progresion_profesional";
        public const string VersatileProfile = "perfil_polivalente";

        // Horizontales
        public const string CoherentCareer = "carrera_coherente";
        public const string Reconversion = "reconversion";
        public const string Vocation = "vocacion";
        public const string BornForThis = "nacido_para_esto";
        public const string Overqualified = "sobrecualificado";

        /// <summary>Los que anula "Buscamos perfil polivalente".</summary>
        public static readonly string[] CoherenceFamily =
        {
            Coherence, Specialization, CoherentCareer, Vocation, BornForThis
        };
    }

    /// <summary>Valores de los combos, para equilibrar en un solo sitio.</summary>
    public static class ComboValues
    {
        public const double Coherence = 3;
        public const double Specialization = 12;
        public const double CareerProgression = 8;
        public const double VersatileProfile = 6;
        public const double CoherentCareer = 5;
        public const double Vocation = 3;
        public const double BornForThis = 6;
        public const int ReconversionMoney = 4;
        public const double OverqualifiedChipsFactor = 0.5;
    }

    /// <summary>
    /// Paso 4: combos verticales, sección por sección en orden de lectura.
    /// </summary>
    public sealed class SectionCombosEffect : IScoringEffect
    {
        public ScoringPhase Phase => ScoringPhase.SectionCombos;
        public int Order => 0;

        public void Apply(ScoringContext ctx)
        {
            foreach (var section in CVBoard.Sections)
            {
                var cards = ctx.Board.CardsIn(section).ToList();
                if (cards.Count == 0) continue;
                string sectionName = Names.Of(section);

                // Coherencia y Especialización no se acumulan: con 3 del mismo sector solo cuenta la segunda.
                int maxSameSector = cards.GroupBy(c => c.Sector).Max(g => g.Count());
                if (maxSameSector >= 3)
                    Fire(ctx, ComboIds.Specialization, $"Especialización ({sectionName})", ComboValues.Specialization, section);
                else if (maxSameSector == 2)
                    Fire(ctx, ComboIds.Coherence, $"Coherencia ({sectionName})", ComboValues.Coherence, section);

                // Decisión: los niveles consecutivos cuentan en cualquier orden de huecos.
                if (section == Section.Experience && HasConsecutiveLevels(cards, 3))
                    Fire(ctx, ComboIds.CareerProgression, "Progresión Profesional", ComboValues.CareerProgression, section);

                if (section == Section.Skills && cards.Select(c => c.Sector).Distinct().Count() >= 3)
                    Fire(ctx, ComboIds.VersatileProfile, "Perfil Polivalente", ComboValues.VersatileProfile, section);
            }
        }

        static void Fire(ScoringContext ctx, string id, string label, double value, Section section)
        {
            if (ctx.DisabledCombos.Contains(id)) ctx.Nullify(id, label, section);
            else ctx.AddMult(id, label, value, section);
        }

        /// <summary>¿Hay <paramref name="run"/> niveles distintos consecutivos por índice?</summary>
        public static bool HasConsecutiveLevels(IEnumerable<Card> cards, int run)
        {
            var levels = new HashSet<int>(cards.Select(c => c.Level));
            foreach (int start in levels)
            {
                int length = 1;
                while (levels.Contains(start + length)) length++;
                if (length >= run) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Paso 5: combos horizontales. Primero los aditivos, luego los multiplicativos,
    /// y al final Sobrecualificado, que actúa sobre las fichas.
    /// </summary>
    public sealed class CrossSectionCombosEffect : IScoringEffect
    {
        public ScoringPhase Phase => ScoringPhase.CrossSectionCombos;
        public int Order => 0;

        public void Apply(ScoringContext ctx)
        {
            var board = ctx.Board;
            var edu1 = board.Get(Section.Education, 0);
            var exp1 = board.Get(Section.Experience, 0);
            var skl1 = board.Get(Section.Skills, 0);

            // --- Aditivos ---
            bool reconversion = false;
            if (edu1 != null && exp1 != null)
            {
                if (edu1.Sector == exp1.Sector)
                {
                    Fire(ctx, ComboIds.CoherentCareer, "Carrera Coherente", false, ComboValues.CoherentCareer);
                }
                else
                {
                    reconversion = true;
                    ctx.AddMoney(ComboIds.Reconversion, "Reconversión", ComboValues.ReconversionMoney);
                }
            }

            // --- Multiplicativos ---
            if (reconversion && ctx.ReconversionMultiplier != 1.0)
                ctx.MultiplyMult(ComboIds.Reconversion, "Reconversión", ctx.ReconversionMultiplier);

            if (SectorInAllSections(board))
                Fire(ctx, ComboIds.Vocation, "Vocación", true, ComboValues.Vocation);

            if (edu1 != null && exp1 != null && skl1 != null
                && edu1.Sector == exp1.Sector && exp1.Sector == skl1.Sector)
                Fire(ctx, ComboIds.BornForThis, "Nacido Para Esto", true, ComboValues.BornForThis);

            // --- Penalización sobre fichas ---
            // Decisión: se compara la carta de Formación con más fichas base (la "más titulada")
            // contra el doble de lo que pide la oferta. 0 en la oferta = no se comprueba.
            int required = ctx.Offer.RequiredEducationChips;
            if (required > 0)
            {
                int top = board.CardsIn(Section.Education).Select(c => c.BaseChips).DefaultIfEmpty(0).Max();
                if (top > 2 * required)
                    ctx.MultiplyChips(ComboIds.Overqualified, "Sobrecualificado", ComboValues.OverqualifiedChipsFactor);
            }
        }

        static void Fire(ScoringContext ctx, string id, string label, bool multiplicative, double value)
        {
            if (ctx.DisabledCombos.Contains(id)) ctx.Nullify(id, label);
            else if (multiplicative) ctx.MultiplyMult(id, label, value);
            else ctx.AddMult(id, label, value);
        }

        static bool SectorInAllSections(CVBoard board)
        {
            var common = new HashSet<Sector>(board.CardsIn(Section.Education).Select(c => c.Sector));
            common.IntersectWith(board.CardsIn(Section.Experience).Select(c => c.Sector));
            common.IntersectWith(board.CardsIn(Section.Skills).Select(c => c.Sector));
            return common.Count > 0;
        }
    }
}
