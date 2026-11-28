using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Palatro.Core.Scoring
{
    /// <summary>Resultado de puntuar un CV una vez (una tirada).</summary>
    public sealed class ScoreResult
    {
        public double Chips { get; }
        public double Mult { get; }
        public long Points { get; }
        public int MoneyEarned { get; }
        public IReadOnlyList<ScoreEvent> Events { get; }

        public ScoreResult(double chips, double mult, long points, int moneyEarned, IReadOnlyList<ScoreEvent> events)
        {
            Chips = chips;
            Mult = mult;
            Points = points;
            MoneyEarned = moneyEarned;
            Events = events;
        }

        /// <summary>¿Este combo o efecto puntuó (y no fue anulado)?</summary>
        public bool Fired(string sourceId) =>
            Events.Any(e => e.SourceId == sourceId
                            && e.Operation != ScoreOperation.Nullified
                            && e.Operation != ScoreOperation.RuleChange);

        public bool WasNullified(string sourceId) =>
            Events.Any(e => e.SourceId == sourceId && e.Operation == ScoreOperation.Nullified);

        public override string ToString() => string.Join("\n", Events);
    }

    /// <summary>
    /// Puntúa un CV. C# puro y sin estado: entra un tablero, una oferta y los jokers
    /// en el orden de la barra; sale un resultado con el registro de todo lo que pasó.
    /// </summary>
    public static class ScoreEvaluator
    {
        public const string CardSourceId = "card";

        static readonly IScoringEffect[] BuiltInEffects =
        {
            new SectionCombosEffect(),
            new CrossSectionCombosEffect(),
        };

        static readonly ScoringPhase[] Phases =
            (ScoringPhase[])Enum.GetValues(typeof(ScoringPhase));

        /// <param name="jokers">Jokers en el orden de la barra, de izquierda a derecha.</param>
        /// <param name="random">Para los efectos con azar. Null = semilla fija.</param>
        public static ScoreResult Evaluate(CVBoard board, Offer offer, IReadOnlyList<IScoringEffect> jokers = null,
                                           Random random = null)
        {
            var ctx = new ScoringContext(board, offer, random);
            var systemEffects = SystemEffects(offer);
            jokers = jokers ?? Array.Empty<IScoringEffect>();

            foreach (var phase in Phases)
                RunPhase(ctx, phase, systemEffects, jokers);

            long points = ctx.RollNullified ? 0 : (long)Math.Floor(ctx.Chips * ctx.Mult + 1e-9);
            ctx.LogTotal(points);
            return new ScoreResult(ctx.Chips, ctx.Mult, points, ctx.MoneyEarned, ctx.Events.ToList());
        }

        /// <summary>
        /// Las reglas en vigor (multiplicadores de hueco, secciones anuladas...) tras aplicar
        /// la oferta y los jokers de cambio de regla, sin puntuar nada. Para que la vista
        /// muestre los multiplicadores reales sin calcularlos ella.
        /// </summary>
        public static ScoringContext PreviewRules(CVBoard board, Offer offer, IReadOnlyList<IScoringEffect> jokers = null)
        {
            var ctx = new ScoringContext(board, offer);
            RunPhase(ctx, ScoringPhase.OfferModifiers, SystemEffects(offer), jokers ?? Array.Empty<IScoringEffect>());
            return ctx;
        }

        /// <summary>Efectos del sistema (oferta + combos), ordenados de forma estable por Order.</summary>
        static List<IScoringEffect> SystemEffects(Offer offer)
        {
            var effects = new List<IScoringEffect>();
            if (offer.Modifier != OfferModifier.None)
                effects.Add(new OfferModifierEffect(offer.Modifier));
            effects.AddRange(BuiltInEffects);
            return effects.OrderBy(e => e.Order).ToList(); // OrderBy es estable
        }

        static void RunPhase(ScoringContext ctx, ScoringPhase phase,
                             List<IScoringEffect> systemEffects, IReadOnlyList<IScoringEffect> jokers)
        {
            ctx.Phase = phase;
            // Dentro de cada fase: primero el sistema, luego los jokers según la barra.
            var effects = systemEffects.Where(e => e.Phase == phase)
                .Concat(jokers.Where(j => j.Phase == phase))
                .ToList();

            if (phase == ScoringPhase.CardScored)
            {
                foreach (var slot in ctx.Board.OccupiedSlots())
                {
                    ctx.CurrentSlot = slot;
                    ScoreCard(ctx, slot);
                    foreach (var effect in effects) effect.Apply(ctx);
                }
                ctx.CurrentSlot = null;
            }
            else
            {
                foreach (var effect in effects) effect.Apply(ctx);
            }
        }

        /// <summary>Paso 3: fichas_base × mult_hueco × bonus_oferta.</summary>
        static void ScoreCard(ScoringContext ctx, SlotRef slot)
        {
            var card = slot.Card;
            bool nullified = ctx.SectionsWithoutChips.Contains(card.Section) || card.Level < ctx.MinLevelForChips;
            if (nullified)
            {
                ctx.AddChips(CardSourceId, $"{card.Name}: 0 (la oferta no la valora)", 0, slot);
                return;
            }

            double slotMult = ctx.GetSlotMultiplier(slot.Section, slot.Index);
            double offerBonus = card.Sector == ctx.Offer.RequestedSector ? Offer.RequestedSectorBonus : 1.0;
            double chips = card.BaseChips * slotMult * offerBonus;
            string label = string.Format(CultureInfo.InvariantCulture, "{0}: {1} × {2} × {3}",
                card.Name, card.BaseChips, slotMult, offerBonus);
            ctx.AddChips(CardSourceId, label, chips, slot);
        }
    }
}
