using System.Linq;
using Palatro.Core;
using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// La tienda entre ofertas: dos artículos, reroll y el selector de cartas del mazo
    /// para Máster y Tachar del CV. Solo llama a Shop y repinta.
    /// </summary>
    public sealed class ShopView
    {
        readonly OfferScreen screen;
        readonly RectTransform root, itemsRow, picker, pickerGrid;
        readonly TextMeshProUGUI header, message, pickerTitle;
        readonly UnityEngine.UI.Button rerollButton;

        RunState run;
        ShopItem picking;

        public ShopView(RectTransform root, OfferScreen screen, UnityEngine.Events.UnityAction onNextOffer)
        {
            this.root = root;
            this.screen = screen;
            Art.Apply(UIFactory.Image(root, Color.white, raycast: true), "cork", UnityEngine.UI.Image.Type.Tiled);

            header = UIFactory.Text(root, "Header", "", 34, TextAlignmentOptions.Top);
            header.rectTransform.Anchor(new Vector2(0, 1), Vector2.one, 40, -110, 40, 20);
            Outline(header);

            itemsRow = UIFactory.Rect("Items", root).Anchor(new Vector2(0.12f, 0.32f), new Vector2(0.88f, 0.82f));
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(itemsRow, 40);

            var bottom = UIFactory.Rect("Actions", root).Anchor(new Vector2(0.12f, 0.06f), new Vector2(0.88f, 0.28f));
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(bottom, 30);
            rerollButton = UIFactory.Button(bottom, "RerollButton", $"Reroll ({Shop.RerollCost} €)", Palette.Neutral, Reroll);
            message = UIFactory.Text(bottom, "Message", "", 24);
            UIFactory.Size(message.rectTransform, flexWidth: 1.5f);
            Outline(message);
            UIFactory.Button(bottom, "NextOfferButton", "Siguiente oferta", Palette.Send, onNextOffer);

            // Selector de carta del mazo (Máster / Tachar del CV)
            picker = UIFactory.Rect("DeckPicker", root).Stretch();
            Art.Apply(UIFactory.Image(picker, Color.white, raycast: true), "cork", UnityEngine.UI.Image.Type.Tiled);
            pickerTitle = UIFactory.Text(picker, "Title", "", 30, TextAlignmentOptions.Top);
            pickerTitle.rectTransform.Anchor(new Vector2(0, 1), Vector2.one, 30, -70, 30, 16);
            Outline(pickerTitle);
            pickerGrid = UIFactory.Rect("Grid", picker).Stretch(30, 100, 30, 80);
            var grid = pickerGrid.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(176, 62);
            grid.spacing = new Vector2(8, 8);
            grid.childAlignment = TextAnchor.UpperCenter;
            var cancel = UIFactory.Button(picker, "CancelButton", "Cancelar", Palette.Neutral, CancelPick);
            ((RectTransform)cancel.transform).Anchor(new Vector2(0.4f, 0), new Vector2(0.6f, 0), 0, 16, 0, -84);
            picker.gameObject.SetActive(false);
        }

        public void Refresh(RunState currentRun, bool visible)
        {
            run = currentRun;
            root.gameObject.SetActive(visible);
            if (!visible || run.Shop == null)
            {
                picking = null;
                return;
            }

            header.text = $"<b>Tienda</b>   <color=#FFD43B>{run.Money} €</color>\n" +
                          $"<size=24>Tu mazo: {run.Deck.Count} cartas · Jokers: {run.Jokers.Count}/{RunState.MaxJokers} (ordénalos arriba: se disparan de izquierda a derecha)</size>";
            rerollButton.interactable = run.Money >= Shop.RerollCost;

            UIFactory.ClearChildren(itemsRow);
            foreach (var item in run.Shop.Items) BuildItem(item);

            picker.gameObject.SetActive(picking != null);
            if (picking != null) BuildPicker();
        }

        void BuildItem(ShopItem item)
        {
            // Certificado: pergamino enmarcado. El resto: ficha de papel.
            var box = UIFactory.Rect("Item", itemsRow);
            Art.Apply(UIFactory.Image(box, Color.white), item.Kind == ShopItemKind.Certificate ? "certificate" : "card_paper");

            string iconName = item.Kind == ShopItemKind.Certificate ? Art.JokerIcon(item.Joker.Id)
                            : item.Kind == ShopItemKind.Course ? Art.SectorIcon(item.Card.Sector)
                            : item.Kind == ShopItemKind.Master ? Art.SectionIcon(Section.Education)
                            : "icon_strike";
            var icon = Art.Icon(box, iconName, 96).rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1);
            icon.anchoredPosition = new Vector2(0, -78);

            string kind = item.Kind == ShopItemKind.Certificate ? $"Certificado · {Palette.FamilyName(item.Joker.Family)}"
                        : item.Kind == ShopItemKind.Course ? $"Curso · {Names.Of(item.Card.Section)}"
                        : item.Kind == ShopItemKind.Master ? "Máster" : "Tachar del CV";
            // Máster y Tachar no tienen nombre propio: el tipo hace de título.
            string heading = item.Kind == ShopItemKind.Certificate ? $"<size=22><color=#7a6a50>{kind}</color></size>\n<b>{item.Joker.Name}</b>"
                           : item.Kind == ShopItemKind.Course ? $"<size=22><color=#7a6a50>{kind}</color></size>\n<b>{item.Card.Name}</b>"
                           : $"<b>{kind}</b>";
            var text = UIFactory.Text(box, "Text",
                $"{heading}\n\n<size=26>{item.Description}</size>",
                34, TextAlignmentOptions.Top, Palette.Ink);
            text.rectTransform.Stretch(30, 120, 30, 140);
            text.enableAutoSizing = true;
            text.fontSizeMin = 18;
            text.fontSizeMax = 34;

            string label = item.Sold ? "Comprado" : $"Comprar · {item.Price} €";
            var buy = UIFactory.Button(box, "BuyButton", label, item.Sold ? Palette.Neutral : Palette.Send, () => Buy(item));
            ((RectTransform)buy.transform).Anchor(new Vector2(0, 0), new Vector2(1, 0), 30, 28, 30, -108);
            buy.interactable = !item.Sold && item.Price <= run.Money;
        }

        void BuildPicker()
        {
            pickerTitle.text = picking.Kind == ShopItemKind.Master
                ? "<b>Máster:</b> elige la carta que sube un nivel"
                : $"<b>Tachar del CV:</b> elige la carta que sale de tu mazo (mínimo {Shop.MinDeckSize} cartas)";

            UIFactory.ClearChildren(pickerGrid);
            var cards = run.Deck.OrderBy(c => c.Section).ThenBy(c => c.Sector).ThenBy(c => c.Level).ToList();
            foreach (var card in cards)
            {
                bool valid = run.Shop.IsValidTarget(picking, card);
                var color = Palette.For(card.Sector);
                if (!valid) color = Color.Lerp(color, Palette.SlotClosed, 0.75f);
                var button = UIFactory.Button(pickerGrid, card.Name, $"{card.Name}\n<size=70%>{card.BaseChips} fichas</size>",
                    color, () => Pick(card), 17);
                ((UnityEngine.UI.Image)button.targetGraphic).pixelsPerUnitMultiplier = 2f; // bordes finos en botones pequeños
                button.GetComponentInChildren<TextMeshProUGUI>().rectTransform.Stretch(4, 8, 4, 2);
                button.interactable = valid;
            }
        }

        void Buy(ShopItem item)
        {
            if (item.NeedsTarget)
            {
                string check = run.Shop.CheckWithoutTarget(item);
                if (check != null)
                {
                    message.text = check;
                    return;
                }
                picking = item;
                message.text = "";
                screen.Refresh();
                return;
            }

            bool bought = run.Shop.TryBuy(item, null, out var error);
            message.text = bought ? $"Has comprado {item.Title}." : error;
            screen.PlaySfx(bought ? Sfx.Money : Sfx.Error);
            screen.Refresh();
        }

        void Pick(Card card)
        {
            var item = picking;
            picking = null;
            bool bought = run.Shop.TryBuy(item, card, out var error);
            screen.PlaySfx(bought ? Sfx.Money : Sfx.Error);
            message.text = bought
                ? (item.Kind == ShopItemKind.Master ? $"{card.Name} sube un nivel." : $"{card.Name} sale de tu mazo.")
                : error;
            screen.Refresh();
        }

        void CancelPick()
        {
            picking = null;
            screen.Refresh();
        }

        void Reroll()
        {
            message.text = run.Shop.TryReroll(out var error) ? "" : error;
            screen.Refresh();
        }

        public void ClearMessage() => message.text = "";

        /// <summary>Contorno oscuro para que el texto blanco se lea sobre el corcho.</summary>
        static void Outline(TextMeshProUGUI text)
        {
            text.fontStyle |= FontStyles.Bold;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0x1e, 0x1a, 0x22, 0xff);
        }
    }
}
