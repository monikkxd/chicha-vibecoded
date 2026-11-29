using Palatro.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Una carta fea: marco, color de sector y textos. Solo informa a OfferScreen;
    /// no decide nada. Las de la mano se arrastran y se seleccionan con clic.
    /// </summary>
    public sealed class CardView : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        const float HoverScale = 1.06f;
        public Card Card { get; private set; }
        public bool InHand { get; private set; }

        /// <summary>Cuánto sube una carta marcada para descartar.</summary>
        const float SelectedLift = 18f;

        OfferScreen screen;
        RectTransform body;
        UnityEngine.UI.Image paper;
        CanvasGroup group;
        bool dragging;

        /// <summary>
        /// Ficha de papel con chincheta, franja y sello del color del sector, icono de la
        /// sección y etiqueta de fichas. En el tablero se usa una versión apaisada.
        /// </summary>
        public static CardView Create(RectTransform parent, Card card, OfferScreen screen, bool inHand)
        {
            var rt = UIFactory.Rect("Card " + card.Name, parent);
            var view = rt.gameObject.AddComponent<CardView>();
            view.Card = card;
            view.InHand = inHand;
            view.screen = screen;
            view.group = rt.gameObject.AddComponent<CanvasGroup>();
            UIFactory.Image(rt, new Color(0, 0, 0, 0), raycast: true); // zona de clic, invisible

            view.body = UIFactory.Rect("Body", rt).Stretch();
            view.paper = Art.Apply(UIFactory.Image(view.body, Color.white), "card_paper");
            var sectorColor = Palette.For(card.Sector);

            if (!inHand)
            {
                // Apaisada para el tablero: franja vertical con el sello, nombre y fichas.
                var band = UIFactory.Rect("Band", view.body).Anchor(Vector2.zero, new Vector2(0, 1), 8, 10, -64, 8);
                Art.Apply(UIFactory.Image(band, sectorColor), "band");
                Art.Icon(band, Art.SectorIcon(card.Sector), 48);

                var line = UIFactory.Text(view.body, "Name",
                    $"{card.Name}\n<size=70%><color=#5a5560>{Names.Of(card.Sector)} · Nv {card.Level}</color></size>",
                    22, TextAlignmentOptions.Left, Palette.Ink);
                line.rectTransform.Stretch(74, 8, 100, 8);
                line.fontStyle = FontStyles.Bold;
                AutoSize(line, 13, 22);

                var tag = UIFactory.Rect("ChipsTag", view.body).Anchor(new Vector2(1, 0.5f), new Vector2(1, 0.5f), -92, -24, 14, -24);
                Art.Apply(UIFactory.Image(tag, sectorColor), "tag");
                var value = UIFactory.Text(tag, "Chips", card.BaseChips.ToString(), 28, TextAlignmentOptions.Center, Color.white);
                value.rectTransform.Stretch(2, 4, 2, 2);
                Outline(value);
                return view;
            }

            // Chincheta clavada arriba
            var pin = Art.Icon(view.body, "pin", 32).rectTransform;
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 1);
            pin.anchoredPosition = new Vector2(0, -6);

            // Franja del sector con sello e icono de la sección
            var handBand = UIFactory.Rect("Band", view.body).Anchor(new Vector2(0, 1), new Vector2(1, 1), 8, -84, 12, 20);
            Art.Apply(UIFactory.Image(handBand, sectorColor), "band");
            var stamp = Art.Icon(handBand, Art.SectorIcon(card.Sector), 56).rectTransform;
            stamp.anchorMin = stamp.anchorMax = new Vector2(0, 0.5f);
            stamp.anchoredPosition = new Vector2(34, 0);
            var sectionIcon = Art.Icon(handBand, Art.SectionIcon(card.Section), 40).rectTransform;
            sectionIcon.anchorMin = sectionIcon.anchorMax = new Vector2(1, 0.5f);
            sectionIcon.anchoredPosition = new Vector2(-26, 0);

            var name = UIFactory.Text(view.body, "Name", card.Name, 24, TextAlignmentOptions.Top, Palette.Ink);
            name.rectTransform.Stretch(12, 96, 16, 94);
            name.fontStyle = FontStyles.Bold;
            AutoSize(name, 15, 24);

            var info = UIFactory.Text(view.body, "Info", $"{Names.Of(card.Sector)} · Nv {card.Level}",
                17, TextAlignmentOptions.Bottom, new Color32(0x5a, 0x55, 0x60, 0xff));
            info.rectTransform.Anchor(Vector2.zero, new Vector2(1, 0), 10, 62, 14, -88);

            var chipsTag = UIFactory.Rect("ChipsTag", view.body).Anchor(Vector2.zero, new Vector2(1, 0), 16, 16, 20, -58);
            Art.Apply(UIFactory.Image(chipsTag, sectorColor), "tag");
            var chips = UIFactory.Text(chipsTag, "Chips", $"{card.BaseChips} fichas", 24, TextAlignmentOptions.Center, Color.white);
            chips.rectTransform.Stretch(4, 6, 4, 2);
            chips.fontStyle = FontStyles.Bold;
            Outline(chips);
            return view;
        }

        static void AutoSize(TextMeshProUGUI text, float min, float max)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = min;
            text.fontSizeMax = max;
        }

        static void Outline(TextMeshProUGUI text)
        {
            text.fontStyle = FontStyles.Bold;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0x3b, 0x33, 0x40, 0xff);
        }

        /// <summary>Marcada para descartar: la ficha sube y amarillea.</summary>
        public void SetSelected(bool selected)
        {
            paper.color = selected ? new Color32(0xff, 0xec, 0x9c, 0xff) : Color.white;
            body.offsetMin = new Vector2(0, selected ? SelectedLift : 0);
            body.offsetMax = new Vector2(0, selected ? SelectedLift : 0);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!InHand || screen.Busy) return;
            dragging = true;
            transform.localScale = Vector3.one * 1.1f; // la carta "se levanta" al cogerla
            group.blocksRaycasts = false; // para que el hueco de debajo reciba el OnDrop

            var rt = (RectTransform)transform;
            var size = rt.rect.size;
            rt.SetParent(screen.DragLayer, true);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            MoveTo(eventData);
            screen.OnCardDragStarted(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging) MoveTo(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            screen.OnCardDragEnded(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (InHand && !eventData.dragging) screen.ToggleSelected(Card);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (InHand && !dragging && !screen.Busy) transform.localScale = Vector3.one * HoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!dragging) transform.localScale = Vector3.one;
        }

        void MoveTo(PointerEventData eventData)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    screen.DragLayer, eventData.position, eventData.pressEventCamera, out var local))
                transform.localPosition = local;
        }
    }
}
