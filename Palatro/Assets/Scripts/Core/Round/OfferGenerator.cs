using System;
using System.Collections.Generic;
using System.Linq;

namespace Palatro.Core
{
    /// <summary>De dónde salen las tres ofertas de cada tanda.</summary>
    public interface IOfferSource
    {
        /// <param name="previousBoss">Modificador del jefe de la tanda anterior, para no repetirlo.</param>
        IReadOnlyList<Offer> CreateAnte(int ante, Random rng, OfferModifier previousBoss);
    }

    /// <summary>
    /// Tandas sin fin: en cada una, una empresa pocha, una tocha y un jefe con oferta trampa.
    /// </summary>
    public sealed class OfferGenerator : IOfferSource
    {
        public const int OffersPerAnte = 3;

        /// <summary>Nota de la primera oferta y cuánto crece en cada oferta.</summary>
        public const double BaseScore = 9000;
        public const double Growth = 1.75;

        /// <summary>Desde esta tanda pueden salir las trampas que quitan recursos.</summary>
        public const int HardTrapsFromAnte = 3;

        static readonly OfferModifier[] EarlyTraps =
        {
            OfferModifier.JuniorWithTenYearsExperience,
            OfferModifier.DegreeNotValued,
            OfferModifier.VersatileProfileWanted,
            OfferModifier.ProvenExperienceRequired,
            OfferModifier.ReadsBottomUp,
        };

        static readonly OfferModifier[] LateTraps =
        {
            OfferModifier.SevenPhaseProcess,
            OfferModifier.WeAreAFamily,
        };

        // Arquetipos con registros mezclados: algo rural o cárnico pegado a algo corporativo.
        static readonly string[] SmallCompanies =
        {
            "Mercapollo", "Chiringuito Digital S.L.", "Cárnicas Zeus", "Bar Manolo Solutions",
            "Frutas Paqui Global", "Talleres Pepe & Partners", "Churrería Disruptiva", "Mercería Agile",
        };

        static readonly string[] BigCompanies =
        {
            "El Corte Infinito", "AjoMax Logística", "NubeNegra Cloud Services", "Embutidos Quantum",
            "Ferretería Blockchain", "Seguros Jamón & Co.", "Panificadora Big Data", "Conservas Synergy",
        };

        static readonly string[] BossCompanies =
        {
            "Sinergias Olimpo", "Tuentibank Global Partners", "Grupo Morcilla Holdings",
            "Consultora Torrezno & Asociados", "Inmobiliaria Cuñado Capital", "Fondo Buitre Ibérico",
        };

        /// <summary>Nota mínima de una oferta: 9.000 × 1,75 por cada oferta anterior, redondeada.</summary>
        public static long MinScore(int ante, OfferTier tier)
        {
            int index = (ante - 1) * OffersPerAnte + (int)tier;
            double value = BaseScore * Math.Pow(Growth, index);
            return RoundToTwoDigits(value);
        }

        /// <summary>Redondea a dos cifras significativas (15.750 → 16.000).</summary>
        public static long RoundToTwoDigits(double value)
        {
            const double cap = long.MaxValue / 4.0;
            if (value >= cap) return (long)cap;
            if (value < 100) return (long)Math.Round(value);
            double magnitude = Math.Pow(10, Math.Floor(Math.Log10(value)) - 1);
            return (long)(Math.Round(value / magnitude) * magnitude);
        }

        /// <summary>
        /// Decisión provisional: las empresas pochas y tochas de Ventas y Operaciones piden poca
        /// formación (Sobrecualificado: 20 y 30 fichas). Tecnología, Creatividad y los jefes no.
        /// </summary>
        public static int RequiredEducation(OfferTier tier, Sector sector)
        {
            bool blueCollar = sector == Sector.Sales || sector == Sector.Operations;
            if (!blueCollar) return 0;
            return tier == OfferTier.Small ? 20 : tier == OfferTier.Big ? 30 : 0;
        }

        public IReadOnlyList<Offer> CreateAnte(int ante, Random rng, OfferModifier previousBoss)
        {
            rng = rng ?? new Random(ante);
            var offers = new List<Offer>(OffersPerAnte);
            foreach (OfferTier tier in new[] { OfferTier.Small, OfferTier.Big, OfferTier.Boss })
            {
                var sector = (Sector)rng.Next(4);
                string company = Pick(tier == OfferTier.Small ? SmallCompanies : tier == OfferTier.Big ? BigCompanies : BossCompanies, rng);
                var modifier = tier == OfferTier.Boss ? PickTrap(ante, previousBoss, rng) : OfferModifier.None;
                offers.Add(new Offer(company, sector, MinScore(ante, tier), modifier,
                    RequiredEducation(tier, sector), tier, ante));
            }
            return offers;
        }

        static OfferModifier PickTrap(int ante, OfferModifier previous, Random rng)
        {
            var pool = ante >= HardTrapsFromAnte ? EarlyTraps.Concat(LateTraps) : EarlyTraps;
            var options = pool.Where(m => m != previous).ToList();
            return options[rng.Next(options.Count)];
        }

        static string Pick(string[] names, Random rng) => names[rng.Next(names.Length)];
    }

    /// <summary>Ofertas fijas, de tres en tres (tests y depuración). Al acabarse vuelve a empezar.</summary>
    public sealed class FixedOffers : IOfferSource
    {
        readonly Offer[] offers;

        public FixedOffers(params Offer[] offers)
        {
            if (offers == null || offers.Length == 0) throw new ArgumentException("Hace falta al menos una oferta.");
            this.offers = offers;
        }

        public IReadOnlyList<Offer> CreateAnte(int ante, Random rng, OfferModifier previousBoss)
        {
            var result = new List<Offer>(OfferGenerator.OffersPerAnte);
            for (int i = 0; i < OfferGenerator.OffersPerAnte; i++)
            {
                var o = offers[((ante - 1) * OfferGenerator.OffersPerAnte + i) % offers.Length];
                result.Add(new Offer(o.Company, o.RequestedSector, o.MinScore, o.Modifier,
                    o.RequiredEducationChips, (OfferTier)i, ante));
            }
            return result;
        }
    }
}
