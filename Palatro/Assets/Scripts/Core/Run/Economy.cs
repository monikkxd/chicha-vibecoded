using System;
using Palatro.Core.Scoring;

namespace Palatro.Core
{
    /// <summary>Lo que se cobra al superar una oferta, desglosado para enseñarlo.</summary>
    public sealed class Payout
    {
        public int OfferReward { get; }
        public int UnusedRolls { get; }
        public int UnusedRollsReward { get; }
        public int ReconversionReward { get; }
        public int Interest { get; }
        public int Total => OfferReward + UnusedRollsReward + ReconversionReward + Interest;

        public Payout(int offerReward, int unusedRolls, int unusedRollsReward, int reconversionReward, int interest)
        {
            OfferReward = offerReward;
            UnusedRolls = unusedRolls;
            UnusedRollsReward = unusedRollsReward;
            ReconversionReward = reconversionReward;
            Interest = interest;
        }
    }

    /// <summary>El sueldo. Todos los números de la economía en un sitio.</summary>
    public static class Economy
    {
        public const int OfferReward = 4;
        public const int PerUnusedRoll = 1;
        public const int InterestStep = 5;   // 1 € por cada 5 € ahorrados
        public const int InterestCap = 5;    // máximo 5 €

        /// <summary>
        /// Decisión provisional: el documento no dice con cuánto se empieza. Con 0, la primera
        /// tienda se paga solo con lo que se gana en la oferta 1.
        /// </summary>
        public const int StartingMoney = 0;

        /// <summary>Interés del paro sobre el dinero que tenías antes de cobrar esta oferta.</summary>
        public static int InterestFor(int savedMoney) =>
            Math.Min(InterestCap, Math.Max(0, savedMoney) / InterestStep);

        /// <param name="moneyBefore">Dinero que tenía el jugador antes de cobrar.</param>
        public static Payout For(OfferRound round, int moneyBefore)
        {
            if (round.State != RoundState.Won)
                throw new InvalidOperationException("Solo se cobra una oferta superada.");

            return new Payout(
                OfferReward,
                round.UnusedRolls,
                round.UnusedRolls * PerUnusedRoll,
                round.ReconversionTriggered ? ComboValues.ReconversionMoney : 0,
                InterestFor(moneyBefore));
        }
    }
}
