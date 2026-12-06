using Palatro.Core;
using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>
    /// La barra de 5 jokers. Se disparan de izquierda a derecha; en la tienda se pueden
    /// mover y quitar.
    /// </summary>
    public sealed class JokerBarView
    {
        readonly RectTransform root;
        readonly OfferScreen screen;
        readonly System.Collections.Generic.List<RectTransform> cells = new System.Collections.Generic.List<RectTransform>();

        /// <summary>La casilla de la barra en esa posición (para resaltar el joker al puntuar).</summary>
        public RectTransform CellAt(int index) => index >= 0 && index < cells.Count ? cells[index] : null;

        public JokerBarView(RectTransform root, OfferScreen screen)
        {
            this.root = root;
            this.screen = screen;
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(root, 10);
        }

        public void Refresh(RunState run)
        {
            UIFactory.ClearChildren(root);
            cells.Clear();
            bool editable = run.Phase == RunPhase.OfferCleared;

            for (int i = 0; i < RunState.MaxJokers; i++)
            {
                var cell = UIFactory.Rect($"JokerSlot {i + 1}", root);
                UIFactory.Size(cell, flexWidth: 1);
                cells.Add(cell);

                if (i >= run.Jokers.Count)
                {
                    Art.Apply(UIFactory.Image(cell, new Color(1, 1, 1, 0.6f)), "slot_open");
                    UIFactory.Text(cell, "Empty", $"{i + 1}. ranura libre", 20, TextAlignmentOptions.Center, new Color32(0x3b, 0x33, 0x40, 0xb0))
                        .rectTransform.Stretch(10, 4, 10, 4);
                    continue;
                }

                // Certificado enmarcado: icono del joker, nombre y efecto.
                var joker = run.Jokers[i];
                Art.Apply(UIFactory.Image(cell, Color.white), "certificate");
                var icon = Art.Icon(cell, Art.JokerIcon(joker.Id), 64).rectTransform;
                icon.anchorMin = icon.anchorMax = new Vector2(0, 0.5f);
                icon.anchoredPosition = new Vector2(48, 0);

                string family = ColorUtility.ToHtmlStringRGB(Palette.For(joker.Family));
                var text = UIFactory.Text(cell, "Text",
                    $"<b>{i + 1}. {joker.Name}</b>\n<size=15><color=#{family}>{joker.Description}</color></size>",
                    19, TextAlignmentOptions.Left, Palette.Ink);
                text.rectTransform.Stretch(90, 8, editable ? 120 : 16, 8);
                text.enableAutoSizing = true;
                text.fontSizeMin = 12;
                text.fontSizeMax = 19;

                if (!editable) continue;
                var buttons = UIFactory.Rect("Buttons", cell).Anchor(new Vector2(1, 0), Vector2.one, -114, 18, 14, 18);
                UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(buttons, 4);
                int index = i;
                var left = Small(UIFactory.Button(buttons, "Left", "<", Palette.Neutral, () => screen.MoveJoker(index, index - 1), 22));
                left.interactable = i > 0;
                var right = Small(UIFactory.Button(buttons, "Right", ">", Palette.Neutral, () => screen.MoveJoker(index, index + 1), 22));
                right.interactable = i < run.Jokers.Count - 1;
                Small(UIFactory.Button(buttons, "Remove", "x", Palette.Discard, () => screen.RemoveJoker(index), 22));
            }
        }

        /// <summary>Botón pequeño: bordes del 9-slice a la mitad para que no se monten.</summary>
        static UnityEngine.UI.Button Small(UnityEngine.UI.Button button)
        {
            ((UnityEngine.UI.Image)button.targetGraphic).pixelsPerUnitMultiplier = 2f;
            button.GetComponentInChildren<TMPro.TextMeshProUGUI>().rectTransform.Stretch(2, 6, 2, 2);
            return button;
        }
    }
}
