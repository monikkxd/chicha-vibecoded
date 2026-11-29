using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Palatro.EditorTools
{
    /// <summary>
    /// Ajustes de importación para el pixel art de Assets/Resources/Art (lo genera
    /// Art/Scripts/build_art.ps1 con Aseprite): sprite, filtro Point, sin compresión,
    /// 25 píxeles por unidad (1 píxel = 4 unidades de UI) y bordes de 9-slice.
    /// </summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        const string Folder = "Assets/Resources/Art/";
        public const float PixelsPerUnit = 25f;

        /// <summary>Bordes de 9-slice en píxeles del sprite: izquierda, abajo, derecha, arriba.</summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "card_paper", new Vector4(6, 6, 6, 6) },
            { "band", new Vector4(2, 2, 2, 2) },
            { "tag", new Vector4(3, 3, 3, 3) },
            { "button", new Vector4(5, 5, 5, 5) },
            { "slot_open", new Vector4(4, 4, 4, 4) },
            { "panel_dark", new Vector4(4, 4, 4, 4) },
            { "certificate", new Vector4(6, 6, 6, 6) },
            { "postit", new Vector4(4, 4, 4, 4) },
            { "slider_track", new Vector4(3, 2, 3, 2) },
        };

        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith(Folder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            var name = Path.GetFileNameWithoutExtension(assetPath);
            importer.spriteBorder = Borders.TryGetValue(name, out var border) ? border : Vector4.zero;
        }
    }
}
