using Palatro.Core;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>Colores provisionales del prototipo.</summary>
    public static class Palette
    {
        public static readonly Color Background = new Color32(0x1E, 0x2A, 0x26, 0xFF);
        public static readonly Color Panel = new Color32(0x14, 0x1C, 0x19, 0xFF);
        public static readonly Color SlotOpen = new Color32(0xE8, 0xE2, 0xD0, 0xFF);   // papel
        public static readonly Color SlotClosed = new Color32(0x3A, 0x44, 0x40, 0xFF);
        public static readonly Color SlotValid = new Color32(0x9F, 0xE0, 0x8F, 0xFF);
        public static readonly Color CardFrame = new Color32(0x10, 0x10, 0x10, 0xFF);
        public static readonly Color Selected = new Color32(0xFF, 0xD4, 0x3B, 0xFF);
        public static readonly Color Ink = new Color32(0x22, 0x22, 0x22, 0xFF);
        public static readonly Color Send = new Color32(0x2F, 0x80, 0xED, 0xFF);
        public static readonly Color Discard = new Color32(0xD9, 0x48, 0x3B, 0xFF);
        public static readonly Color Neutral = new Color32(0x55, 0x60, 0x5C, 0xFF);
        public static readonly Color Error = new Color32(0xFF, 0x8A, 0x80, 0xFF);

        public static readonly Color Money = new Color32(0xFF, 0xD4, 0x3B, 0xFF);

        public static Color For(Palatro.Core.Jokers.JokerFamily family)
        {
            switch (family)
            {
                case Palatro.Core.Jokers.JokerFamily.Chips: return new Color32(0x2C, 0x4F, 0x7C, 0xFF);
                case Palatro.Core.Jokers.JokerFamily.AdditiveMult: return new Color32(0x7C, 0x2C, 0x2C, 0xFF);
                case Palatro.Core.Jokers.JokerFamily.MultiplicativeMult: return new Color32(0x5E, 0x2C, 0x7C, 0xFF);
                default: return new Color32(0x7C, 0x55, 0x2C, 0xFF);
            }
        }

        public static string FamilyName(Palatro.Core.Jokers.JokerFamily family)
        {
            switch (family)
            {
                case Palatro.Core.Jokers.JokerFamily.Chips: return "Fichas";
                case Palatro.Core.Jokers.JokerFamily.AdditiveMult: return "Mult aditivo";
                case Palatro.Core.Jokers.JokerFamily.MultiplicativeMult: return "Mult multiplicativo";
                default: return "Cambio de regla";
            }
        }

        public static Color For(Sector sector)
        {
            switch (sector)
            {
                case Sector.Technology: return new Color32(0x5A, 0x9C, 0xF0, 0xFF);
                case Sector.Creativity: return new Color32(0xB8, 0x74, 0xE0, 0xFF);
                case Sector.Sales: return new Color32(0xF5, 0xA0, 0x48, 0xFF);
                default: return new Color32(0x5F, 0xB8, 0x6A, 0xFF);
            }
        }
    }
}
