using System;
using System.Collections.Generic;

namespace Palatro.Core.Scoring
{
    /// <summary>
    /// Estado de una evaluación. Los efectos solo tocan fichas y mult a través de estos
    /// métodos, y cada uno deja un ScoreEvent: así el registro cuenta siempre la verdad.
    /// </summary>
    public sealed class ScoringContext
    {
        /// <summary>Multiplicador por defecto de cada hueco: 1 → ×2, 2 → ×1, 3 → ×0,5, extra → ×0,25.</summary>
        public static readonly double[] DefaultSlotMultipliers = { 2.0, 1.0, 0.5 };
        public const double ExtraSlotMultiplier = 0.25;

        readonly List<ScoreEvent> events = new List<ScoreEvent>();
        readonly double[][] slotMultipliers = new double[CVBoard.SectionCount][];

        public CVBoard Board { get; }
        public Offer Offer { get; }
        public ScoringPhase Phase { get; internal set; }

        public double Chips { get; private set; }
        public double Mult { get; private set; } = 1.0;
        public int MoneyEarned { get; private set; }

        /// <summary>Carta que se está puntuando (solo en la fase CardScored).</summary>
        public SlotRef? CurrentSlot { get; internal set; }

        public IReadOnlyList<ScoreEvent> Events => events;

        // --- Reglas que pueden cambiar los modificadores de oferta y los jokers de cambio de regla ---

        /// <summary>Secciones cuyas cartas aportan 0 fichas (siguen contando para combos).</summary>
        public HashSet<Section> SectionsWithoutChips { get; } = new HashSet<Section>();

        /// <summary>Las cartas con nivel inferior aportan 0 fichas.</summary>
        public int MinLevelForChips { get; set; } = Card.MinLevel;

        /// <summary>Combos (ids de ComboIds) que se detectan pero no puntúan.</summary>
        public HashSet<string> DisabledCombos { get; } = new HashSet<string>();

        /// <summary>
        /// Mult multiplicativo que da Reconversión. 1 = sin bonus (regla base).
        /// El joker Me Reinvento lo pondrá a 2.
        /// </summary>
        public double ReconversionMultiplier { get; set; } = 1.0;

        /// <summary>
        /// Aleatoriedad de los efectos (Referencias Inventadas). Se resuelve dentro del
        /// evaluador, así que el registro ya cuenta lo que pasó antes de animarlo.
        /// </summary>
        public Random Random { get; }

        /// <summary>Si es true, la tirada puntúa 0 (Referencias Inventadas).</summary>
        public bool RollNullified { get; private set; }

        public ScoringContext(CVBoard board, Offer offer, Random random = null)
        {
            Board = board ?? throw new ArgumentNullException(nameof(board));
            Offer = offer ?? throw new ArgumentNullException(nameof(offer));
            Random = random ?? new Random(0);

            foreach (var section in CVBoard.Sections)
            {
                int count = board.SlotCount(section);
                var mults = new double[count];
                for (int i = 0; i < count; i++)
                    mults[i] = i < DefaultSlotMultipliers.Length ? DefaultSlotMultipliers[i] : ExtraSlotMultiplier;
                slotMultipliers[(int)section] = mults;
            }
        }

        public double GetSlotMultiplier(Section section, int index) => slotMultipliers[(int)section][index];

        public void SetSlotMultiplier(Section section, int index, double value, string sourceId, string label)
        {
            slotMultipliers[(int)section][index] = value;
            Log(ScoreOperation.RuleChange, sourceId, label, value, null, section);
        }

        /// <summary>Deja constancia de un cambio de regla que no toca números.</summary>
        public void NoteRule(string sourceId, string label) =>
            Log(ScoreOperation.RuleChange, sourceId, label, 0, null, null);

        public void AddChips(string sourceId, string label, double amount, SlotRef? slot = null)
        {
            Chips += amount;
            Log(ScoreOperation.AddChips, sourceId, label, amount, slot, null);
        }

        public void MultiplyChips(string sourceId, string label, double factor)
        {
            Chips *= factor;
            Log(ScoreOperation.MultiplyChips, sourceId, label, factor, null, null);
        }

        public void AddMult(string sourceId, string label, double amount, Section? section = null)
        {
            Mult += amount;
            Log(ScoreOperation.AddMult, sourceId, label, amount, null, section);
        }

        public void MultiplyMult(string sourceId, string label, double factor, Section? section = null)
        {
            Mult *= factor;
            Log(ScoreOperation.MultiplyMult, sourceId, label, factor, null, section);
        }

        public void AddMoney(string sourceId, string label, int amount)
        {
            MoneyEarned += amount;
            Log(ScoreOperation.AddMoney, sourceId, label, amount, null, null);
        }

        /// <summary>Un combo que se cumplía pero está anulado por la oferta.</summary>
        public void Nullify(string sourceId, string label, Section? section = null) =>
            Log(ScoreOperation.Nullified, sourceId, label, 0, null, section);

        /// <summary>Anula la puntuación de toda la tirada.</summary>
        public void NullifyRoll(string sourceId, string label)
        {
            RollNullified = true;
            Log(ScoreOperation.NullifyRoll, sourceId, label, 0, null, null);
        }

        internal void LogTotal(long points) =>
            Log(ScoreOperation.Total, "total", "Puntos", points, null, null);

        void Log(ScoreOperation op, string sourceId, string label, double value, SlotRef? slot, Section? section)
        {
            events.Add(new ScoreEvent(Phase, op, sourceId, label, value, Chips, Mult, slot ?? CurrentSlot, section));
        }
    }
}
