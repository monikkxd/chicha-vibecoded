using System.Globalization;

namespace Palatro.Core.Scoring
{
    public enum ScoreOperation
    {
        /// <summary>Cambio de regla (multiplicador de hueco, sección anulada...). No toca fichas ni mult.</summary>
        RuleChange,
        AddChips,
        MultiplyChips,
        AddMult,
        MultiplyMult,
        /// <summary>Un combo que se cumplía pero la oferta lo anula. La animación puede tacharlo.</summary>
        Nullified,
        AddMoney,
        /// <summary>La tirada entera puntúa 0 (Referencias Inventadas).</summary>
        NullifyRoll,
        /// <summary>Último evento: fichas × mult.</summary>
        Total
    }

    /// <summary>
    /// Un paso del registro de puntuación: qué lo causó, qué hizo y cómo quedaron
    /// fichas y mult después. El ScoreAnimator anima un paso por evento.
    /// </summary>
    public sealed class ScoreEvent
    {
        public ScoringPhase Phase { get; }
        public ScoreOperation Operation { get; }

        /// <summary>Identificador estable de la causa: "card", un ComboIds.*, "offer", el id de un joker...</summary>
        public string SourceId { get; }

        /// <summary>Texto legible para el log y la animación.</summary>
        public string Label { get; }

        public double Value { get; }
        public double ChipsAfter { get; }
        public double MultAfter { get; }

        /// <summary>Hueco implicado, si lo hay (para resaltar la carta culpable).</summary>
        public SlotRef? Slot { get; }

        /// <summary>Sección implicada, si la hay (combos verticales).</summary>
        public Section? Section { get; }

        public ScoreEvent(ScoringPhase phase, ScoreOperation operation, string sourceId, string label,
                          double value, double chipsAfter, double multAfter,
                          SlotRef? slot = null, Section? section = null)
        {
            Phase = phase;
            Operation = operation;
            SourceId = sourceId;
            Label = label;
            Value = value;
            ChipsAfter = chipsAfter;
            MultAfter = multAfter;
            Slot = slot;
            Section = section ?? slot?.Section;
        }

        public override string ToString()
        {
            string v = Value.ToString("0.##", CultureInfo.InvariantCulture);
            string op;
            switch (Operation)
            {
                case ScoreOperation.AddChips: op = $"+{v} fichas"; break;
                case ScoreOperation.MultiplyChips: op = $"×{v} fichas"; break;
                case ScoreOperation.AddMult: op = $"+{v} mult"; break;
                case ScoreOperation.MultiplyMult: op = $"×{v} mult"; break;
                case ScoreOperation.AddMoney: op = $"+{v} €"; break;
                case ScoreOperation.Nullified: op = "anulado"; break;
                case ScoreOperation.NullifyRoll: op = "tirada anulada"; break;
                case ScoreOperation.Total: op = $"= {v}"; break;
                default: op = "regla"; break;
            }
            return $"[{Phase}] {Label}: {op} → {ChipsAfter.ToString("0.##", CultureInfo.InvariantCulture)} × {MultAfter.ToString("0.##", CultureInfo.InvariantCulture)}";
        }
    }
}
