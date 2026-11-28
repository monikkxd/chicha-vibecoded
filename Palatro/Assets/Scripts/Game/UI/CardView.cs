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

        OfferScreen screen;
        UnityEngine.UI.Image frame;
        CanvasGroup group;
        bool dragging;

        public static CardView Create(RectTransform parent, Card card, OfferScreen screen, bool inHand)
        {
            var rt = UIFactory.Rect("Card " + card.Name, parent);
            var view = rt.gameObject.AddComponent<CardView>();
            view.Card = card;
            view.InHand = inHand;
            view.screen = screen;
            view.group = rt.gameObject.AddComponent<CanvasGroup>();
            view.frame = UIFactory.Image(rt, Palette.CardFrame, raycast: true);

            var body = UIFactory.Rect("Body", rt).Stretch(5, 5, 5, 5);
            UIFactory.Image(body, Palette.For(card.Sector));

            if (!inHand)
            {
                // Versión compacta para el tablero: nombre a la izquierda, fichas a la derecha.
                var line = UIFactory.Text(body, "Name", $"{card.Name}\n<size=70%>{Names.Of(card.Sector)} · Nv {card.Level}</size>",
                    24, TextAlignmentOptions.Left, Palette.Ink);
                line.rectTransform.Stretch(12, 4, 110, 4);
                line.fontStyle = FontStyles.Bold;
                var value = UIFactory.Text(body, "Chips", $"{card.BaseChips}\n<size=60%>fichas</size>", 30, TextAlignmentOptions.Right, Color.white);
                value.rectTransform.Stretch(0, 4, 12, 4);
                value.fontStyle = FontStyles.Bold;
                return view;
            }

            var name = UIFactory.Text(body, "Name", card.Name, 24, TextAlignmentOptions.Top, Palette.Ink);
            name.rectTransform.Stretch(8, 0, 8, 8);
            name.fontStyle = FontStyles.Bold;

            var info = UIFactory.Text(body, "Info",
                $"{Names.Of(card.Section)}\n{Names.Of(card.Sector)} · Nv {card.Level}",
                18, TextAlignmentOptions.Bottom, Palette.Ink);
            info.rectTransform.Stretch(6, 40, 6, 0);

            var chips = UIFactory.Text(body, "Chips", $"{card.BaseChips} fichas", 24, TextAlignmentOptions.Bottom, Color.white);
            chips.rectTransform.Stretch(6, 6, 6, 0);
            chips.fontStyle = FontStyles.Bold;
            return view;
        }

        public void SetSelected(bool selected) => frame.color = selected ? Palette.Selected : Palette.CardFrame;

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
