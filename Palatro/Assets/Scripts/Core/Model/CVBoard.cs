using System;
using System.Collections.Generic;

namespace Palatro.Core
{
    /// <summary>Un hueco ocupado del CV: sección, posición (0 = hueco 1) y carta.</summary>
    public readonly struct SlotRef
    {
        public Section Section { get; }
        public int Index { get; }
        public Card Card { get; }

        public SlotRef(Section section, int index, Card card)
        {
            Section = section;
            Index = index;
            Card = card;
        }

        public override string ToString() => $"{Names.Of(Section)} h{Index + 1}: {Card}";
    }

    /// <summary>
    /// El tablero: tres secciones con tres huecos cada una (ampliable, para Fuente Arial 9).
    /// Solo guarda qué carta hay en cada hueco; qué huecos están abiertos en cada tirada
    /// lo decide el bucle de la oferta, no el tablero.
    /// </summary>
    public sealed class CVBoard
    {
        public const int SectionCount = 3;
        public const int DefaultSlotsPerSection = 3;

        public static readonly Section[] Sections = { Section.Education, Section.Experience, Section.Skills };

        readonly List<Card>[] slots = new List<Card>[SectionCount];

        public CVBoard()
        {
            for (int i = 0; i < SectionCount; i++)
                slots[i] = new List<Card>(new Card[DefaultSlotsPerSection]);
        }

        public int SlotCount(Section section) => slots[(int)section].Count;

        public Card Get(Section section, int index) => slots[(int)section][index];

        public bool IsEmpty(Section section, int index) => Get(section, index) == null;

        /// <summary>
        /// Coloca la carta en el hueco <paramref name="index"/> de su propia sección.
        /// Devuelve la carta que había (o null), que el llamador debe mandar al descarte.
        /// </summary>
        public Card Place(Card card, int index)
        {
            if (card == null) throw new ArgumentNullException(nameof(card));
            var list = slots[(int)card.Section];
            if (index < 0 || index >= list.Count)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"{Names.Of(card.Section)} tiene {list.Count} huecos.");
            var previous = list[index];
            list[index] = card;
            return previous;
        }

        /// <summary>Vacía un hueco y devuelve la carta que había.</summary>
        public Card Remove(Section section, int index)
        {
            var list = slots[(int)section];
            var previous = list[index];
            list[index] = null;
            return previous;
        }

        /// <summary>Añade un hueco extra al final de la sección (Fuente Arial 9).</summary>
        public void AddSlot(Section section) => slots[(int)section].Add(null);

        /// <summary>Cartas colocadas en orden de lectura: Formación 1-2-3, Experiencia, Habilidades.</summary>
        public IEnumerable<SlotRef> OccupiedSlots()
        {
            foreach (var section in Sections)
            {
                var list = slots[(int)section];
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null)
                        yield return new SlotRef(section, i, list[i]);
            }
        }

        public IEnumerable<Card> CardsIn(Section section)
        {
            foreach (var card in slots[(int)section])
                if (card != null)
                    yield return card;
        }

        public CVBoard Clone()
        {
            var copy = new CVBoard();
            for (int i = 0; i < SectionCount; i++)
                copy.slots[i] = new List<Card>(slots[i]);
            return copy;
        }
    }
}
