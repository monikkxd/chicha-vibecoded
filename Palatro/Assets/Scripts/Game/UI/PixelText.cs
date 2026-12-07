using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Pone la fuente pixel (Pixel Operator, CC0, en SDF para que no pierda píxeles al escalar)
    /// y la deja en tres tamaños fijos: pequeño, normal y título. Quita el auto-ajuste de
    /// tamaño: si no cabe, baja al siguiente tamaño fijo.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public sealed class PixelText : MonoBehaviour
    {
        // Tamaños en unidades de UI (la fuente está diseñada a 16 px): ×1,5, ×2 y ×4.
        const float Small = 24f, Body = 32f, Title = 64f;

        static TMP_FontAsset regular, bold;

        TextMeshProUGUI text;

        static void Load()
        {
            if (regular != null) return;
            regular = Resources.Load<TMP_FontAsset>("Fonts/PixelOperator");
            bold = Resources.Load<TMP_FontAsset>("Fonts/PixelOperator-Bold");
            // <b> usa la versión Bold de la fuente en vez de la negrita falsa de TMP.
            if (regular != null && bold != null) regular.fontWeightTable[7].regularTypeface = bold;
        }

        void Awake()
        {
            Load();
            text = GetComponent<TextMeshProUGUI>();
            if (regular != null) text.font = regular;
            text.textPreprocessor = SizeSnapper.Instance;
        }

        /// <summary>En Start, cuando ya se han configurado tamaño, estilo y auto-ajuste.</summary>
        System.Collections.IEnumerator Start()
        {
            Snap(false);
            yield return null; // el layout ya ha dado tamaño a la caja
            Snap(true);
        }

        bool autoSize;
        float wanted;

        void Snap(bool fit)
        {
            if (regular == null) return;
            if (!fit)
            {
                autoSize = text.enableAutoSizing;
                wanted = autoSize ? text.fontSizeMax : text.fontSize;
                text.enableAutoSizing = false;
            }
            text.characterSpacing = 0;
            text.wordSpacing = 0;

            Apply(wanted < 24f ? Small : wanted < 44f ? Body : Title);

            // Lo que antes se encogía solo: baja de tamaño de la rejilla hasta que quepa sin partir palabras.
            if (fit && autoSize)
            {
                if (text.fontSize > Body && !Fits()) Apply(Body);
                if (text.fontSize > Small && !Fits()) Apply(Small);
                if (!Fits()) text.fontStyle &= ~FontStyles.Bold; // la negrita ocupa más ancho
            }
            text.ForceMeshUpdate();
        }

        void Apply(float size)
        {
            text.font = regular;
            text.fontSize = size;
        }

        /// <summary>Cabe en su rect: ninguna palabra más ancha que la caja y el alto no se sale.</summary>
        bool Fits()
        {
            var rect = text.rectTransform.rect;
            if (rect.width <= 0 || rect.height <= 0) return true;
            float width = rect.width - text.margin.x - text.margin.z;
            string plain = System.Text.RegularExpressions.Regex.Replace(text.text ?? "", "<[^>]*>", " ");
            foreach (var word in plain.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries))
                if (text.GetPreferredValues(word).x > width) return false;
            return text.GetPreferredValues(text.text, width, 0).y <= rect.height - text.margin.y - text.margin.w;
        }

        /// <summary>
        /// Tamaño para un &lt;size=N&gt; dentro del texto. Solo hay dos: el normal del bloque y el
        /// doble (títulos y cifras grandes).
        /// </summary>
        public static string SnapInline(float size) => size >= 40f ? "200%" : "100%";

        /// <summary>Reescribe las etiquetas &lt;size=N&gt; y &lt;size=N%&gt; a esos dos tamaños.</summary>
        sealed class SizeSnapper : ITextPreprocessor
        {
            public static readonly SizeSnapper Instance = new SizeSnapper();

            static readonly System.Text.RegularExpressions.Regex SizeTag =
                new System.Text.RegularExpressions.Regex(@"<size=(\d+(?:\.\d+)?)(%?)>");

            public string PreprocessText(string source)
            {
                if (string.IsNullOrEmpty(source) || source.IndexOf("<size=", System.StringComparison.Ordinal) < 0) return source;
                return SizeTag.Replace(source, m =>
                {
                    float value = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                    if (m.Groups[2].Value == "%")
                        return value >= 150f ? "<size=200%>" : "<size=100%>";
                    return $"<size={SnapInline(value)}>";
                });
            }
        }
    }
}
