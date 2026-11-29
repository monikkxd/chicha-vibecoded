using System.Collections.Generic;
using Palatro.Core;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Acceso a los sprites de Assets/Resources/Art (pixel art generado con Aseprite).
    /// Si falta un sprite, la UI sigue funcionando con colores planos.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string name)
        {
            if (!cache.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>("Art/" + name);
                if (sprite == null) Debug.LogWarning($"Palatro: falta el sprite Art/{name}");
                cache[name] = sprite;
            }
            return sprite;
        }

        /// <summary>Pone un sprite 9-slice (o en mosaico) en una Image.</summary>
        public static UnityEngine.UI.Image Apply(UnityEngine.UI.Image image, string name,
                                                 UnityEngine.UI.Image.Type type = UnityEngine.UI.Image.Type.Sliced)
        {
            var sprite = Get(name);
            if (sprite == null) return image;
            image.sprite = sprite;
            image.type = type;
            image.pixelsPerUnitMultiplier = 1f;
            return image;
        }

        /// <summary>Crea un icono (sin estirar, respetando proporción) dentro de un rect.</summary>
        public static UnityEngine.UI.Image Icon(RectTransform parent, string name, float size)
        {
            var rt = UIFactory.Rect("Icon " + name, parent);
            rt.sizeDelta = new Vector2(size, size);
            var image = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            image.sprite = Get(name);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        public static string SectorIcon(Sector sector)
        {
            switch (sector)
            {
                case Sector.Technology: return "sector_technology";
                case Sector.Creativity: return "sector_creativity";
                case Sector.Sales: return "sector_sales";
                default: return "sector_operations";
            }
        }

        public static string SectionIcon(Section section)
        {
            switch (section)
            {
                case Section.Education: return "section_education";
                case Section.Experience: return "section_experience";
                default: return "section_skills";
            }
        }

        public static string JokerIcon(string jokerId) => "joker_" + jokerId;
    }
}
