namespace Palatro.Core
{
    /// <summary>Nombres en castellano para mostrar y para los registros de puntuación.</summary>
    public static class Names
    {
        public static string Of(Section section)
        {
            switch (section)
            {
                case Section.Education: return "Formación";
                case Section.Experience: return "Experiencia";
                default: return "Habilidades";
            }
        }

        public static string Of(Sector sector)
        {
            switch (sector)
            {
                case Sector.Technology: return "Tecnología";
                case Sector.Creativity: return "Creatividad";
                case Sector.Sales: return "Ventas";
                default: return "Operaciones";
            }
        }
    }
}
