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
        /// <summary>Estilo v3: 1 píxel del sprite = 4 unidades de UI (sobre 1920x1080).</summary>
        public const float PixelsPerUnit = 25f;

        /// <summary>Bordes de 9-slice en píxeles del sprite: izquierda, abajo, derecha, arriba.</summary>
        static readonly Dictionary<string, Vector4> Borders = new Dictionary<string, Vector4>
        {
            { "card_paper", new Vector4(3, 3, 3, 3) },
            { "band", new Vector4(1, 1, 1, 1) },
            { "tag", new Vector4(2, 2, 2, 2) },
            { "button", new Vector4(3, 3, 3, 3) },
            { "slot_open", new Vector4(2, 2, 2, 2) },
            { "panel_dark", new Vector4(2, 2, 2, 2) },
            { "certificate", new Vector4(3, 3, 3, 3) },
            { "postit", new Vector4(2, 2, 2, 2) },
            { "slider_track", new Vector4(2, 1, 2, 1) },
            { "desk_surface", new Vector4(0, 0, 0, 3) },
            { "zone_dashed", new Vector4(2, 2, 2, 2) },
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
