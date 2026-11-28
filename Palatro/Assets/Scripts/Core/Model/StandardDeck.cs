using System.Collections.Generic;

namespace Palatro.Core
{
    /// <summary>
    /// El mazo inicial de 48 cartas: 3 secciones × 4 sectores × 4 niveles.
    /// Para equilibrar, toca solo la tabla <see cref="ChipsTable"/>.
    /// </summary>
    public static class StandardDeck
    {
        /// <summary>Fichas base por [sección, nivel-1].</summary>
        public static readonly int[,] ChipsTable =
        {
            { 20, 40, 60, 80 }, // Formación: Curso, Grado, Máster, Doctorado
            { 10, 30, 50, 80 }, // Experiencia: 1, 3, 5, 8 años
            { 20, 30, 40, 50 }, // Habilidades: básico, intermedio, avanzado, experto
        };

        static readonly string[] EducationTitles = { "Curso de", "Grado en", "Máster en", "Doctorado en" };
        static readonly string[] ExperienceYears = { "1 año", "3 años", "5 años", "8 años" };
        static readonly string[] SkillLevels = { "básico", "intermedio", "avanzado", "experto" };

        /// <summary>
        /// Habilidad que representa a cada sector. Decisión provisional: los idiomas van en
        /// Habilidades con sector Operaciones, para mantener la simetría de 48 cartas.
        /// </summary>
        public static string SkillName(Sector sector)
        {
            switch (sector)
            {
                case Sector.Technology: return "Python";
                case Sector.Creativity: return "Photoshop";
                case Sector.Sales: return "Negociación";
                default: return "Inglés";
            }
        }

        public static int ChipsFor(Section section, int level) => ChipsTable[(int)section, level - 1];

        /// <summary>Crea la carta del mazo estándar para esa combinación.</summary>
        public static Card Make(Section section, Sector sector, int level)
        {
            return new Card(NameFor(section, sector, level), section, sector, level, ChipsFor(section, level));
        }

        public static string NameFor(Section section, Sector sector, int level)
        {
            int i = level - 1;
            switch (section)
            {
                case Section.Education: return $"{EducationTitles[i]} {Names.Of(sector)}";
                case Section.Experience: return $"{ExperienceYears[i]} en {Names.Of(sector)}";
                default: return $"{SkillName(sector)} {SkillLevels[i]}";
            }
        }

        public static List<Card> Create()
        {
            var cards = new List<Card>(48);
            for (int s = 0; s < 3; s++)
                for (int sec = 0; sec < 4; sec++)
                    for (int level = Card.MinLevel; level <= Card.MaxLevel; level++)
                        cards.Add(Make((Section)s, (Sector)sec, level));
            return cards;
        }
    }
}
