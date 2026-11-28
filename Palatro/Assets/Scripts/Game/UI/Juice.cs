using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Pequeños efectos para dar vida a la UI. Son corrutinas sin lógica de juego:
    /// las lanza quien sea con StartCoroutine. Usan tiempo sin escalar.
    /// </summary>
    public static class Juice
    {
        /// <summary>Rebote de escala: crece y vuelve a 1.</summary>
        public static IEnumerator Punch(Transform target, float amount = 0.2f, float duration = 0.2f)
        {
            if (target == null) yield break;
            float t = 0;
            while (t < duration)
            {
                if (target == null) yield break;
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI);
                target.localScale = Vector3.one * (1 + amount * k);
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }

        /// <summary>Temblor de posición que se apaga.</summary>
        public static IEnumerator Shake(RectTransform target, float strength = 12f, float duration = 0.3f)
        {
            if (target == null) yield break;
            var origin = target.anchoredPosition;
            float t = 0;
            while (t < duration)
            {
                if (target == null) yield break;
                t += Time.unscaledDeltaTime;
                float fade = 1 - Mathf.Clamp01(t / duration);
                target.anchoredPosition = origin + UnityEngine.Random.insideUnitCircle * strength * fade;
                yield return null;
            }
            if (target != null) target.anchoredPosition = origin;
        }

        /// <summary>Texto que aparece sobre un punto, sube y se desvanece.</summary>
        public static IEnumerator Popup(RectTransform layer, Vector3 worldPosition, string text, Color color,
                                        float size = 40, float duration = 0.8f, float rise = 70)
        {
            var label = UIFactory.Text(layer, "Popup", text, size, TextAlignmentOptions.Center, color);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(0, 0, 0, 220);
            var rt = label.rectTransform;
            rt.sizeDelta = new Vector2(600, 80);
            rt.position = worldPosition;
            var start = rt.anchoredPosition;

            float t = 0;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                rt.anchoredPosition = start + new Vector2(0, rise * (1 - (1 - k) * (1 - k)));
                float pop = k < 0.15f ? Mathf.Lerp(0.6f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, (k - 0.15f) / 0.2f);
                rt.localScale = Vector3.one * pop;
                label.alpha = k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f;
                yield return null;
            }
            UnityEngine.Object.Destroy(label.gameObject);
        }

        /// <summary>Cambia el color de un gráfico un momento y lo devuelve.</summary>
        public static IEnumerator Flash(UnityEngine.UI.Graphic graphic, Color flash, float duration = 0.25f)
        {
            if (graphic == null) yield break;
            var original = graphic.color;
            float t = 0;
            while (t < duration)
            {
                if (graphic == null) yield break;
                t += Time.unscaledDeltaTime;
                graphic.color = Color.Lerp(flash, original, Mathf.Clamp01(t / duration));
                yield return null;
            }
            if (graphic != null) graphic.color = original;
        }
    }

    /// <summary>Recoge clics sobre un área (para acelerar la animación de puntuación).</summary>
    public sealed class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public Action OnClick;
        public void OnPointerClick(PointerEventData eventData) => OnClick?.Invoke();
    }

    /// <summary>
    /// Sonidos generados por código (no hay assets de audio todavía). Pitidos cortos que
    /// suben de tono durante la puntuación, como contador de tragaperras.
    /// </summary>
    public sealed class Sfx
    {
        public const int Chips = 0, Mult = 1, Money = 2, Total = 3, Fail = 4, Place = 5, Error = 6, Click = 7, Win = 8;

        const int Rate = 44100;
        readonly AudioSource source;
        readonly AudioClip[] clips;

        public Sfx(GameObject host)
        {
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.35f;
            clips = new[]
            {
                Tone("chips", 0.07f, t => Sine(t, 880) * Decay(t, 0.07f)),
                Tone("mult", 0.09f, t => Square(t, 330) * 0.5f * Decay(t, 0.09f)),
                Tone("money", 0.16f, t => (Sine(t, t < 0.06f ? 1320 : 1760)) * Decay(t, 0.16f)),
                Tone("total", 0.45f, t => (Sine(t, 523) + Sine(t, 659) * Step(t, 0.08f) + Sine(t, 784) * Step(t, 0.16f)) * 0.4f * Decay(t, 0.45f)),
                Tone("fail", 0.5f, t => Square(t, Mathf.Lerp(300, 90, t / 0.5f)) * 0.45f * Decay(t, 0.5f)),
                Tone("place", 0.05f, t => (Sine(t, 220) + Noise() * 0.3f) * Decay(t, 0.05f)),
                Tone("error", 0.14f, t => Square(t, 140) * 0.4f * Decay(t, 0.14f)),
                Tone("click", 0.03f, t => Sine(t, 1200) * 0.6f * Decay(t, 0.03f)),
                Tone("win", 0.7f, t => (Sine(t, 523) + Sine(t, 659) * Step(t, 0.1f) + Sine(t, 784) * Step(t, 0.2f) + Sine(t, 1046) * Step(t, 0.3f)) * 0.35f * Decay(t, 0.7f)),
            };
        }

        public void Play(int clip, float pitch = 1f)
        {
            source.pitch = pitch;
            source.PlayOneShot(clips[clip]);
        }

        static AudioClip Tone(string name, float seconds, Func<float, float> wave)
        {
            int samples = Mathf.CeilToInt(seconds * Rate);
            var data = new float[samples];
            for (int i = 0; i < samples; i++) data[i] = Mathf.Clamp(wave(i / (float)Rate), -1, 1);
            var clip = AudioClip.Create(name, samples, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sine(float t, float hz) => Mathf.Sin(2 * Mathf.PI * hz * t);
        static float Square(float t, float hz) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * hz * t));
        static float Decay(float t, float length) => Mathf.Pow(1 - Mathf.Clamp01(t / length), 2);
        static float Step(float t, float at) => t >= at ? 1 : 0;
        static float Noise() => UnityEngine.Random.Range(-1f, 1f);
    }
}
