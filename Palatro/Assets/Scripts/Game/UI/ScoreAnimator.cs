using System;
using System.Collections;
using System.Globalization;
using Palatro.Core.Scoring;
using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Reproduce el registro de puntuación paso a paso. No calcula nada: los números que
    /// enseña salen de ScoreEvent.ChipsAfter / MultAfter, así que la animación y el
    /// resultado no pueden contradecirse.
    /// </summary>
    public sealed class ScoreAnimator
    {
        static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        public static readonly Color ChipsColor = new Color32(0x6F, 0xB7, 0xFF, 0xFF);
        public static readonly Color MultColor = new Color32(0xFF, 0x6F, 0x6F, 0xFF);
        public static readonly Color RuleColor = new Color32(0xFF, 0xB3, 0x5C, 0xFF);

        /// <summary>Todo lo que el animador necesita de la pantalla, sin conocer su estructura.</summary>
        public sealed class Targets
        {
            public RectTransform PopupLayer;
            public RectTransform ShakeRoot;
            public TextMeshProUGUI ChipsValue, MultValue;
            public RectTransform ChipsBox, MultBox;
            public Func<ScoreEvent, RectTransform> Resolve;
            public Action<long> ShowAccumulated;
            /// <summary>Se llama al animar cada evento (para que la entrevistadora reaccione).</summary>
            public Action<ScoreEvent> OnEvent;
        }

        readonly MonoBehaviour host;
        readonly Targets targets;
        readonly Sfx sfx;
        float speed = 1;

        public bool IsPlaying { get; private set; }

        public ScoreAnimator(MonoBehaviour host, Targets targets, Sfx sfx)
        {
            this.host = host;
            this.targets = targets;
            this.sfx = sfx;
        }

        /// <summary>Acelera lo que queda de animación (clic durante la puntuación).</summary>
        public void SpeedUp() => speed = 5;

        public static string Num(double value) => value.ToString("#,0.##", Es);

        public void ShowStatic(double chips, double mult)
        {
            targets.ChipsValue.text = Num(chips);
            targets.MultValue.text = Num(mult);
        }

        public IEnumerator Play(ScoreResult result, long accumulatedBefore, long accumulatedAfter, bool clearsOffer)
        {
            IsPlaying = true;
            speed = Settings.FastScoring ? 2 : 1;
            ShowStatic(0, 1);
            targets.ShowAccumulated(accumulatedBefore);

            int step = 0;
            foreach (var e in result.Events)
            {
                if (e.Operation == ScoreOperation.Total) break;
                yield return PlayEvent(e, step++);
            }

            // Total: fichas × mult
            var total = result.Events[result.Events.Count - 1];
            var center = (targets.ChipsBox.position + targets.MultBox.position) / 2;
            if (result.Points == 0 && total.Operation == ScoreOperation.Total && HasNullify(result))
            {
                host.StartCoroutine(Juice.Popup(targets.PopupLayer, center, "0", MultColor, 64, 1f / Mathf.Min(speed, 2)));
            }
            else
            {
                sfx.Play(Sfx.Total);
                host.StartCoroutine(Juice.Popup(targets.PopupLayer, center + Vector3.down * 40, $"= {Num(result.Points)}", Color.white, 64, 1.1f, 90));
                host.StartCoroutine(Juice.Punch(targets.ChipsBox, 0.2f, 0.25f));
                host.StartCoroutine(Juice.Punch(targets.MultBox, 0.2f, 0.25f));
            }
            yield return Wait(0.6f);

            // El acumulado sube contando
            float t = 0, duration = 0.6f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime * speed;
                long shown = (long)Mathf.Lerp(accumulatedBefore, accumulatedAfter, Mathf.SmoothStep(0, 1, t / duration));
                targets.ShowAccumulated(shown);
                yield return null;
            }
            targets.ShowAccumulated(accumulatedAfter);

            if (clearsOffer)
            {
                sfx.Play(Sfx.Win);
                host.StartCoroutine(Juice.Shake(targets.ShakeRoot, 14, 0.4f));
                yield return Wait(0.5f);
            }
            yield return Wait(0.25f);
            IsPlaying = false;
        }

        IEnumerator PlayEvent(ScoreEvent e, int step)
        {
            targets.OnEvent?.Invoke(e);
            var target = targets.Resolve(e);
            // Sin objetivo (combos horizontales, Sobrecualificado): entre los dos contadores,
            // un poco más abajo en cada paso para que no se pisen.
            var where = target != null ? target.position
                : (targets.ChipsBox.position + targets.MultBox.position) / 2 + Vector3.down * (20 + 18 * (step % 3)) * targets.PopupLayer.lossyScale.y;
            string v = e.Value.ToString("0.##", Es);
            float pitch = Mathf.Min(2f, 1f + step * 0.035f);
            // Balatro acelera según avanza: cada paso un poco más rápido, con un mínimo.
            float delay = Mathf.Max(0.12f, 0.38f * Mathf.Pow(0.93f, step));

            switch (e.Operation)
            {
                case ScoreOperation.AddChips:
                    ShowStatic(e.ChipsAfter, e.MultAfter);
                    Pop(where, e.Value == 0 ? "+0" : $"+{v}", ChipsColor);
                    Bump(target, targets.ChipsBox);
                    sfx.Play(Sfx.Chips, pitch);
                    break;
                case ScoreOperation.MultiplyChips:
                    ShowStatic(e.ChipsAfter, e.MultAfter);
                    Pop(where, $"×{v} fichas", ChipsColor);
                    Bump(target, targets.ChipsBox);
                    sfx.Play(Sfx.Chips, pitch * 0.8f);
                    break;
                case ScoreOperation.AddMult:
                    ShowStatic(e.ChipsAfter, e.MultAfter);
                    Pop(where, $"+{v} mult", MultColor);
                    Bump(target, targets.MultBox);
                    sfx.Play(Sfx.Mult, pitch);
                    break;
                case ScoreOperation.MultiplyMult:
                    ShowStatic(e.ChipsAfter, e.MultAfter);
                    Pop(where, $"×{v} mult", MultColor, 52);
                    Bump(target, targets.MultBox);
                    sfx.Play(Sfx.Mult, pitch * 1.2f);
                    host.StartCoroutine(Juice.Shake(targets.ShakeRoot, 6, 0.15f));
                    delay *= 1.4f; // los multiplicativos son el momento grande: se les da tiempo
                    break;
                case ScoreOperation.AddMoney:
                    Pop(where, $"+{v} €", Palette.Money);
                    if (target != null) host.StartCoroutine(Juice.Punch(target, 0.12f, 0.2f));
                    sfx.Play(Sfx.Money);
                    break;
                case ScoreOperation.Nullified:
                    Pop(where, $"{e.Label}: anulado", new Color(0.6f, 0.6f, 0.6f));
                    sfx.Play(Sfx.Error);
                    break;
                case ScoreOperation.RuleChange:
                    Pop(where, e.Label, RuleColor, 28);
                    if (target != null) host.StartCoroutine(Juice.Punch(target, 0.08f, 0.2f));
                    delay *= 0.6f;
                    break;
                case ScoreOperation.NullifyRoll:
                    Pop(where, "¡TE HAN PILLADO!", MultColor, 60);
                    host.StartCoroutine(Juice.Shake(targets.ShakeRoot, 22, 0.5f));
                    sfx.Play(Sfx.Fail);
                    delay = 0.9f;
                    break;
            }
            yield return Wait(delay);
        }

        void Pop(Vector3 where, string text, Color color, float size = 40) =>
            host.StartCoroutine(Juice.Popup(targets.PopupLayer, where, text, color, size, 0.8f / Mathf.Min(speed, 2f)));

        void Bump(RectTransform target, RectTransform counter)
        {
            if (target != null) host.StartCoroutine(Juice.Punch(target, 0.15f, 0.18f));
            host.StartCoroutine(Juice.Punch(counter, 0.12f, 0.15f));
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime * speed;
                yield return null;
            }
        }

        static bool HasNullify(ScoreResult result)
        {
            foreach (var e in result.Events)
                if (e.Operation == ScoreOperation.NullifyRoll) return true;
            return false;
        }
    }
}
