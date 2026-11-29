using System;
using System.Collections.Generic;
using System.Linq;
using Palatro.Core.Jokers;
using Palatro.Core.Scoring;

namespace Palatro.Core
{
    public enum RunPhase
    {
        /// <summary>Pantalla de la tanda: jugar la siguiente oferta o saltarla.</summary>
        ChoosingOffer,
        /// <summary>Jugando una oferta.</summary>
        InOffer,
        /// <summary>Oferta superada y cobrada; la tienda está abierta.</summary>
        OfferCleared,
        /// <summary>Una oferta terminó por debajo de la nota. Fin de la partida.</summary>
        Defeat
    }

    public enum OfferStatus
    {
        Upcoming,
        Current,
        Cleared,
        Skipped
    }

    /// <summary>Lo que se gana al saltar una oferta: un certificado, o su precio si no cabe.</summary>
    public sealed class SkipReward
    {
        public Joker Joker { get; }
        /// <summary>True si el joker se ha equipado; false si se ha cobrado su precio por no caber.</summary>
        public bool Equipped { get; }
        public int Money { get; }

        public SkipReward(Joker joker, bool equipped, int money)
        {
            Joker = joker;
            Equipped = equipped;
            Money = money;
        }
    }

    /// <summary>
    /// Una partida sin fin: tandas de tres ofertas (pocha, tocha y jefe) en orden fijo.
    /// Antes de cada una se elige jugarla o saltarla (salvo el jefe). El mazo, el dinero
    /// y los jokers se mantienen entre ofertas. C# puro.
    /// </summary>
    public sealed class RunState
    {
        public const int MaxJokers = 5;

        /// <summary>Si al saltar ya no queda ningún joker por conseguir, se cobra esto.</summary>
        public const int SkipFallbackMoney = 5;

        readonly Random rng;
        readonly IOfferSource source;
        readonly List<Joker> jokers = new List<Joker>();
        readonly List<string> notices = new List<string>();
        readonly OfferStatus[] statuses = new OfferStatus[OfferGenerator.OffersPerAnte];
        IReadOnlyList<Offer> anteOffers;

        /// <summary>El mazo del jugador. Cada oferta se juega con una copia barajada.</summary>
        public List<Card> Deck { get; }

        /// <summary>Jokers equipados, en el orden de la barra: se disparan de izquierda a derecha.</summary>
        public IReadOnlyList<Joker> Jokers => jokers;

        /// <summary>Tanda actual, empezando en 1. No tiene fin.</summary>
        public int Ante { get; private set; }

        /// <summary>Las tres ofertas de la tanda actual: pocha, tocha y jefe.</summary>
        public IReadOnlyList<Offer> AnteOffers => anteOffers;
        public IReadOnlyList<OfferStatus> AnteStatuses => statuses;

        /// <summary>Posición de la oferta actual en la tanda (0 pocha, 1 tocha, 2 jefe).</summary>
        public int TierIndex { get; private set; }
        public OfferTier CurrentTier => (OfferTier)TierIndex;
        public Offer CurrentOffer => anteOffers[TierIndex];

        /// <summary>La última oferta jugada (sigue ahí en la tienda y tras perder). Null antes de la primera.</summary>
        public OfferRound CurrentRound { get; private set; }

        public int Money { get; private set; }
        public int OffersCleared { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.ChoosingOffer;

        /// <summary>Lo cobrado en la última oferta superada (null si aún no hay).</summary>
        public Payout LastPayout { get; private set; }

        /// <summary>La tienda, abierta solo en la fase OfferCleared.</summary>
        public Shop Shop { get; private set; }

        /// <summary>Avisos de lo que pasó al empezar la oferta actual (jokers destruidos...).</summary>
        public IReadOnlyList<string> Notices => notices;

        public bool CanSkip => Phase == RunPhase.ChoosingOffer && CurrentTier != OfferTier.Boss;

        /// <param name="rng">Para barajar, la tienda, las tandas y el azar. Con null se roba en orden (tests).</param>
        /// <param name="source">De dónde salen las ofertas. Null = tandas generadas sin fin.</param>
        /// <param name="startAnte">Tanda por la que empezar (para depurar).</param>
        public RunState(IEnumerable<Card> deck, Random rng, IOfferSource source = null,
                        int startingMoney = Economy.StartingMoney, int startAnte = 1)
        {
            if (startAnte < 1) throw new ArgumentOutOfRangeException(nameof(startAnte));
            Deck = deck.ToList();
            this.rng = rng;
            this.source = source ?? new OfferGenerator();
            Money = startingMoney;
            StartAnte(startAnte, OfferModifier.None);
        }

        /// <summary>Partida estándar: mazo de 48 cartas y tandas generadas.</summary>
        public static RunState NewStandard(Random rng, int startAnte = 1) =>
            new RunState(StandardDeck.Create(), rng, startAnte: startAnte);

        // ------------------------------------------------------------------ elegir oferta

        /// <summary>Empieza la oferta actual de la tanda.</summary>
        public void PlayCurrent()
        {
            if (Phase != RunPhase.ChoosingOffer)
                throw new InvalidOperationException("Ahora no se puede empezar una oferta.");
            StartCurrentOffer();
        }

        /// <summary>
        /// Salta la pocha o la tocha a cambio de un certificado gratis: se equipa si hay ranura;
        /// si no, se cobra su precio. Sin sueldo ni tienda de esa oferta.
        /// </summary>
        public SkipReward Skip()
        {
            if (!CanSkip) throw new InvalidOperationException("Esta oferta no se puede saltar.");

            var joker = JokerCatalog.RandomAvailable(jokers.Select(j => j.Id), rng);
            SkipReward reward;
            if (joker != null && jokers.Count < MaxJokers)
            {
                jokers.Add(joker);
                reward = new SkipReward(joker, true, 0);
            }
            else
            {
                int money = joker != null ? joker.Price : SkipFallbackMoney;
                Money += money;
                reward = new SkipReward(joker, false, money);
            }

            statuses[TierIndex] = OfferStatus.Skipped;
            Advance();
            return reward;
        }

        // ------------------------------------------------------------------ jugar

        /// <summary>Envía el CV de la oferta actual y resuelve cobro o derrota.</summary>
        public ScoreResult Send()
        {
            if (Phase != RunPhase.InOffer)
                throw new InvalidOperationException("No hay ninguna oferta en juego.");

            var result = CurrentRound.Send();
            switch (CurrentRound.State)
            {
                case RoundState.Won:
                    foreach (var joker in jokers) joker.OnOfferCleared();
                    LastPayout = Economy.For(CurrentRound, Money);
                    Money += LastPayout.Total;
                    OffersCleared++;
                    statuses[TierIndex] = OfferStatus.Cleared;
                    Phase = RunPhase.OfferCleared;
                    Shop = new Shop(this, rng);
                    break;
                case RoundState.Lost:
                    Phase = RunPhase.Defeat;
                    break;
            }
            return result;
        }

        /// <summary>Cierra la tienda y vuelve a la pantalla de la tanda (o de la siguiente).</summary>
        public void LeaveShop()
        {
            if (Phase != RunPhase.OfferCleared)
                throw new InvalidOperationException("Solo se sale de la tienda tras superar una oferta.");
            Shop = null;
            Advance();
        }

        /// <summary>Gasta dinero. Devuelve false si no llega.</summary>
        public bool TrySpend(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (amount > Money) return false;
            Money -= amount;
            return true;
        }

        // ------------------------------------------------------------------ jokers

        /// <summary>Añade un joker al final de la barra (lo usa la tienda).</summary>
        public void AddJoker(Joker joker)
        {
            if (joker == null) throw new ArgumentNullException(nameof(joker));
            if (jokers.Count >= MaxJokers) throw new InvalidOperationException("No quedan ranuras de jokers.");
            jokers.Add(joker);
        }

        /// <summary>Quita un joker de la barra, sin reembolso. Solo fuera de una oferta.</summary>
        public bool TryRemoveJoker(int index, out string error)
        {
            error = CheckBarEditable(index);
            if (error != null) return false;
            jokers.RemoveAt(index);
            return true;
        }

        /// <summary>Mueve un joker en la barra. El orden importa: se disparan de izquierda a derecha.</summary>
        public bool TryMoveJoker(int from, int to, out string error)
        {
            error = CheckBarEditable(from);
            if (error == null && (to < 0 || to >= jokers.Count)) error = "No hay ranura ahí.";
            if (error != null) return false;
            var joker = jokers[from];
            jokers.RemoveAt(from);
            jokers.Insert(to, joker);
            return true;
        }

        string CheckBarEditable(int index)
        {
            // La barra no se toca durante una oferta, para que el orden sea el mismo en todas sus tiradas.
            if (Phase != RunPhase.OfferCleared && Phase != RunPhase.ChoosingOffer)
                return "La barra de jokers solo se puede ordenar entre ofertas.";
            if (index < 0 || index >= jokers.Count) return "No hay ningún joker ahí.";
            return null;
        }

        // ------------------------------------------------------------------ interno

        /// <summary>Pasa a la siguiente oferta de la tanda o, tras el jefe, a la tanda siguiente.</summary>
        void Advance()
        {
            if (TierIndex + 1 < OfferGenerator.OffersPerAnte)
            {
                TierIndex++;
                statuses[TierIndex] = OfferStatus.Current;
            }
            else
            {
                StartAnte(Ante + 1, anteOffers[OfferGenerator.OffersPerAnte - 1].Modifier);
            }
            Phase = RunPhase.ChoosingOffer;
        }

        void StartAnte(int ante, OfferModifier previousBoss)
        {
            Ante = ante;
            anteOffers = source.CreateAnte(ante, rng, previousBoss);
            for (int i = 0; i < statuses.Length; i++) statuses[i] = OfferStatus.Upcoming;
            TierIndex = 0;
            statuses[0] = OfferStatus.Current;
            Phase = RunPhase.ChoosingOffer;
        }

        void StartCurrentOffer()
        {
            notices.Clear();
            for (int i = jokers.Count - 1; i >= 0; i--)
            {
                if (!jokers[i].DestroyedAtStartOf(CurrentOffer)) continue;
                notices.Add($"{jokers[i].Name} se ha destruido: {CurrentOffer.Company} es de {Names.Of(CurrentOffer.RequestedSector)}.");
                jokers.RemoveAt(i);
            }

            CurrentRound = new OfferRound(CurrentOffer, Deck, rng, jokers.Cast<IScoringEffect>().ToList());
            foreach (var joker in jokers) joker.OnOfferStarted(CurrentRound);
            Phase = RunPhase.InOffer;
        }
    }
}
