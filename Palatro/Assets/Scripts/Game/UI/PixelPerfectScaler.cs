using UnityEngine;
using UnityEngine.UI;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Escala el canvas para que la rejilla de 480x270 píxeles de arte llene la pantalla
    /// (con bandas solo si la pantalla no es 16:9). Todo usa la misma escala.
    /// A 1920x1080 la escala es 1 (1 píxel de arte = 4 unidades de UI = 4 píxeles de pantalla).
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class PixelPerfectScaler : MonoBehaviour
    {
        const int GridWidth = 480, GridHeight = 270;

        CanvasScaler scaler;
        int lastWidth, lastHeight;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            GetComponent<Canvas>().pixelPerfect = true;
            Apply();
        }

        void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight) Apply();
        }

        void Apply()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            // Una sola escala para todo (todos los píxeles de arte miden lo mismo) que llena
            // la pantalla en 16:9. Si se queda muy cerca de un entero, se usa el entero
            // para que cada píxel ocupe exactamente los mismos píxeles de pantalla.
            float pixel = Mathf.Min((float)lastWidth / GridWidth, (float)lastHeight / GridHeight);
            float whole = Mathf.Round(pixel);
            if (whole >= 1f && Mathf.Abs(pixel - whole) < 0.02f) pixel = whole;
            scaler.scaleFactor = pixel / Art.Px;
        }
    }
}
