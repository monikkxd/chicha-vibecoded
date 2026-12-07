using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Palatro.Game.UI
{
    /// <summary>
    /// El CV como papel de mesa (mecánica de documentos de mostrador): vive doblado en la
    /// bandeja; al arrastrarlo a la zona de lectura se despliega y deja ver los huecos; al
    /// soltarlo sobre la entrevistadora se envía. Solo es presentación: quien decide qué pasa
    /// al enviar es OfferScreen (callback <see cref="Delivered"/>).
    /// </summary>
    public sealed class CVPaper : MonoBehaviour
    {
        static readonly Color HintInk = new Color32(0xa8, 0x9c, 0xb4, 0xff);
        static readonly Color Highlight = new Color32(0xf2, 0xc1, 0x4e, 0xff);

        RectTransform readingZone, paperRoot, readingHint, tray, deliveryZone, interviewer, dragLayer;
        UnityEngine.UI.Image folded, proxy, stamp, deliveryFrame;
        CanvasGroup paperGroup, foldedGroup;
        TextMeshProUGUI offerLabel, deliveryLabel;
        Sprite foldedSprite, halfSprite;
        Vector2 foldedHome;
        bool dragging, overInterviewer, overReading;

        /// <summary>Donde OfferScreen monta las columnas y los huecos (dentro del papel abierto).</summary>
        public RectTransform Board { get; private set; }

        public bool IsOpen { get; private set; }

        /// <summary>Animando (desplegar, entregar, devolver): no se acepta nada.</summary>
        public bool Animating { get; private set; }

        /// <summary>Se puede coger el papel (hay una oferta en juego y no se está puntuando).</summary>
        public bool Interactable { get; set; }

        /// <summary>Se ha soltado el CV sobre la entrevistadora.</summary>
        public Action Delivered;
        /// <summary>Al pasar el papel por encima de ella (para que reaccione).</summary>
        public Action HoverInterviewer;
        /// <summary>Sonido de papel (doblar, desdoblar, soltar).</summary>
        public Action<float> PaperSound;

        public static CVPaper Create(RectTransform root, RectTransform readingArea, RectTransform trayArea,
                                     RectTransform interviewerRect, RectTransform dragLayer)
        {
            var paper = readingArea.gameObject.AddComponent<CVPaper>();
            paper.readingZone = readingArea;
            paper.interviewer = interviewerRect;
            paper.dragLayer = dragLayer;
            paper.foldedSprite = Art.Get("cv_folded");
            paper.halfSprite = Art.Get("cv_half");
            paper.BuildReadingZone();
            paper.BuildTray(trayArea);
            paper.BuildDeliveryZone(root);

            paper.proxy = UIFactory.Image(UIFactory.Rect("CVDragged", dragLayer), Color.white);
            paper.proxy.raycastTarget = false;
            paper.proxy.rectTransform.anchorMin = paper.proxy.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            paper.proxy.gameObject.SetActive(false);

            paper.ShowClosed(null);
            return paper;
        }

        // ------------------------------------------------------------------ montaje

        void BuildReadingZone()
        {
            readingHint = UIFactory.Rect("ReadingHint", readingZone).Stretch();
            var frame = Art.Apply(UIFactory.Image(readingHint, HintInk), "zone_dashed", UnityEngine.UI.Image.Type.Tiled);
            frame.raycastTarget = false;
            frame.fillCenter = false; // solo el marco discontinuo
            var hint = UIFactory.Text(readingHint, "Text", "Arrastra aquí tu CV para abrirlo", 32, TextAlignmentOptions.Center, HintInk);
            hint.rectTransform.Stretch(40, 0, 40, 0);

            paperRoot = UIFactory.Rect("OpenCV", readingZone).Stretch();
            Art.Apply(UIFactory.Image(paperRoot, Color.white, raycast: true), "card_paper");
            paperGroup = paperRoot.gameObject.AddComponent<CanvasGroup>();

            // Cabecera: foto, título y la oferta. Es el asa para coger el papel.
            var header = UIFactory.Rect("Header", paperRoot).Anchor(new Vector2(0, 1), Vector2.one, 12, -92, 12, 12);
            UIFactory.Image(header, new Color(0, 0, 0, 0), raycast: true);
            var handle = header.gameObject.AddComponent<PaperHandle>();
            handle.Owner = this;
            var photo = Art.Icon(header, "cv_photo", 56).rectTransform;
            photo.anchorMin = photo.anchorMax = new Vector2(0, 0.5f);
            photo.pivot = new Vector2(0, 0.5f);
            photo.anchoredPosition = new Vector2(8, 0);
            var title = UIFactory.Text(header, "Title", "Curriculum Vitae", 64, TextAlignmentOptions.Left, Palette.Ink);
            title.rectTransform.Stretch(84, 0, 600, 0);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            offerLabel = UIFactory.Text(header, "Offer", "", 32, TextAlignmentOptions.Right, new Color32(0x8a, 0x7e, 0x92, 0xff));
            offerLabel.rectTransform.Stretch(560, 0, 8, 0);
            var rule = UIFactory.Image(UIFactory.Rect("Rule", paperRoot).Anchor(new Vector2(0, 1), Vector2.one, 16, -100, 16, 96),
                new Color32(0xe4, 0xd8, 0xbf, 0xff));
            rule.raycastTarget = false;

            Board = UIFactory.Rect("Board", paperRoot).Stretch(20, 20, 20, 112);
        }

        void BuildTray(RectTransform trayArea)
        {
            tray = trayArea;
            var back = Art.Icon(tray, "tray_back", 192).rectTransform;
            back.anchorMin = back.anchorMax = back.pivot = Vector2.zero;
            back.anchoredPosition = Vector2.zero;

            folded = Art.Icon(tray, "cv_folded", 132);
            folded.raycastTarget = true;
            var frt = folded.rectTransform;
            frt.anchorMin = frt.anchorMax = frt.pivot = Vector2.zero;
            foldedHome = new Vector2(32, 56);
            frt.anchoredPosition = foldedHome;
            folded.gameObject.AddComponent<PaperHandle>().Owner = this;
            foldedGroup = folded.gameObject.AddComponent<CanvasGroup>();

            stamp = Art.Icon(folded.rectTransform, "cv_stamp_hired", 64);
            stamp.rectTransform.anchorMin = stamp.rectTransform.anchorMax = new Vector2(0.5f, 0.4f);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, -12);
            stamp.gameObject.SetActive(false);

            var front = Art.Icon(tray, "tray_front", 192).rectTransform;
            front.anchorMin = front.anchorMax = front.pivot = Vector2.zero;
            front.anchoredPosition = Vector2.zero;
            var label = UIFactory.Text(front, "Label", "CV", 24, TextAlignmentOptions.Center, new Color32(0x7a, 0x80, 0x92, 0xff));
            label.rectTransform.Stretch(0, 4, 0, 4);
        }

        void BuildDeliveryZone(RectTransform root)
        {
            deliveryZone = UIFactory.Rect("DeliveryZone", root);
            deliveryZone.SetSiblingIndex(dragLayer.GetSiblingIndex()); // debajo del papel arrastrado
            deliveryZone.anchorMin = deliveryZone.anchorMax = interviewer.anchorMin;
            deliveryZone.pivot = new Vector2(0.5f, 0);
            deliveryZone.sizeDelta = interviewer.sizeDelta + new Vector2(80, 40);
            deliveryZone.anchoredPosition = interviewer.anchoredPosition + new Vector2(0, -16);
            deliveryFrame = Art.Apply(UIFactory.Image(deliveryZone, Highlight), "zone_dashed", UnityEngine.UI.Image.Type.Tiled);
            deliveryFrame.raycastTarget = false;
            deliveryFrame.fillCenter = false;
            deliveryLabel = UIFactory.Text(deliveryZone, "Label", "Suelta para enviar", 32, TextAlignmentOptions.Bottom, Palette.Ink);
            deliveryLabel.rectTransform.Anchor(new Vector2(0, 1), Vector2.one, -60, 8, -60, -56);
            deliveryLabel.textWrappingMode = TextWrappingModes.NoWrap;
            deliveryZone.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ estado

        public void SetOffer(string text) => offerLabel.text = text;

        /// <summary>Doblado en la bandeja. <paramref name="hired"/>: null sin sello, true/false con el sello.</summary>
        public void ShowClosed(bool? hired)
        {
            IsOpen = false;
            SetVisible(paperGroup, true);
            SetVisible(foldedGroup, true);
            paperRoot.gameObject.SetActive(false);
            readingHint.gameObject.SetActive(true);
            folded.gameObject.SetActive(true);
            folded.rectTransform.anchoredPosition = foldedHome;
            stamp.gameObject.SetActive(hired.HasValue);
            if (hired.HasValue) stamp.sprite = Art.Get(hired.Value ? "cv_stamp_hired" : "cv_stamp_rejected");
        }

        /// <summary>Desplegado en la zona de lectura.</summary>
        public void ShowOpen()
        {
            IsOpen = true;
            SetVisible(paperGroup, true);
            SetVisible(foldedGroup, true);
            paperRoot.gameObject.SetActive(true);
            readingHint.gameObject.SetActive(false);
            folded.gameObject.SetActive(false);
            stamp.gameObject.SetActive(false);
        }

        static void SetVisible(CanvasGroup group, bool visible)
        {
            group.alpha = visible ? 1 : 0;
            group.blocksRaycasts = visible;
        }

        // ------------------------------------------------------------------ arrastre

        internal void OnHandleClick(PaperHandle handle)
        {
            // Un clic en el CV doblado lo abre (atajo para no tener que arrastrar).
            if (!Interactable || Animating || dragging || IsOpen || handle.gameObject != folded.gameObject) return;
            StartCoroutine(OpenFrom(ProxyPositionOf(folded.rectTransform)));
        }

        internal void OnHandleBeginDrag(PointerEventData e)
        {
            if (!Interactable || Animating) return;
            dragging = true;
            overInterviewer = overReading = false;
            if (IsOpen) PaperSound?.Invoke(1.2f);
            IsOpen = false;
            // Ocultos con transparencia y no con SetActive: el asa que se arrastra tiene que
            // seguir activa o Unity deja de mandarle OnDrag/OnEndDrag.
            SetVisible(paperGroup, false);
            SetVisible(foldedGroup, false);
            readingHint.gameObject.SetActive(true);
            deliveryZone.gameObject.SetActive(true);
            SetProxy(foldedSprite);
            proxy.gameObject.SetActive(true);
            MoveProxy(e.position);
            UpdateHover(e.position);
        }

        internal void OnHandleDrag(PointerEventData e)
        {
            if (!dragging) return;
            MoveProxy(e.position);
            UpdateHover(e.position);
        }

        internal void OnHandleEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            deliveryZone.gameObject.SetActive(false);
            var from = proxy.rectTransform.anchoredPosition;
            if (overInterviewer) StartCoroutine(Deliver(from));
            else if (overReading) StartCoroutine(OpenFrom(from));
            else StartCoroutine(BackToTray(from));
        }

        void UpdateHover(Vector2 screen)
        {
            bool onHer = RectTransformUtility.RectangleContainsScreenPoint(deliveryZone, screen, null);
            bool onDesk = !onHer && RectTransformUtility.RectangleContainsScreenPoint(readingZone, screen, null);
            if (onHer && !overInterviewer) HoverInterviewer?.Invoke();
            overInterviewer = onHer;
            overReading = onDesk;
            deliveryFrame.color = onHer ? Highlight : new Color(Highlight.r, Highlight.g, Highlight.b, 0.45f);
            deliveryLabel.gameObject.SetActive(onHer);
            // En la zona de lectura el papel se empieza a abrir, como aviso de lo que pasará al soltarlo.
            SetProxy(onDesk ? halfSprite : foldedSprite);
        }

        void SetProxy(Sprite sprite)
        {
            if (proxy.sprite == sprite) return;
            proxy.sprite = sprite;
            if (sprite != null) proxy.rectTransform.sizeDelta = sprite.rect.size * Art.Px;
        }

        void MoveProxy(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragLayer, screen, null, out var local);
            proxy.rectTransform.anchoredPosition = local;
        }

        Vector2 ProxyPositionOf(RectTransform target)
        {
            var world = target.TransformPoint(target.rect.center);
            return (Vector2)dragLayer.InverseTransformPoint(world);
        }

        // ------------------------------------------------------------------ animaciones

        static float EaseOut(float t) => 1 - (1 - t) * (1 - t);

        IEnumerator Fly(Vector2 from, Vector2 to, float duration, float endScale = 1f)
        {
            var rt = proxy.rectTransform;
            float t = 0;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOut(Mathf.Clamp01(t / duration));
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
                rt.localScale = Vector3.one * Mathf.Lerp(1f, endScale, k);
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        IEnumerator OpenFrom(Vector2 from)
        {
            Animating = true;
            proxy.gameObject.SetActive(true);
            folded.gameObject.SetActive(false);
            SetProxy(halfSprite);
            PaperSound?.Invoke(0.8f);
            yield return Fly(from, ProxyPositionOf(readingZone), 0.14f);
            proxy.gameObject.SetActive(false);
            proxy.rectTransform.localScale = Vector3.one;
            ShowOpen();
            yield return Juice.Punch(paperRoot, 0.04f, 0.16f);
            Animating = false;
        }

        IEnumerator BackToTray(Vector2 from)
        {
            Animating = true;
            SetProxy(foldedSprite);
            yield return Fly(from, ProxyPositionOf(folded.rectTransform), 0.16f);
            proxy.gameObject.SetActive(false);
            ShowClosed(null);
            PaperSound?.Invoke(1.0f);
            Animating = false;
        }

        IEnumerator Deliver(Vector2 from)
        {
            Animating = true;
            SetProxy(foldedSprite);
            PaperSound?.Invoke(1.4f);
            // Vuela a sus manos, encogiéndose como si lo cogiera.
            yield return Fly(from, ProxyPositionOf(interviewer) + new Vector2(-20, -60), 0.2f, 0.5f);
            proxy.gameObject.SetActive(false);
            proxy.rectTransform.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(0.15f);
            // Lo lee contigo: el CV se abre en la zona de lectura mientras puntúa.
            ShowOpen();
            Animating = false;
            Delivered?.Invoke();
        }

        /// <summary>Al acabar la oferta: el CV se dobla y vuelve a la bandeja con el sello.</summary>
        public IEnumerator FoldToTray(bool hired)
        {
            Animating = true;
            paperRoot.gameObject.SetActive(false);
            readingHint.gameObject.SetActive(true);
            proxy.gameObject.SetActive(true);
            SetProxy(halfSprite);
            PaperSound?.Invoke(1.1f);
            var start = ProxyPositionOf(readingZone);
            proxy.rectTransform.anchoredPosition = start;
            yield return new WaitForSecondsRealtime(0.1f);
            SetProxy(foldedSprite);
            yield return Fly(start, ProxyPositionOf(folded.rectTransform), 0.22f);
            proxy.gameObject.SetActive(false);
            ShowClosed(hired);
            yield return Juice.Punch(stamp.rectTransform, 0.4f, 0.2f);
            yield return new WaitForSecondsRealtime(0.5f);
            Animating = false;
        }
    }

    /// <summary>Asa del CV (el papel doblado o la cabecera del abierto): reenvía el arrastre a CVPaper.</summary>
    public sealed class PaperHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public CVPaper Owner;
        public void OnBeginDrag(PointerEventData e) => Owner.OnHandleBeginDrag(e);
        public void OnDrag(PointerEventData e) => Owner.OnHandleDrag(e);
        public void OnEndDrag(PointerEventData e) => Owner.OnHandleEndDrag(e);
        public void OnPointerClick(PointerEventData e) { if (!e.dragging) Owner.OnHandleClick(this); }
    }
}
