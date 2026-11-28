using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Palatro.Core;
using Palatro.Core.Scoring;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Pantalla de una oferta, con cartas feas y sin animaciones (paso 2 del plan).
    /// Monta su propia UI al arrancar. No calcula nada: llama a OfferRound y repinta.
    /// </summary>
    public sealed class OfferScreen : MonoBehaviour
    {
        static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

        [Tooltip("Índice en OfferCatalog.Default de la oferta con la que se empieza (0-7).")]
        [SerializeField] int offerIndex;

        [Tooltip("Semilla para barajar. 0 = aleatoria en cada partida.")]
        [SerializeField] int seed;

        OfferRound round;
        readonly HashSet<Card> selected = new HashSet<Card>();
        readonly Dictionary<(Section, int), SlotView> slots = new Dictionary<(Section, int), SlotView>();
        SlotView pendingDrop;

        public RectTransform DragLayer { get; private set; }

        /// <summary>Estado de la oferta en juego (solo lectura, para depurar y para tests).</summary>
        public OfferRound Round => round;

        TextMeshProUGUI offerText, scoreText, rollText, logText, messageText, resultText;
        RectTransform handArea, resultPanel;
        UnityEngine.UI.Button sendButton, discardButton, nextButton, retryButton;

        // ------------------------------------------------------------------ ciclo de vida

        void Awake()
        {
            EnsureEventSystem();
            BuildUI();
            StartOffer(offerIndex);
        }

        void StartOffer(int index)
        {
            offerIndex = Mathf.Clamp(index, 0, OfferCatalog.Default.Count - 1);
            var rng = seed != 0 ? new System.Random(seed) : new System.Random();
            round = new OfferRound(OfferCatalog.Default[offerIndex], StandardDeck.Create(), rng);
            selected.Clear();
            ShowMessage("Arrastra cartas de la mano a los huecos abiertos. Clic para marcar descartes.");
            Refresh();
        }

        // ------------------------------------------------------------------ acciones

        public void ToggleSelected(Card card)
        {
            if (!selected.Remove(card)) selected.Add(card);
            Refresh();
        }

        public void OnCardDragStarted(CardView view)
        {
            pendingDrop = null;
            RefreshSlots(view.Card);
        }

        public void OnCardDroppedOnSlot(SlotView slot) => pendingDrop = slot;

        public void OnCardDragEnded(CardView view)
        {
            var slot = pendingDrop;
            pendingDrop = null;

            if (slot != null)
            {
                if (slot.Section != view.Card.Section)
                    ShowMessage($"{view.Card.Name} va en {Names.Of(view.Card.Section)}.", true);
                else if (round.TryPlace(view.Card, slot.Index, out var error))
                {
                    selected.Remove(view.Card);
                    ShowMessage("");
                }
                else
                    ShowMessage(error, true);
            }
            Refresh();
        }

        void Send()
        {
            if (round.State != RoundState.Playing) return;
            var result = round.Send();
            selected.RemoveWhere(c => !round.Hand.Contains(c));
            ShowMessage($"Has enviado el CV: {Format(result.Points)} puntos.");
            Refresh();
        }

        void Discard()
        {
            if (round.TryDiscard(selected.ToList(), out var error))
            {
                selected.Clear();
                ShowMessage("");
            }
            else
                ShowMessage(error, true);
            Refresh();
        }

        // ------------------------------------------------------------------ pintar

        void Refresh()
        {
            var offer = round.Offer;

            string modifier = offer.Modifier == OfferModifier.None ? ""
                : $"\n<color=#FFB35C>«{Names.Of(offer.Modifier)}»</color> <size=20>{Names.EffectOf(offer.Modifier)}</size>";
            offerText.text = $"<b>{offer.Company}</b>  <size=22>oferta {offerIndex + 1}/{OfferCatalog.Default.Count}</size>\n" +
                             $"<size=24>Busca <b>{Names.Of(offer.RequestedSector)}</b> (sus cartas ×2 fichas)</size>{modifier}";
            scoreText.text = $"<size=22>Acumulado / Nota mínima</size>\n<b>{Format(round.Accumulated)}</b> / {Format(offer.MinScore)}";
            rollText.text = $"Tirada <b>{round.Roll}/{round.TotalRolls}</b>\n" +
                            $"<size=24>Descartes {round.DiscardsLeft} · Mazo {round.DrawPileCount}</size>";

            RefreshSlots(null);
            RefreshHand();

            bool playing = round.State == RoundState.Playing;
            sendButton.interactable = playing;
            discardButton.interactable = playing && selected.Count > 0 && round.DiscardsLeft > 0;
            discardButton.SetLabel(selected.Count > 0 ? $"Descartar ({selected.Count})" : "Descartar");

            logText.text = BuildLog(round.LastResult);
            RefreshResult();
        }

        void RefreshSlots(Card dragging)
        {
            var rules = ScoreEvaluator.PreviewRules(round.Board, round.Offer);
            foreach (var pair in slots)
            {
                var (section, index) = pair.Key;
                var view = pair.Value;
                bool open = round.IsSlotOpen(section, index);
                bool valid = dragging != null && dragging.Section == section && round.CheckPlace(dragging, index) == null;
                view.SetState(open, rules.GetSlotMultiplier(section, index), index + 1, valid);

                if (dragging != null) continue; // durante el arrastre no se reconstruyen cartas
                Clear(view.CardHolder);
                var card = round.Board.Get(section, index);
                if (card != null)
                    ((RectTransform)CardView.Create(view.CardHolder, card, this, inHand: false).transform).Stretch();
            }
        }

        void RefreshHand()
        {
            Clear(handArea);
            foreach (var card in round.Hand)
            {
                var view = CardView.Create(handArea, card, this, inHand: true);
                view.SetSelected(selected.Contains(card));
            }
        }

        void RefreshResult()
        {
            bool over = round.State != RoundState.Playing;
            resultPanel.gameObject.SetActive(over);
            if (!over) return;

            var offer = round.Offer;
            if (round.State == RoundState.Won)
            {
                resultText.text = $"<size=56><b>¡Te cogen!</b></size>\n\n{offer.Company}: {Format(round.Accumulated)} / {Format(offer.MinScore)}\n" +
                                  $"Tiradas sobrantes: {round.UnusedRolls}";
                bool hasNext = offerIndex + 1 < OfferCatalog.Default.Count;
                nextButton.gameObject.SetActive(true);
                nextButton.SetLabel(hasNext ? "Siguiente oferta" : "Volver a empezar");
            }
            else
            {
                resultText.text = $"<size=56><b>Te quedas fuera del proceso</b></size>\n\n{offer.Company}: {Format(round.Accumulated)} / {Format(offer.MinScore)}";
                nextButton.gameObject.SetActive(false);
            }
        }

        static string BuildLog(ScoreResult result)
        {
            if (result == null) return "<color=#888>Aún no has enviado el CV.</color>";

            var sb = new StringBuilder();
            foreach (var e in result.Events)
            {
                string v = e.Value.ToString("0.##", Es);
                switch (e.Operation)
                {
                    case ScoreOperation.AddChips: sb.AppendLine($"<color=#6FB7FF>+{v} fichas</color>  {e.Label}"); break;
                    case ScoreOperation.MultiplyChips: sb.AppendLine($"<color=#6FB7FF>×{v} fichas</color>  {e.Label}"); break;
                    case ScoreOperation.AddMult: sb.AppendLine($"<color=#FF6F6F>+{v} mult</color>  {e.Label}"); break;
                    case ScoreOperation.MultiplyMult: sb.AppendLine($"<color=#FF6F6F>×{v} mult</color>  {e.Label}"); break;
                    case ScoreOperation.AddMoney: sb.AppendLine($"<color=#FFD43B>+{v} €</color>  {e.Label}"); break;
                    case ScoreOperation.Nullified: sb.AppendLine($"<color=#888><s>{e.Label}</s> (anulado)</color>"); break;
                    case ScoreOperation.RuleChange: sb.AppendLine($"<color=#FFB35C>{e.Label}</color>"); break;
                    case ScoreOperation.Total:
                        sb.AppendLine();
                        sb.AppendLine($"<b>{e.ChipsAfter.ToString("0.##", Es)} × {e.MultAfter.ToString("0.##", Es)} = {Format((long)e.Value)}</b>");
                        break;
                }
            }
            return sb.ToString();
        }

        void ShowMessage(string text, bool error = false)
        {
            messageText.text = text;
            messageText.color = error ? Palette.Error : Color.white;
        }

        static string Format(long n) => n.ToString("N0", Es);

        static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Destroy(parent.GetChild(i).gameObject);
        }

        // ------------------------------------------------------------------ montaje

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)canvasGo.transform;

            UIFactory.Image(UIFactory.Rect("Background", root).Stretch(), Palette.Background);

            // Barra superior: oferta · acumulado · tirada
            var top = UIFactory.Rect("TopBar", root).Anchor(new Vector2(0, 1), new Vector2(1, 1), 0, -130, 0, 0);
            UIFactory.Image(top, Palette.Panel);
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(top, 20, new RectOffset(30, 30, 10, 10));
            offerText = UIFactory.Text(top, "Offer", "", 34, TextAlignmentOptions.Left);
            UIFactory.Size(offerText.rectTransform, flexWidth: 2);
            scoreText = UIFactory.Text(top, "Score", "", 40);
            UIFactory.Size(scoreText.rectTransform, flexWidth: 1);
            rollText = UIFactory.Text(top, "Roll", "", 34, TextAlignmentOptions.Right);
            UIFactory.Size(rollText.rectTransform, flexWidth: 1);

            // Tablero: tres columnas, una por sección
            var board = UIFactory.Rect("Board", root).Anchor(Vector2.zero, new Vector2(0.72f, 1), 20, 340, 10, 145);
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(board, 20);
            foreach (var section in CVBoard.Sections)
            {
                var column = UIFactory.Rect(Names.Of(section), board);
                // Sin forzar expansión: la cabecera se queda en su alto y los huecos reparten el resto.
                UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(column, 10, expandHeight: false);
                var header = UIFactory.Text(column, "Header", Names.Of(section), 30);
                header.fontStyle = FontStyles.Bold;
                UIFactory.Size(header.rectTransform, height: 44, flexHeight: 0);
                for (int i = 0; i < CVBoard.DefaultSlotsPerSection; i++)
                {
                    var slot = SlotView.Create(column, section, i, this);
                    UIFactory.Size((RectTransform)slot.transform, flexHeight: 1);
                    slots[(section, i)] = slot;
                }
            }

            // Registro de la última puntuación
            var logPanel = UIFactory.Rect("ScoreLog", root).Anchor(new Vector2(0.72f, 0), Vector2.one, 10, 340, 20, 145);
            UIFactory.Image(logPanel, Palette.Panel);
            var logTitle = UIFactory.Text(logPanel, "Title", "Última puntuación", 26, TextAlignmentOptions.Top);
            logTitle.rectTransform.Stretch(16, 0, 16, 12);
            logTitle.fontStyle = FontStyles.Bold;
            logText = UIFactory.Text(logPanel, "Log", "", 20, TextAlignmentOptions.TopLeft);
            logText.rectTransform.Stretch(16, 12, 16, 52);
            logText.overflowMode = TextOverflowModes.Truncate;

            // Abajo: mano y botones
            var bottom = UIFactory.Rect("Bottom", root).Anchor(Vector2.zero, new Vector2(1, 0), 20, 20, 20, -310);
            handArea = UIFactory.Rect("Hand", bottom).Stretch(0, 0, 380, 0);
            var handLayout = UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(handArea, 12,
                controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            handLayout.childAlignment = TextAnchor.MiddleLeft;

            var controls = UIFactory.Rect("Controls", bottom).Anchor(new Vector2(1, 0), Vector2.one, -360, 0, 0, 0);
            UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(controls, 14);
            sendButton = UIFactory.Button(controls, "SendButton", "Enviar CV", Palette.Send, Send);
            UIFactory.Size((RectTransform)sendButton.transform, height: 100, flexHeight: 0);
            discardButton = UIFactory.Button(controls, "DiscardButton", "Descartar", Palette.Discard, Discard);
            UIFactory.Size((RectTransform)discardButton.transform, height: 80, flexHeight: 0);
            messageText = UIFactory.Text(controls, "Message", "", 22);
            UIFactory.Size(messageText.rectTransform, flexHeight: 1);

            DragLayer = UIFactory.Rect("DragLayer", root).Stretch();

            // Fin de oferta
            resultPanel = UIFactory.Rect("ResultPanel", root).Stretch();
            UIFactory.Image(resultPanel, new Color(0, 0, 0, 0.75f), raycast: true);
            var box = UIFactory.Rect("Box", resultPanel).Anchor(new Vector2(0.3f, 0.3f), new Vector2(0.7f, 0.7f));
            UIFactory.Image(box, Palette.Panel);
            resultText = UIFactory.Text(box, "Text", "", 32);
            resultText.rectTransform.Stretch(30, 130, 30, 30);
            var buttons = UIFactory.Rect("Buttons", box).Anchor(Vector2.zero, new Vector2(1, 0), 30, 30, 30, -100);
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(buttons, 20);
            retryButton = UIFactory.Button(buttons, "RetryButton", "Repetir oferta", Palette.Neutral, () => StartOffer(offerIndex));
            nextButton = UIFactory.Button(buttons, "NextButton", "Siguiente oferta", Palette.Send,
                () => StartOffer(offerIndex + 1 < OfferCatalog.Default.Count ? offerIndex + 1 : 0));
            resultPanel.gameObject.SetActive(false);
        }
    }
}
