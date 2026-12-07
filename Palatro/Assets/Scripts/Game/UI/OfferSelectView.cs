using Palatro.Core;
using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Pantalla de la tanda: las tres empresas (pocha, tocha y jefe) en orden fijo.
    /// La actual se juega o, si no es el jefe, se salta a cambio de un certificado gratis.
    /// Las superadas llevan el sello CONTRATADO y las saltadas el de SALTADA.
    /// </summary>
    public sealed class OfferSelectView
    {
        readonly RectTransform root, columns;
        readonly TextMeshProUGUI header, message;
        readonly System.Action onPlay, onSkip;

        public OfferSelectView(RectTransform root, System.Action onPlay, System.Action onSkip)
        {
            this.root = root;
            this.onPlay = onPlay;
            this.onSkip = onSkip;
            Art.Apply(UIFactory.Image(root, Color.white, raycast: true), "wall_office", UnityEngine.UI.Image.Type.Tiled);

            header = UIFactory.Text(root, "Header", "", 40, TextAlignmentOptions.Top).Outlined();
            header.rectTransform.Anchor(new Vector2(0, 1), Vector2.one, 40, -120, 40, 18);

            columns = UIFactory.Rect("Offers", root).Anchor(new Vector2(0.06f, 0.1f), new Vector2(0.94f, 0.86f));
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(columns, 50);

            message = UIFactory.Text(root, "Message", "", 26, TextAlignmentOptions.Bottom).Outlined();
            message.rectTransform.Anchor(Vector2.zero, new Vector2(1, 0), 40, 10, 40, -60);
        }

        public void ShowMessage(string text) => message.text = text;

        public void Refresh(RunState run, bool visible)
        {
            root.gameObject.SetActive(visible);
            if (!visible) return;

            string record = Settings.BestAnte > 0 ? $"   <size=26>Récord: tanda {Settings.BestAnte}</size>" : "";
            header.text = $"<b>Tanda {run.Ante}</b>{record}\n" +
                          "<size=26>Juega la siguiente oferta o sáltatela a cambio de un certificado gratis. Al jefe no se le puede dar plantón.</size>";

            UIFactory.ClearChildren(columns);
            for (int i = 0; i < run.AnteOffers.Count; i++)
                BuildOffer(run, run.AnteOffers[i], run.AnteStatuses[i]);
        }

        void BuildOffer(RunState run, Offer offer, OfferStatus status)
        {
            bool boss = offer.Tier == OfferTier.Boss;
            bool current = status == OfferStatus.Current;
            var ink = boss ? Color.white : Palette.Ink;
            Color soft = boss ? new Color(1, 1, 1, 0.75f) : (Color)new Color32(0x5a, 0x55, 0x60, 0xff);

            var card = UIFactory.Rect(offer.Company, columns);
            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = status == OfferStatus.Upcoming ? 0.6f : 1f;
            Art.Apply(UIFactory.Image(card, Color.white), boss ? "panel_dark" : "card_paper");
            if (current) card.localScale = Vector3.one * 1.04f;

            var pin = Art.Icon(card, "pin", 48).rectTransform;
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 1);
            pin.anchoredPosition = new Vector2(0, -6);

            var icon = Art.Icon(card, TierIcon(offer.Tier), 128).rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 1);
            icon.anchoredPosition = new Vector2(0, -98);

            string sector = ColorUtility.ToHtmlStringRGB(Palette.For(offer.RequestedSector));
            string trap = offer.Modifier == OfferModifier.None ? ""
                : $"\n\n<color=#FFB35C><b>«{Names.Of(offer.Modifier)}»</b></color>\n<size=20>{Names.EffectOf(offer.Modifier)}</size>";
            string education = offer.RequiredEducationChips > 0
                ? $"\n<size=19>Ojo: pide poca formación (más de {offer.RequiredEducationChips * 2} fichas, sobrecualificado)</size>"
                : "";

            var text = UIFactory.Text(card, "Text",
                $"<size=20><color=#{ColorUtility.ToHtmlStringRGBA(soft)}>{Names.Of(offer.Tier).ToUpperInvariant()}</color></size>\n" +
                $"<b>{offer.Company}</b>\n" +
                $"<size=24>Busca <color=#{sector}><b>{Names.Of(offer.RequestedSector)}</b></color></size>\n\n" +
                $"<size=22>Nota mínima</size>\n<size=44><b>{offer.MinScore.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("es-ES"))}</b></size>" +
                trap + education,
                32, TextAlignmentOptions.Top, ink);
            // Con dos botones (Jugar y Saltar) hace falta más sitio abajo.
            bool twoButtons = current && run.CanSkip;
            float buttonsHeight = twoButtons ? 170 : 96;
            text.rectTransform.Stretch(26, current ? buttonsHeight + 40 : 30, 26, 170);
            text.enableAutoSizing = true;
            text.fontSizeMin = 16;
            text.fontSizeMax = 32;

            switch (status)
            {
                case OfferStatus.Current:
                    var buttons = UIFactory.Rect("Buttons", card).Anchor(Vector2.zero, new Vector2(1, 0), 24, 24, 24, -(24 + buttonsHeight));
                    UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(buttons, 10);
                    UIFactory.Button(buttons, "PlayOfferButton", "Jugar", Palette.Send, () => onPlay(), 30);
                    if (run.CanSkip)
                        UIFactory.Button(buttons, "SkipOfferButton", "Saltar · certificado gratis", Palette.Neutral, () => onSkip(), 22);
                    break;
                case OfferStatus.Cleared:
                    Stamp(card, "stamp_hired", -14);
                    break;
                case OfferStatus.Skipped:
                    Stamp(card, "stamp_skipped", 10);
                    break;
                default:
                    var next = UIFactory.Text(card, "Upcoming", "Próximamente", 26, TextAlignmentOptions.Bottom, soft);
                    next.rectTransform.Stretch(20, 40, 20, 0);
                    break;
            }
        }

        static void Stamp(RectTransform card, string sprite, float angle)
        {
            var image = Art.Icon(card, sprite, 0);
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.28f);
            if (image.sprite != null) rt.sizeDelta = image.sprite.rect.size * Art.Px;
            rt.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static string TierIcon(OfferTier tier) =>
            tier == OfferTier.Small ? "tier_small" : tier == OfferTier.Big ? "tier_big" : "tier_boss";
    }
}
