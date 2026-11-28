using Palatro.Core.Scoring;

namespace Palatro.Core.Jokers
{
    public enum JokerFamily
    {
        Chips,
        AdditiveMult,
        MultiplicativeMult,
        RuleChange
    }

    /// <summary>
    /// Base de los jokers ("certificados"). Cada uno es un IScoringEffect que declara su fase.
    /// Los de la fase Jokers se disparan en el orden de la barra; los de cambio de regla
    /// (fase OfferModifiers) se aplican antes de puntuar ninguna carta.
    /// </summary>
    public abstract class Joker : IScoringEffect
    {
        public string Id { get; }
        public virtual string Name { get; }
        public int Price { get; }
        public JokerFamily Family { get; }
        public ScoringPhase Phase { get; }
        public int Order => 0;

        /// <summary>Qué hace, en una línea. Puede cambiar con el estado (Erasmus).</summary>
        public abstract string Description { get; }

        protected Joker(string id, string name, int price, JokerFamily family, ScoringPhase phase)
        {
            Id = id;
            Name = name;
            Price = price;
            Family = family;
            Phase = phase;
        }

        public abstract void Apply(ScoringContext ctx);

        /// <summary>Si devuelve true, el joker se destruye al empezar esa oferta (antes de jugarla).</summary>
        public virtual bool DestroyedAtStartOf(Offer offer) => false;

        /// <summary>Al empezar cada oferta, con el tablero ya creado.</summary>
        public virtual void OnOfferStarted(OfferRound round) { }

        /// <summary>Al superar una oferta, antes de cobrar.</summary>
        public virtual void OnOfferCleared() { }

        public override string ToString() => Name;
    }
}
