using System;
using System.Collections.Generic;
using System.Linq;
using Palatro.Core.Scoring;

namespace Palatro.Core
{
    public enum RoundState
    {
        Playing,
        Won,
        Lost
    }

    /// <summary>
    /// Una oferta en juego: mazo, mano, tablero, tiradas y descartes. C# puro.
    /// La vista solo llama a TryPlace / TryDiscard / Send y vuelve a pintar el estado.
    /// </summary>
    public sealed class OfferRound
    {
        readonly List<Card> drawPile;
        readonly List<Card> hand = new List<Card>();
        readonly List<Card> discardPile = new List<Card>();
        readonly IReadOnlyList<IScoringEffect> jokers;
        readonly Random scoringRng;

        public Offer Offer { get; }
        public CVBoard Board { get; } = new CVBoard();
        public IReadOnlyList<Card> Hand => hand;
        public IReadOnlyList<IScoringEffect> Jokers => jokers;
        public IReadOnlyList<Card> DiscardPile => discardPile;
        public int DrawPileCount => drawPile.Count;

        /// <summary>Tirada actual, empezando en 1.</summary>
        public int Roll { get; private set; } = 1;
        public int TotalRolls { get; }
        public int DiscardsLeft { get; private set; }
        public long Accumulated { get; private set; }
        /// <summary>¿Algún envío de esta oferta activó Reconversión? Se cobra una vez por oferta.</summary>
        public bool ReconversionTriggered { get; private set; }
        public RoundState State { get; private set; } = RoundState.Playing;

        /// <summary>Resultado del último Enviar (null si aún no se ha enviado).</summary>
        public ScoreResult LastResult { get; private set; }

        /// <summary>Tiradas que sobraron al superar la oferta (cada una vale 1 €).</summary>
        public int UnusedRolls => State == RoundState.Won ? TotalRolls - Roll : 0;

        /// <param name="deck">Cartas del mazo del jugador. No se modifica la lista.</param>
        /// <param name="rng">Para barajar. Con null se roba en el orden de la lista (útil en tests).</param>
        public OfferRound(Offer offer, IEnumerable<Card> deck, Random rng, IReadOnlyList<IScoringEffect> jokers = null)
        {
            Offer = offer ?? throw new ArgumentNullException(nameof(offer));
            drawPile = deck.ToList();
            if (rng != null) Shuffle(drawPile, rng);
            this.jokers = jokers ?? Array.Empty<IScoringEffect>();
            scoringRng = rng ?? new Random(0);

            TotalRolls = OfferRules.Rolls(offer);
            DiscardsLeft = OfferRules.Discards(offer);
            RefillHand();
        }

        /// <summary>
        /// Los huecos 1, 2 y 3 se abren en las tiradas 1, 2 y 3. Los huecos extra
        /// (Fuente Arial 9) están abiertos desde el principio.
        /// </summary>
        public bool IsSlotOpen(Section section, int index)
        {
            if (index < 0 || index >= Board.SlotCount(section)) return false;
            return index >= CVBoard.DefaultSlotsPerSection || index < Roll;
        }

        /// <summary>Comprueba si se puede colocar. Devuelve null si se puede, o el motivo si no.</summary>
        public string CheckPlace(Card card, int index)
        {
            if (State != RoundState.Playing) return "La oferta ya ha terminado.";
            if (card == null || !hand.Contains(card)) return "Esa carta no está en tu mano.";
            if (!IsSlotOpen(card.Section, index)) return $"El hueco {index + 1} de {Names.Of(card.Section)} aún no está abierto.";
            if (!OfferRules.CanPlace(Offer, card)) return "Esta oferta no acepta esa carta en Experiencia (pide nivel 3 o más).";
            if (!Board.IsEmpty(card.Section, index) && !OfferRules.CanSwapPlacedCards(Offer))
                return "En esta oferta no se pueden cambiar cartas colocadas.";
            return null;
        }

        /// <summary>
        /// Coloca una carta de la mano en un hueco de su sección. Si había otra, va
        /// directa al descarte. La mano no se rellena hasta el siguiente Enviar.
        /// </summary>
        public bool TryPlace(Card card, int index, out string error)
        {
            error = CheckPlace(card, index);
            if (error != null) return false;

            hand.Remove(card);
            var replaced = Board.Place(card, index);
            if (replaced != null) discardPile.Add(replaced);
            return true;
        }

        /// <summary>
        /// Descarta cartas de la mano y roba las mismas. Gasta un descarte (3 por oferta,
        /// no por tirada) sea cual sea el número de cartas.
        /// </summary>
        public bool TryDiscard(IEnumerable<Card> cards, out string error)
        {
            var list = cards?.Distinct().ToList() ?? new List<Card>();
            error = null;
            if (State != RoundState.Playing) error = "La oferta ya ha terminado.";
            else if (list.Count == 0) error = "Selecciona alguna carta para descartar.";
            else if (DiscardsLeft <= 0) error = "No te quedan descartes en esta oferta.";
            else if (list.Any(c => !hand.Contains(c))) error = "Solo puedes descartar cartas de tu mano.";
            if (error != null) return false;

            foreach (var card in list)
            {
                hand.Remove(card);
                discardPile.Add(card);
            }
            DiscardsLeft--;
            Draw(list.Count);
            return true;
        }

        /// <summary>
        /// Puntúa el CV entero, lo suma al acumulado y pasa a la siguiente tirada
        /// (o termina la oferta, ganada o perdida). Dentro de una partida, llama a
        /// RunState.Send en vez de a este, para que se cobre y se avance de oferta.
        /// </summary>
        public ScoreResult Send()
        {
            if (State != RoundState.Playing)
                throw new InvalidOperationException("La oferta ya ha terminado.");

            var result = ScoreEvaluator.Evaluate(Board, Offer, jokers, scoringRng);
            LastResult = result;
            Accumulated += result.Points;
            ReconversionTriggered |= result.Fired(ComboIds.Reconversion);

            if (Accumulated >= Offer.MinScore)
                State = RoundState.Won;
            else if (Roll >= TotalRolls)
                State = RoundState.Lost;
            else
            {
                Roll++;
                RefillHand();
            }
            return result;
        }

        void RefillHand() => Draw(OfferRules.HandSize - hand.Count);

        void Draw(int count)
        {
            for (int i = 0; i < count && drawPile.Count > 0; i++)
            {
                hand.Add(drawPile[0]);
                drawPile.RemoveAt(0);
            }
        }

        static void Shuffle(List<Card> cards, Random rng)
        {
            for (int i = cards.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (cards[i], cards[j]) = (cards[j], cards[i]);
            }
        }
    }
}
