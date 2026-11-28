using Palatro.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Palatro.Game.UI
{
    /// <summary>Un hueco del CV. Recibe cartas soltadas encima y se lo cuenta a OfferScreen.</summary>
    public sealed class SlotView : MonoBehaviour, IDropHandler
    {
        public Section Section { get; private set; }
        public int Index { get; private set; }
        public RectTransform CardHolder { get; private set; }

        OfferScreen screen;
        UnityEngine.UI.Image background;
        TextMeshProUGUI label;

        public static SlotView Create(RectTransform parent, Section section, int index, OfferScreen screen)
        {
            var rt = UIFactory.Rect($"Slot {Names.Of(section)} {index + 1}", parent);
            var view = rt.gameObject.AddComponent<SlotView>();
            view.Section = section;
            view.Index = index;
            view.screen = screen;
            view.background = UIFactory.Image(rt, Palette.SlotOpen, raycast: true);

            view.label = UIFactory.Text(rt, "Label", "", 26, TextAlignmentOptions.Center, Palette.Ink);
            view.label.rectTransform.Stretch(8, 8, 8, 8);

            view.CardHolder = UIFactory.Rect("CardHolder", rt).Stretch(6, 6, 6, 6);
            return view;
        }

        public void SetState(bool open, double multiplier, int opensAtRoll, bool highlight)
        {
            string mult = "×" + multiplier.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("es-ES"));
            label.text = open ? $"Hueco {Index + 1}\n<size=40><b>{mult}</b></size>"
                              : $"Cerrado\n<size=20>se abre en la tirada {opensAtRoll}</size>";
            label.color = open ? Palette.Ink : new Color(1, 1, 1, 0.4f);
            background.color = !open ? Palette.SlotClosed : highlight ? Palette.SlotValid : Palette.SlotOpen;
        }

        public void OnDrop(PointerEventData eventData) => screen.OnCardDroppedOnSlot(this);
    }
}
