using System;

namespace Palatro.Core
{
    /// <summary>Parte del CV en la que entra una carta.</summary>
    public enum Section
    {
        Education = 0,   // Formación
        Experience = 1,  // Experiencia
        Skills = 2       // Habilidades e idiomas
    }

    /// <summary>El "palo" de la carta.</summary>
    public enum Sector
    {
        Technology = 0,   // Tecnología
        Creativity = 1,   // Creatividad
        Sales = 2,        // Ventas
        Operations = 3    // Operaciones
    }

    /// <summary>
    /// Una carta: sección, sector, nivel y fichas base. Inmutable.
    /// El nivel es un índice (1-4) guardado aparte de las fichas: Progresión Profesional
    /// mira niveles consecutivos por índice, nunca deduce el nivel de las fichas.
    /// </summary>
    public sealed class Card
    {
        public const int MinLevel = 1;
        public const int MaxLevel = 4;

        public string Name { get; }
        public Section Section { get; }
        public Sector Sector { get; }
        public int Level { get; }
        public int BaseChips { get; }

        public Card(string name, Section section, Sector sector, int level, int baseChips)
        {
            if (level < MinLevel || level > MaxLevel)
                throw new ArgumentOutOfRangeException(nameof(level), level, "El nivel va de 1 a 4.");
            if (baseChips < 0)
                throw new ArgumentOutOfRangeException(nameof(baseChips), baseChips, "Las fichas no pueden ser negativas.");

            Name = name ?? throw new ArgumentNullException(nameof(name));
            Section = section;
            Sector = sector;
            Level = level;
            BaseChips = baseChips;
        }

        public override string ToString() => Name;
    }
}
