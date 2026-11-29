using UnityEngine;

namespace Palatro.Game
{
    /// <summary>
    /// Opciones del jugador, guardadas en PlayerPrefs. Se aplican al arrancar el juego
    /// y cada vez que cambian en el menú de opciones.
    /// </summary>
    public static class Settings
    {
        const string VolumeKey = "palatro.volume";
        const string FullscreenKey = "palatro.fullscreen";
        const string FastScoringKey = "palatro.fastScoring";
        const string BestAnteKey = "palatro.bestAnte";

        /// <summary>Tanda más alta alcanzada en cualquier partida (0 = ninguna aún).</summary>
        public static int BestAnte => PlayerPrefs.GetInt(BestAnteKey, 0);

        /// <summary>Guarda la tanda si supera el récord. Devuelve true si es récord nuevo.</summary>
        public static bool RecordAnte(int ante)
        {
            if (ante <= BestAnte) return false;
            PlayerPrefs.SetInt(BestAnteKey, ante);
            PlayerPrefs.Save();
            return true;
        }

        /// <summary>Volumen general de 0 a 1.</summary>
        public static float Volume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set { PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value)); Save(); }
        }

        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); Save(); ApplyScreen(); }
        }

        /// <summary>Animación de puntuación al doble de velocidad.</summary>
        public static bool FastScoring
        {
            get => PlayerPrefs.GetInt(FastScoringKey, 0) == 1;
            set { PlayerPrefs.SetInt(FastScoringKey, value ? 1 : 0); Save(); }
        }

        static void Save()
        {
            PlayerPrefs.Save();
            Apply();
        }

        public static void Apply() => AudioListener.volume = Volume;

        /// <summary>Pantalla completa o ventana. Solo al arrancar y al cambiar la opción.</summary>
        static void ApplyScreen()
        {
#if !UNITY_EDITOR
            // En el editor no se toca la ventana del Game view.
            if (Fullscreen)
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(1600, 900, FullScreenMode.Windowed);
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyOnStartup()
        {
            Apply();
            ApplyScreen();
        }
    }
}
