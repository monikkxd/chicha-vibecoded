using System;
using System.Collections.Generic;
using System.Linq;
using Palatro.Core.Scoring;

namespace Palatro.Core.Jokers
{
    /// <summary>Los 12 jokers del MVP.</summary>
    public static class JokerCatalog
    {
        public static readonly string[] AllIds =
        {
            LinkedInPremium.JokerId, ForkliftLicense.JokerId, NativeEnglish.JokerId, BossCousin.JokerId,
            DoneEverything.JokerId, ErasmusPrague.JokerId, MinimalistCv.JokerId, CanvaTemplate.JokerId,
            FontArial9.JokerId, MadeUpReferences.JokerId, ReinventMyself.JokerId, ProactiveAndResolutive.JokerId,
        };

        /// <summary>Un joker al azar cuyo id no esté en <paramref name="excludedIds"/>, o null si no queda ninguno.</summary>
        public static Joker RandomAvailable(IEnumerable<string> excludedIds, Random rng)
        {
            rng = rng ?? new Random(0);
            var excluded = new HashSet<string>(excludedIds);
            var available = AllIds.Where(id => !excluded.Contains(id)).ToList();
            return available.Count == 0 ? null : Create(available[rng.Next(available.Count)], rng);
        }

        /// <param name="rng">Solo lo usa Fuente Arial 9, para sortear su sección.</param>
        public static Joker Create(string id, Random rng)
        {
            switch (id)
            {
                case LinkedInPremium.JokerId: return new LinkedInPremium();
                case ForkliftLicense.JokerId: return new ForkliftLicense();
                case NativeEnglish.JokerId: return new NativeEnglish();
                case BossCousin.JokerId: return new BossCousin();
                case DoneEverything.JokerId: return new DoneEverything();
                case ErasmusPrague.JokerId: return new ErasmusPrague();
                case MinimalistCv.JokerId: return new MinimalistCv();
                case CanvaTemplate.JokerId: return new CanvaTemplate();
                case FontArial9.JokerId: return new FontArial9(CVBoard.Sections[(rng ?? new Random(0)).Next(CVBoard.SectionCount)]);
                case MadeUpReferences.JokerId: return new MadeUpReferences();
                case ReinventMyself.JokerId: return new ReinventMyself();
                case ProactiveAndResolutive.JokerId: return new ProactiveAndResolutive();
                default: throw new ArgumentException($"Joker desconocido: {id}", nameof(id));
            }
        }
    }

    // ------------------------------------------------------------------ fichas planas

    public sealed class ForkliftLicense : Joker
    {
        public const string JokerId = "carne_carretillero";
        public const int Chips = 80;
        public ForkliftLicense() : base(JokerId, "Carné de carretillero", 5, JokerFamily.Chips, ScoringPhase.Jokers) { }
        public override string Description => $"+{Chips} fichas si la oferta es de Operaciones";

        public override void Apply(ScoringContext ctx)
        {
            if (ctx.Offer.RequestedSector == Sector.Operations) ctx.AddChips(Id, Name, Chips);
        }
    }

    public sealed class NativeEnglish : Joker
    {
        public const string JokerId = "ingles_nativo";
        public const int Chips = 60;
        public NativeEnglish() : base(JokerId, "Inglés nativo (B1 real)", 5, JokerFamily.Chips, ScoringPhase.Jokers) { }
        public override string Description => $"+{Chips} fichas. Se destruye al llegar a una oferta de Tecnología";
        public override void Apply(ScoringContext ctx) => ctx.AddChips(Id, Name, Chips);
        public override bool DestroyedAtStartOf(Offer offer) => offer.RequestedSector == Sector.Technology;
    }

    // ------------------------------------------------------------------ mult aditivo

    public sealed class LinkedInPremium : Joker
    {
        public const string JokerId = "linkedin_premium";
        public LinkedInPremium() : base(JokerId, "LinkedIn Premium", 5, JokerFamily.AdditiveMult, ScoringPhase.Jokers) { }
        public override string Description => "+4 mult";
        public override void Apply(ScoringContext ctx) => ctx.AddMult(Id, Name, 4);
    }

    public sealed class DoneEverything : Joker
    {
        public const string JokerId = "he_hecho_de_todo";
        public DoneEverything() : base(JokerId, "He hecho de todo", 6, JokerFamily.AdditiveMult, ScoringPhase.Jokers) { }
        public override string Description => "+2 mult por cada sector distinto en el CV";

        public override void Apply(ScoringContext ctx)
        {
            int sectors = ctx.Board.OccupiedSlots().Select(s => s.Card.Sector).Distinct().Count();
            if (sectors > 0) ctx.AddMult(Id, $"{Name} ({sectors} sectores)", 2 * sectors);
        }
    }

    public sealed class ErasmusPrague : Joker
    {
        public const string JokerId = "erasmus_praga";
        public int Bonus { get; private set; }
        public ErasmusPrague() : base(JokerId, "Erasmus en Praga", 6, JokerFamily.AdditiveMult, ScoringPhase.Jokers) { }
        public override string Description => $"+1 mult permanente por cada oferta superada (ahora +{Bonus})";

        public override void Apply(ScoringContext ctx)
        {
            if (Bonus > 0) ctx.AddMult(Id, Name, Bonus);
        }

        public override void OnOfferCleared() => Bonus++;
    }

    public sealed class ProactiveAndResolutive : Joker
    {
        public const string JokerId = "proactivo_resolutivo";
        public ProactiveAndResolutive() : base(JokerId, "Proactivo y Resolutivo", 5, JokerFamily.AdditiveMult, ScoringPhase.Jokers) { }
        public override string Description => "+3 mult por cada carta de Habilidades colocada";

        public override void Apply(ScoringContext ctx)
        {
            int skills = ctx.Board.CardsIn(Section.Skills).Count();
            if (skills > 0) ctx.AddMult(Id, $"{Name} ({skills} habilidades)", 3 * skills);
        }
    }

    // ------------------------------------------------------------------ mult multiplicativo

    public sealed class BossCousin : Joker
    {
        public const string JokerId = "primo_del_jefe";
        public const long MaxMinScore = 50_000;
        public BossCousin() : base(JokerId, "El primo del jefe", 7, JokerFamily.MultiplicativeMult, ScoringPhase.Jokers) { }
        public override string Description => "×3 mult en ofertas con nota mínima inferior a 50.000";

        public override void Apply(ScoringContext ctx)
        {
            if (ctx.Offer.MinScore < MaxMinScore) ctx.MultiplyMult(Id, Name, 3);
        }
    }

    public sealed class MinimalistCv : Joker
    {
        public const string JokerId = "cv_minimalista";
        public MinimalistCv() : base(JokerId, "CV Minimalista", 6, JokerFamily.MultiplicativeMult, ScoringPhase.Jokers) { }
        public override string Description => "×2 mult si dejas una sección entera vacía";

        public override void Apply(ScoringContext ctx)
        {
            if (CVBoard.Sections.Any(s => !ctx.Board.CardsIn(s).Any())) ctx.MultiplyMult(Id, Name, 2);
        }
    }

    public sealed class MadeUpReferences : Joker
    {
        public const string JokerId = "referencias_inventadas";
        public const double FailChance = 0.2;
        public MadeUpReferences() : base(JokerId, "Referencias Inventadas", 7, JokerFamily.MultiplicativeMult, ScoringPhase.Jokers) { }
        public override string Description => "×1,5 mult, pero un 20 % de probabilidad de anular la tirada";

        public override void Apply(ScoringContext ctx)
        {
            if (ctx.Random.NextDouble() < FailChance)
                ctx.NullifyRoll(Id, $"{Name}: te han pillado, la tirada no puntúa");
            else
                ctx.MultiplyMult(Id, Name, 1.5);
        }
    }

    // ------------------------------------------------------------------ cambio de regla

    public sealed class CanvaTemplate : Joker
    {
        public const string JokerId = "plantilla_canva";
        public CanvaTemplate() : base(JokerId, "Plantilla de Canva", 8, JokerFamily.RuleChange, ScoringPhase.OfferModifiers) { }
        public override string Description => "Las cartas del hueco 3 valen ×1 en lugar de ×0,5";

        public override void Apply(ScoringContext ctx)
        {
            foreach (var section in CVBoard.Sections)
                if (ctx.GetSlotMultiplier(section, 2) < 1.0)
                    ctx.SetSlotMultiplier(section, 2, 1.0, Id, $"{Name} ({Names.Of(section)} h3)");
        }
    }

    /// <summary>
    /// Decisión provisional: la sección del cuarto hueco se sortea al aparecer en la tienda
    /// y va en el nombre, en vez de elegirla el jugador.
    /// </summary>
    public sealed class FontArial9 : Joker
    {
        public const string JokerId = "fuente_arial_9";
        public Section Section { get; }

        public FontArial9(Section section)
            : base(JokerId, "Fuente Arial 9", 8, JokerFamily.RuleChange, ScoringPhase.OfferModifiers)
        {
            Section = section;
        }

        public override string Name => $"Fuente Arial 9 ({Names.Of(Section)})";
        public override string Description => $"Un cuarto hueco en {Names.Of(Section)}, a ×0,25";

        // El hueco extra ya trae ×0,25 por defecto; no hace falta tocar nada al puntuar.
        public override void Apply(ScoringContext ctx) { }

        public override void OnOfferStarted(OfferRound round) => round.Board.AddSlot(Section);
    }

    public sealed class ReinventMyself : Joker
    {
        public const string JokerId = "me_reinvento";
        public ReinventMyself() : base(JokerId, "Me Reinvento", 6, JokerFamily.RuleChange, ScoringPhase.OfferModifiers) { }
        public override string Description => "Reconversión da ×2 mult en lugar de penalizar";
        public override void Apply(ScoringContext ctx) => ctx.ReconversionMultiplier = 2.0;
    }
}
