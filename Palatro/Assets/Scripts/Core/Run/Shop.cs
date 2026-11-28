using System;
using System.Collections.Generic;
using System.Linq;
using Palatro.Core.Jokers;

namespace Palatro.Core
{
    public enum ShopItemKind
    {
        /// <summary>Añade una carta concreta al mazo.</summary>
        Course,
        /// <summary>Es un joker.</summary>
        Certificate,
        /// <summary>Sube una carta del mazo un nivel (la elige el jugador).</summary>
        Master,
        /// <summary>Elimina una carta del mazo para siempre (la elige el jugador).</summary>
        Strike
    }

    public sealed class ShopItem
    {
        public ShopItemKind Kind { get; }
        public int Price { get; }
        /// <summary>La carta que añade un Curso.</summary>
        public Card Card { get; }
        /// <summary>El joker de un Certificado.</summary>
        public Joker Joker { get; }
        public bool Sold { get; internal set; }

        /// <summary>Máster y Tachar del CV necesitan que el jugador elija una carta de su mazo.</summary>
        public bool NeedsTarget => Kind == ShopItemKind.Master || Kind == ShopItemKind.Strike;

        ShopItem(ShopItemKind kind, int price, Card card = null, Joker joker = null)
        {
            Kind = kind;
            Price = price;
            Card = card;
            Joker = joker;
        }

        public static ShopItem Course(Card card) => new ShopItem(ShopItemKind.Course, Shop.CoursePrice, card: card);
        public static ShopItem Certificate(Joker joker) => new ShopItem(ShopItemKind.Certificate, joker.Price, joker: joker);
        public static ShopItem Master() => new ShopItem(ShopItemKind.Master, Shop.MasterPrice);
        public static ShopItem Strike() => new ShopItem(ShopItemKind.Strike, Shop.StrikePrice);

        public string Title
        {
            get
            {
                switch (Kind)
                {
                    case ShopItemKind.Course: return $"Curso: {Card.Name}";
                    case ShopItemKind.Certificate: return $"Certificado: {Joker.Name}";
                    case ShopItemKind.Master: return "Máster";
                    default: return "Tachar del CV";
                }
            }
        }

        public string Description
        {
            get
            {
                switch (Kind)
                {
                    case ShopItemKind.Course: return $"Añade «{Card.Name}» ({Names.Of(Card.Section)}, {Names.Of(Card.Sector)}, {Card.BaseChips} fichas) a tu mazo.";
                    case ShopItemKind.Certificate: return Joker.Description;
                    case ShopItemKind.Master: return "Sube un nivel una carta de tu mazo.";
                    default: return "Elimina una carta de tu mazo para siempre.";
                }
            }
        }
    }

    /// <summary>La tienda entre ofertas: dos artículos y reroll por 2 €.</summary>
    public sealed class Shop
    {
        public const int ItemCount = 2;
        public const int RerollCost = 2;
        public const int CoursePrice = 4;
        public const int MasterPrice = 7;
        public const int StrikePrice = 3;

        /// <summary>
        /// Decisión provisional: el mazo no baja de 9 cartas (las que caben en el CV).
        /// Deja quitar tres sectores enteros (36 cartas) para perseguir Nacido Para Esto.
        /// </summary>
        public const int MinDeckSize = 9;

        readonly RunState run;
        readonly Random rng;
        readonly List<ShopItem> items = new List<ShopItem>();

        public IReadOnlyList<ShopItem> Items => items;

        public Shop(RunState run, Random rng)
        {
            this.run = run ?? throw new ArgumentNullException(nameof(run));
            this.rng = rng ?? new Random(0);
            Restock();
        }

        public bool TryReroll(out string error)
        {
            if (!run.TrySpend(RerollCost))
            {
                error = $"El reroll cuesta {RerollCost} € y tienes {run.Money} €.";
                return false;
            }
            Restock();
            error = null;
            return true;
        }

        /// <summary>¿Se puede usar esta carta del mazo como objetivo del artículo?</summary>
        public bool IsValidTarget(ShopItem item, Card card)
        {
            if (card == null || !run.Deck.Contains(card)) return false;
            if (item.Kind == ShopItemKind.Master) return card.Level < Card.MaxLevel;
            if (item.Kind == ShopItemKind.Strike) return run.Deck.Count > MinDeckSize;
            return false;
        }

        /// <summary>Compra un artículo. Máster y Tachar necesitan <paramref name="target"/>.</summary>
        public bool TryBuy(ShopItem item, Card target, out string error)
        {
            error = Check(item, target);
            if (error != null) return false;

            run.TrySpend(item.Price);
            item.Sold = true;
            switch (item.Kind)
            {
                case ShopItemKind.Course:
                    run.Deck.Add(item.Card);
                    break;
                case ShopItemKind.Certificate:
                    run.AddJoker(item.Joker);
                    break;
                case ShopItemKind.Master:
                    run.Deck[run.Deck.IndexOf(target)] = StandardDeck.Make(target.Section, target.Sector, target.Level + 1);
                    break;
                case ShopItemKind.Strike:
                    run.Deck.Remove(target);
                    break;
            }
            return true;
        }

        public string Check(ShopItem item, Card target)
        {
            var error = CheckWithoutTarget(item);
            if (error != null) return error;
            if (item.NeedsTarget && target == null) return "Elige una carta de tu mazo.";
            if (item.NeedsTarget && !IsValidTarget(item, target))
                return item.Kind == ShopItemKind.Master ? "Esa carta ya está al nivel máximo." : "Esa carta no está en tu mazo.";
            return null;
        }

        /// <summary>Todo lo que impide comprar, salvo elegir la carta objetivo (para abrir el selector).</summary>
        public string CheckWithoutTarget(ShopItem item)
        {
            if (item == null || !items.Contains(item)) return "Ese artículo no está en la tienda.";
            if (item.Sold) return "Ya lo has comprado.";
            if (item.Price > run.Money) return $"Cuesta {item.Price} € y tienes {run.Money} €.";
            if (item.Kind == ShopItemKind.Certificate && run.Jokers.Count >= RunState.MaxJokers)
                return $"Tienes las {RunState.MaxJokers} ranuras de jokers llenas. Quita uno primero.";
            if (item.Kind == ShopItemKind.Strike && run.Deck.Count <= MinDeckSize)
                return $"Tu mazo no puede bajar de {MinDeckSize} cartas.";
            return null;
        }

        /// <summary>Sustituye los artículos (para tests y para depurar).</summary>
        public void ReplaceItems(IEnumerable<ShopItem> newItems)
        {
            items.Clear();
            items.AddRange(newItems);
        }

        void Restock()
        {
            items.Clear();
            for (int i = 0; i < ItemCount; i++) items.Add(RandomItem());
        }

        ShopItem RandomItem()
        {
            // Pesos provisionales: certificado 40 %, curso 25 %, máster 20 %, tachar 15 %.
            int roll = rng.Next(100);
            if (roll < 40)
            {
                var available = JokerCatalog.AllIds
                    .Where(id => run.Jokers.All(j => j.Id != id) && items.All(it => it.Joker?.Id != id))
                    .ToList();
                if (available.Count > 0)
                    return ShopItem.Certificate(JokerCatalog.Create(available[rng.Next(available.Count)], rng));
                roll = 40 + rng.Next(60); // no quedan jokers: otro tipo
            }
            if (roll < 65)
            {
                var section = CVBoard.Sections[rng.Next(CVBoard.SectionCount)];
                var sector = (Sector)rng.Next(4);
                return ShopItem.Course(StandardDeck.Make(section, sector, rng.Next(Card.MinLevel, Card.MaxLevel + 1)));
            }
            return roll < 85 ? ShopItem.Master() : ShopItem.Strike();
        }
    }
}
