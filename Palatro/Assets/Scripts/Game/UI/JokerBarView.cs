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
                    UIFactory.Image(cell, new Color(1, 1, 1, 0.06f));
                    UIFactory.Text(cell, "Empty", $"{i + 1}. ranura libre", 20, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.35f))
                        .rectTransform.Stretch(10, 4, 10, 4);
                    continue;
                }

                var joker = run.Jokers[i];
                UIFactory.Image(cell, Palette.For(joker.Family));
                var text = UIFactory.Text(cell, "Text",
                    $"<b>{i + 1}. {joker.Name}</b>\n<size=16>{joker.Description}</size>",
                    20, TextAlignmentOptions.Left);
                text.rectTransform.Stretch(12, 4, editable ? 118 : 10, 4);

                if (!editable) continue;
                var buttons = UIFactory.Rect("Buttons", cell).Anchor(new Vector2(1, 0), Vector2.one, -112, 14, 6, 14);
                UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(buttons, 4);
                int index = i;
                var left = UIFactory.Button(buttons, "Left", "<", Palette.Neutral, () => screen.MoveJoker(index, index - 1), 24);
                left.interactable = i > 0;
                var right = UIFactory.Button(buttons, "Right", ">", Palette.Neutral, () => screen.MoveJoker(index, index + 1), 24);
                right.interactable = i < run.Jokers.Count - 1;
                UIFactory.Button(buttons, "Remove", "x", Palette.Discard, () => screen.RemoveJoker(index), 24);
            }
        }
    }
}
