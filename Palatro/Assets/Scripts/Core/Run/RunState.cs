using System;
using System.Collections.Generic;
using System.Linq;
using Palatro.Core.Jokers;
using Palatro.Core.Scoring;

namespace Palatro.Core
{
    public enum RunPhase
    {
        /// <summary>Jugando una oferta.</summary>
        InOffer,
        /// <summary>Oferta superada y cobrada; la tienda está abierta hasta pasar a la siguiente.</summary>
        OfferCleared,
        /// <summary>Superada la última oferta.</summary>
        Victory,
        /// <summary>Una oferta terminó por debajo de la nota. Fin de la partida.</summary>
        Defeat
    }

    /// <summary>
    /// Una partida: la tanda de ofertas, el mazo del jugador (persiste entre ofertas),
    /// el dinero, los jokers y la tienda. C# puro.
    /// </summary>
    public sealed class RunState
    {
        public const int MaxJokers = 5;

        readonly Random rng;
        readonly List<Joker> jokers = new List<Joker>();
        readonly List<string> notices = new List<string>();

        public IReadOnlyList<Offer> Offers { get; }

        /// <summary>El mazo del jugador. Cada oferta se juega con una copia barajada.</summary>
        public List<Card> Deck { get; }

        /// <summary>Jokers equipados, en el orden de la barra: se disparan de izquierda a derecha.</summary>
        public IReadOnlyList<Joker> Jokers => jokers;

        public int OfferIndex { get; private set; }
        public Offer CurrentOffer => Offers[OfferIndex];
        public OfferRound CurrentRound { get; private set; }
        public int Money { get; private set; }
        public RunPhase Phase { get; private set; } = RunPhase.InOffer;

        /// <summary>Lo cobrado en la última oferta superada (null si aún no hay).</summary>
        public Payout LastPayout { get; private set; }

        /// <summary>La tienda, abierta solo en la fase OfferCleared.</summary>
        public Shop Shop { get; private set; }

        /// <summary>Avisos de lo que pasó al empezar la oferta actual (jokers destruidos...).</summary>
        public IReadOnlyList<string> Notices => notices;

        public bool IsLastOffer => OfferIndex == Offers.Count - 1;

        /// <param name="rng">Para barajar, la tienda y el azar de los jokers. Con null se roba en orden (tests).</param>
        /// <param name="startIndex">Oferta por la que empezar (para depurar).</param>
        public RunState(IReadOnlyList<Offer> offers, IEnumerable<Card> deck, Random rng,
                        int startingMoney = Economy.StartingMoney, int startIndex = 0)
        {
            if (offers == null || offers.Count == 0) throw new ArgumentException("Hace falta al menos una oferta.", nameof(offers));
            if (startIndex < 0 || startIndex >= offers.Count) throw new ArgumentOutOfRangeException(nameof(startIndex));

            Offers = offers;
            Deck = deck.ToList();
            this.rng = rng;
            Money = startingMoney;
            OfferIndex = startIndex;
            StartCurrentOffer();
        }

        /// <summary>Partida estándar del MVP: 48 cartas y las 8 ofertas.</summary>
        public static RunState NewStandard(Random rng, int startIndex = 0) =>
            new RunState(OfferCatalog.Default, StandardDeck.Create(), rng, startIndex: startIndex);

        /// <summary>Envía el CV de la oferta actual y resuelve cobro, victoria o derrota.</summary>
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
                    if (IsLastOffer)
                        Phase = RunPhase.Victory;
                    else
                    {
                        Phase = RunPhase.OfferCleared;
                        Shop = new Shop(this, rng);
                    }
                    break;
                case RoundState.Lost:
                    Phase = RunPhase.Defeat;
                    break;
            }
            return result;
        }

        /// <summary>Cierra la tienda y pasa a la siguiente oferta.</summary>
        public void NextOffer()
        {
            if (Phase != RunPhase.OfferCleared)
                throw new InvalidOperationException("Solo se avanza tras superar una oferta.");
            Shop = null;
            OfferIndex++;
            StartCurrentOffer();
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
            // Decisión provisional: la barra solo se toca en la tienda, para que el orden
            // con el que se juega una oferta sea el mismo en todas sus tiradas.
            if (Phase != RunPhase.OfferCleared) return "La barra de jokers solo se puede ordenar en la tienda.";
            if (index < 0 || index >= jokers.Count) return "No hay ningún joker ahí.";
            return null;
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
