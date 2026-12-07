using System.Collections.Generic;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// La entrevistadora del fondo: teclea mientras juegas, parpadea y pone caras según
    /// lo que pasa. Dos capas con el mismo lienzo: cuerpo (2 fotogramas de tecleo) y cara.
    /// Solo es decoración: no lee ni cambia el estado del juego.
    /// </summary>
    public sealed class InterviewerView : MonoBehaviour
    {
        public enum Mood { Neutral, Happy, Surprised, Bored, Angry, Talk }

        const float TypeFrameTime = 0.14f;

        /// <summary>Filas del sprite por debajo del borde de la mesa (para alinearla con la mesa del fondo).</summary>
        public const int RowsBelowDesk = 0;

        readonly Sprite[] bodyFrames = new Sprite[2];
        readonly Dictionary<Mood, Sprite> faces = new Dictionary<Mood, Sprite>();
        Sprite blinkFace;
        UnityEngine.UI.Image body, face;

        Mood mood = Mood.Neutral;
        float moodUntil, nextBlink, blinkUntil, typeTimer;
        int bodyFrame;

        /// <summary>Teclea en el portátil (si no, se queda quieta mirando).</summary>
        public bool Typing { get; set; } = true;

        /// <summary>Mueve la boca como si hablara (mientras puntúa tu CV).</summary>
        public bool Talking { get; set; }

        /// <param name="scale">Píxeles de pantalla por píxel del sprite.</param>
        public static InterviewerView Create(RectTransform parent, float scale)
        {
            var rt = UIFactory.Rect("Interviewer", parent);
            var view = rt.gameObject.AddComponent<InterviewerView>();
            view.bodyFrames[0] = Art.Get("interviewer_body_0");
            view.bodyFrames[1] = Art.Get("interviewer_body_1");
            view.faces[Mood.Neutral] = Art.Get("interviewer_face_neutral");
            view.faces[Mood.Happy] = Art.Get("interviewer_face_happy");
            view.faces[Mood.Surprised] = Art.Get("interviewer_face_surprised");
            view.faces[Mood.Bored] = Art.Get("interviewer_face_bored");
            view.faces[Mood.Angry] = Art.Get("interviewer_face_angry");
            view.faces[Mood.Talk] = Art.Get("interviewer_face_talk");
            view.blinkFace = Art.Get("interviewer_face_blink");

            if (view.bodyFrames[0] != null) rt.sizeDelta = view.bodyFrames[0].rect.size * scale;
            view.body = UIFactory.Image(rt, Color.white);
            view.body.sprite = view.bodyFrames[0];
            view.face = UIFactory.Image(UIFactory.Rect("Face", rt).Stretch(), Color.white);
            view.face.sprite = view.faces[Mood.Neutral];
            view.nextBlink = Time.unscaledTime + 2f;
            return view;
        }

        /// <summary>Cambia de cara durante unos segundos y luego vuelve a la neutral.</summary>
        public void SetMood(Mood newMood, float seconds = 1.5f)
        {
            mood = newMood;
            moodUntil = Time.unscaledTime + seconds;
            if (newMood != Mood.Neutral) StartCoroutine(Juice.Punch(transform, 0.035f, 0.22f));
        }

        void Update()
        {
            // Sin sprites cargados (p. ej. tras recargar scripts en Play) no hay nada que animar.
            if (body == null || face == null || !faces.ContainsKey(Mood.Neutral)) return;
            float now = Time.unscaledTime;

            // Tecleo: alterna las manos, con algún respiro para que no parezca un metrónomo.
            if (Typing)
            {
                typeTimer += Time.unscaledDeltaTime;
                if (typeTimer >= TypeFrameTime)
                {
                    typeTimer = 0;
                    bodyFrame = Random.value < 0.85f ? 1 - bodyFrame : bodyFrame;
                }
            }
            else bodyFrame = 0;
            body.sprite = bodyFrames[bodyFrame];

            if (mood != Mood.Neutral && now > moodUntil) mood = Mood.Neutral;

            Sprite current = faces[mood];
            if (Talking && mood == Mood.Neutral)
                current = ((int)(now * 7f) % 2 == 0) ? faces[Mood.Talk] : faces[Mood.Neutral];

            if (now > nextBlink)
            {
                blinkUntil = now + 0.12f;
                nextBlink = now + Random.Range(2f, 5f);
            }
            bool canBlink = !Talking && (mood == Mood.Neutral || mood == Mood.Bored || mood == Mood.Angry);
            if (canBlink && now < blinkUntil) current = blinkFace;

            face.sprite = current;
        }
    }
}
