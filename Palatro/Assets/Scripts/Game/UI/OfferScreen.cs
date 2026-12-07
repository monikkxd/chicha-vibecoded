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

        [Tooltip("Para depurar: tanda por la que empieza la partida (1 = la normal).")]
        [SerializeField] int startAnte = 1;

        [Tooltip("Semilla para barajar. 0 = aleatoria en cada partida.")]
        [SerializeField] int seed;

        RunState run;
        OfferRound round => run.CurrentRound;
        readonly HashSet<Card> selected = new HashSet<Card>();
        readonly Dictionary<(Section, int), SlotView> slots = new Dictionary<(Section, int), SlotView>();
        SlotView pendingDrop;

        public RectTransform DragLayer { get; private set; }

        /// <summary>Estado de la partida y de la oferta en juego (solo lectura, para depurar y para tests).</summary>
        public RunState Run => run;
        public OfferRound Round => round;

        TextMeshProUGUI offerText, scoreText, rollText, logText, messageText, resultText;
        RectTransform handArea, resultPanel;
        UnityEngine.UI.Button discardButton, nextButton, retryButton;
        CVPaper paper;
        JokerBarView jokerBar;
        ShopView shopView;
        OfferSelectView selectView;
        bool shopOpen;

        // Paso 5: animación de puntuación y juice
        Sfx sfx;
        ScoreAnimator animator;
        TextMeshProUGUI chipsValue, multValue;
        RectTransform chipsBox, multBox, boardRoot, popupLayer, blocker;
        InterviewerView interviewer;

        /// <summary>Hueco del borde de la mesa, desde abajo: ahí se apoyan la mano y la entrevistadora.</summary>
        const float DeskTop = 332f;
        /// <summary>Escala de la entrevistadora (píxeles de pantalla por píxel del sprite).</summary>
        const float InterviewerScale = Art.Px;
        readonly Dictionary<Section, RectTransform> headers = new Dictionary<Section, RectTransform>();

        /// <summary>True mientras se anima una puntuación: la pantalla no acepta acciones.</summary>
        public bool Busy => (animator != null && animator.IsPlaying) || (paper != null && paper.Animating);

        public void PlaySfx(int clip, float pitch = 1f) => sfx.Play(clip, pitch);

        // ------------------------------------------------------------------ ciclo de vida

        void Awake()
        {
            EnsureEventSystem();
            sfx = new Sfx(gameObject);
            BuildUI();
            animator = new ScoreAnimator(this, new ScoreAnimator.Targets
            {
                PopupLayer = popupLayer,
                ShakeRoot = boardRoot,
                ChipsValue = chipsValue,
                MultValue = multValue,
                ChipsBox = chipsBox,
                MultBox = multBox,
                Resolve = ResolveTarget,
                ShowAccumulated = ShowAccumulated,
                OnEvent = ReactTo,
            }, sfx);
            StartRun();
        }

        void StartRun()
        {
            var rng = seed != 0 ? new System.Random(seed) : new System.Random();
            run = RunState.NewStandard(rng, Mathf.Max(1, startAnte));
            ShowChoosing("");
        }

        /// <summary>Vuelve a la pantalla de la tanda (al empezar, tras la tienda o tras saltar).</summary>
        void ShowChoosing(string message)
        {
            shopOpen = false;
            selected.Clear();
            if (run.Ante > 1) Settings.RecordAnte(run.Ante); // llegar a la tanda 1 no tiene mérito
            selectView.ShowMessage(message);
            Refresh();
        }

        void PlayOffer()
        {
            if (run.Phase != RunPhase.ChoosingOffer) return;
            sfx.Play(Sfx.Place, 0.9f);
            run.PlayCurrent();
            interviewer.SetMood(InterviewerView.Mood.Happy, 0.8f);
            OnOfferStarted();
        }

        void SkipOffer()
        {
            if (!run.CanSkip) return;
            var reward = run.Skip();
            sfx.Play(Sfx.Money);
            interviewer.SetMood(InterviewerView.Mood.Surprised, 1.2f);
            string text = reward.Joker == null
                ? $"Te saltas la oferta y te llevas {reward.Money} €."
                : reward.Equipped
                    ? $"Te saltas la oferta y te llevas el certificado «{reward.Joker.Name}»."
                    : $"No te cabe «{reward.Joker.Name}»: te llevas {reward.Money} € en su lugar.";
            ShowChoosing(text);
        }

        void OpenShop()
        {
            shopOpen = true;
            shopView.ClearMessage();
            Refresh();
        }

        /// <summary>Botón "Siguiente oferta" de la tienda: vuelve a la tanda.</summary>
        void NextOffer()
        {
            run.LeaveShop();
            ShowChoosing("");
        }

        void OnOfferStarted()
        {
            shopOpen = false;
            selected.Clear();
            if (run.Notices.Count > 0)
                ShowMessage(string.Join("\n", run.Notices), true);
            else
                ShowMessage("Arrastra cartas de la mano a los huecos abiertos. Clic para marcar descartes.");
            Refresh();
        }

        // ------------------------------------------------------------------ acciones

        public void MoveJoker(int from, int to)
        {
            if (!run.TryMoveJoker(from, to, out var error)) ShowMessage(error, true);
            Refresh();
        }

        public void RemoveJoker(int index)
        {
            if (!run.TryRemoveJoker(index, out var error)) ShowMessage(error, true);
            Refresh();
        }

        public void ToggleSelected(Card card)
        {
            if (Busy) return;
            if (!selected.Remove(card)) selected.Add(card);
            sfx.Play(Sfx.Click, selected.Contains(card) ? 1.2f : 0.9f);
            Refresh();
        }

        public void OnCardDragStarted(CardView view)
        {
            sfx.Play(Sfx.Click, 0.8f);
            pendingDrop = null;
            if (!paper.IsOpen) ShowMessage("Abre tu CV (arrástralo de la bandeja a la mesa) para colocar cartas.", true);
            RefreshSlots(view.Card);
        }

        public void OnCardDroppedOnSlot(SlotView slot) => pendingDrop = slot;

        public void OnCardDragEnded(CardView view)
        {
            var slot = pendingDrop;
            pendingDrop = null;

            // La carta arrastrada vive en DragLayer, fuera de la mano y de los huecos, así que
            // Refresh no la borraría: se quita aquí y Refresh pinta la carta donde toque.
            // (Solo la carta: el CV arrastrable también usa esta capa.)
            if (view.transform.parent == DragLayer) Destroy(view.gameObject);

            bool placed = false;
            if (slot != null)
            {
                if (slot.Section != view.Card.Section)
                    ShowMessage($"{view.Card.Name} va en {Names.Of(view.Card.Section)}.", true);
                else if (round.TryPlace(view.Card, slot.Index, out var error))
                {
                    selected.Remove(view.Card);
                    ShowMessage("");
                    placed = true;
                }
                else
                    ShowMessage(error, true);
            }
            Refresh();

            if (placed)
            {
                StartCoroutine(Juice.Punch(slot.CardHolder, 0.15f, 0.18f));
                sfx.Play(Sfx.Place);
            }
            else if (slot != null)
            {
                sfx.Play(Sfx.Error);
                interviewer.SetMood(InterviewerView.Mood.Bored, 0.9f);
            }
        }

        /// <summary>La entrevistadora reacciona a cada paso de la puntuación.</summary>
        void ReactTo(ScoreEvent e)
        {
            switch (e.Operation)
            {
                case ScoreOperation.MultiplyMult: interviewer.SetMood(InterviewerView.Mood.Surprised, 0.9f); break;
                case ScoreOperation.AddMult: interviewer.SetMood(InterviewerView.Mood.Happy, 0.5f); break;
                case ScoreOperation.Nullified: interviewer.SetMood(InterviewerView.Mood.Bored, 0.7f); break;
                case ScoreOperation.MultiplyChips: interviewer.SetMood(InterviewerView.Mood.Bored, 0.8f); break;
                case ScoreOperation.NullifyRoll: interviewer.SetMood(InterviewerView.Mood.Angry, 1.6f); break;
            }
        }

        void Send()
        {
            if (Busy || run.Phase != RunPhase.InOffer) return;
            var sentRound = round;
            long before = sentRound.Accumulated;
            // El Core ya lo ha resuelto todo (puntos, azar, cobro); la animación solo lo cuenta.
            var result = run.Send();
            StartCoroutine(AnimateSend(sentRound, result, before));
        }

        System.Collections.IEnumerator AnimateSend(OfferRound sentRound, ScoreResult result, long before)
        {
            blocker.gameObject.SetActive(true);
            paper.Interactable = false;
            discardButton.interactable = false;
            ShowMessage("<size=18>Clic para acelerar</size>");
            logText.text = "<color=#888>Puntuando…</color>"; // el desglose se enseña al final, no antes
            interviewer.Typing = false;   // deja de teclear y lee tu CV en voz alta
            interviewer.Talking = true;

            yield return animator.Play(result, before, sentRound.Accumulated, sentRound.State == RoundState.Won);

            // Oferta terminada: el CV se dobla y vuelve a la bandeja con el sello antes del resultado.
            if (sentRound.State != RoundState.Playing) yield return paper.FoldToTray(sentRound.State == RoundState.Won);

            interviewer.Talking = false;
            interviewer.Typing = true;
            if (sentRound.State == RoundState.Won) interviewer.SetMood(InterviewerView.Mood.Happy, 3f);
            else if (sentRound.State == RoundState.Lost) interviewer.SetMood(InterviewerView.Mood.Angry, 4f);
            else if (result.Points >= sentRound.Offer.MinScore * 0.35) interviewer.SetMood(InterviewerView.Mood.Happy, 1.5f);
            else interviewer.SetMood(InterviewerView.Mood.Bored, 2f);

            blocker.gameObject.SetActive(false);
            selected.RemoveWhere(c => !round.Hand.Contains(c));
            ShowMessage($"Has enviado el CV: {Format(result.Points)} puntos.");
            Refresh();
        }

        void Discard()
        {
            if (Busy) return;
            if (round.TryDiscard(selected.ToList(), out var error))
            {
                selected.Clear();
                ShowMessage("");
                sfx.Play(Sfx.Place, 1.3f);
            }
            else
            {
                ShowMessage(error, true);
                sfx.Play(Sfx.Error);
            }
            Refresh();
        }

        /// <summary>Dónde pasa cada evento del registro, para resaltarlo y sacar el texto flotante.</summary>
        RectTransform ResolveTarget(ScoreEvent e)
        {
            for (int i = 0; i < run.Jokers.Count; i++)
                if (run.Jokers[i].Id == e.SourceId) return jokerBar.CellAt(i);

            if (e.Slot.HasValue && slots.TryGetValue((e.Slot.Value.Section, e.Slot.Value.Index), out var slot))
            {
                foreach (Transform child in slot.CardHolder)
                    if (child.gameObject.activeSelf) return (RectTransform)child;
                return (RectTransform)slot.transform;
            }

            if (e.SourceId == OfferModifierEffect.SourceId) return offerText.rectTransform;
            if (e.Section.HasValue && headers.TryGetValue(e.Section.Value, out var header)) return header;
            return null; // combos horizontales: sobre el contador de mult
        }

        void ShowAccumulated(long accumulated) =>
            scoreText.text = $"<size=22>Acumulado / Nota mínima</size>\n<b>{Format(accumulated)}</b> / {Format(round.Offer.MinScore)}";

        // ------------------------------------------------------------------ pintar

        /// <summary>Repinta todo a partir del estado de la partida.</summary>
        public void Refresh()
        {
            jokerBar.Refresh(run);
            bool choosing = run.Phase == RunPhase.ChoosingOffer;
            selectView.Refresh(run, choosing);
            shopView.Refresh(run, shopOpen && run.Phase == RunPhase.OfferCleared);

            if (choosing || round == null)
            {
                // Pantalla de la tanda: la barra de arriba resume la partida.
                offerText.text = $"<b>Tanda {run.Ante}</b>\n<size=24>Elige tu próxima oferta</size>";
                string record = Settings.BestAnte > 0 ? $"Récord: tanda {Settings.BestAnte}" : "Primera partida";
                scoreText.text = $"<size=22>Ofertas superadas: {run.OffersCleared}</size>\n<size=30>{record}</size>";
                rollText.text = $"<color=#FFD43B>{run.Money} €</color>\n<size=24>Mazo: {run.Deck.Count} cartas</size>";
                paper.Interactable = false;
                discardButton.interactable = false;
                RefreshResult();
                return;
            }

            var offer = round.Offer;

            string modifier = offer.Modifier == OfferModifier.None ? ""
                : $"\n<color=#FFB35C>«{Names.Of(offer.Modifier)}»</color> <size=20>{Names.EffectOf(offer.Modifier)}</size>";
            offerText.text = $"<b>{offer.Company}</b>  <size=22>tanda {offer.Ante} · {Names.Of(offer.Tier).ToLowerInvariant()}</size>\n" +
                             $"<size=24>Busca <b>{Names.Of(offer.RequestedSector)}</b> (sus cartas ×2 fichas)</size>{modifier}";
            ShowAccumulated(round.Accumulated);
            if (round.LastResult != null) animator.ShowStatic(round.LastResult.Chips, round.LastResult.Mult);
            else animator.ShowStatic(0, 0);
            rollText.text = $"Tirada <b>{round.Roll}/{round.TotalRolls}</b>   <color=#FFD43B>{run.Money} €</color>\n" +
                            $"<size=24>Descartes {round.DiscardsLeft} · Mazo {round.DrawPileCount}</size>";

            RefreshSlots(null);
            RefreshHand();

            bool playing = run.Phase == RunPhase.InOffer;
            paper.Interactable = playing;
            paper.SetOffer($"Oferta: {offer.Company}\n<color=#{ColorUtility.ToHtmlStringRGB(Palette.For(offer.RequestedSector))}>Busca {Names.Of(offer.RequestedSector)}</color>");
            discardButton.interactable = playing && selected.Count > 0 && round.DiscardsLeft > 0;
            discardButton.SetLabel(selected.Count > 0 ? $"Descartar ({selected.Count})" : "Descartar");

            logText.text = BuildLog(round.LastResult);
            RefreshResult();
        }

        void RefreshSlots(Card dragging)
        {
            var rules = ScoreEvaluator.PreviewRules(round.Board, round.Offer, round.Jokers);
            foreach (var pair in slots)
            {
                var (section, index) = pair.Key;
                var view = pair.Value;
                // El cuarto hueco solo existe con Fuente Arial 9.
                bool exists = index < round.Board.SlotCount(section);
                view.gameObject.SetActive(exists);
                if (!exists) continue;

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
            var phase = run.Phase;
            bool show = phase == RunPhase.Defeat || (phase == RunPhase.OfferCleared && !shopOpen);
            resultPanel.gameObject.SetActive(show);
            if (!show) return;

            var offer = round.Offer;
            string score = $"{offer.Company}: {Format(round.Accumulated)} / {Format(offer.MinScore)}";
            switch (phase)
            {
                case RunPhase.OfferCleared:
                    string next = run.CurrentTier == OfferTier.Boss
                        ? $"Has tumbado al jefe: siguiente, la <b>tanda {run.Ante + 1}</b>"
                        : $"Siguiente: <b>{run.AnteOffers[run.TierIndex + 1].Company}</b> ({Names.Of((OfferTier)(run.TierIndex + 1)).ToLowerInvariant()})";
                    resultText.text = $"<size=56><b>¡Te cogen!</b></size>\n{score}\n\n{PayoutText(run.LastPayout, run.Money)}\n\n" +
                                      $"<size=24>{next}</size>";
                    nextButton.SetLabel("Ir a la tienda");
                    break;
                default:
                    bool newRecord = Settings.RecordAnte(run.Ante);
                    string record = newRecord ? "<color=#FFD43B>¡Récord nuevo!</color>" : $"Récord: tanda {Settings.BestAnte}";
                    resultText.text = $"<size=56><b>Te quedas fuera del proceso</b></size>\n{score}\n\n" +
                                      $"Llegaste a la tanda {run.Ante} ({Names.Of(offer.Tier).ToLowerInvariant()}) " +
                                      $"con {run.OffersCleared} ofertas superadas y {run.Money} €.\n{record}";
                    break;
            }
            nextButton.gameObject.SetActive(phase == RunPhase.OfferCleared);
            retryButton.gameObject.SetActive(phase != RunPhase.OfferCleared);
        }

        static string PayoutText(Payout p, int money)
        {
            var sb = new StringBuilder("<size=28>");
            sb.AppendLine($"Sueldo por superar la oferta: <color=#FFD43B>+{p.OfferReward} €</color>");
            if (p.UnusedRolls > 0) sb.AppendLine($"Tiradas sin usar ({p.UnusedRolls}): <color=#FFD43B>+{p.UnusedRollsReward} €</color>");
            if (p.ReconversionReward > 0) sb.AppendLine($"Reconversión: <color=#FFD43B>+{p.ReconversionReward} €</color>");
            if (p.Interest > 0) sb.AppendLine($"Interés del paro: <color=#FFD43B>+{p.Interest} €</color>");
            sb.Append($"<b>Total: {money} €</b></size>");
            return sb.ToString();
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
                    case ScoreOperation.AddMoney: sb.AppendLine($"<color=#FFD43B>+{v} €</color>  {e.Label} (se cobra al superar la oferta)"); break;
                    case ScoreOperation.Nullified: sb.AppendLine($"<color=#888><s>{e.Label}</s> (anulado)</color>"); break;
                    case ScoreOperation.RuleChange: sb.AppendLine($"<color=#FFB35C>{e.Label}</color>"); break;
                    case ScoreOperation.NullifyRoll: sb.AppendLine($"<color=#FF4F4F><b>{e.Label}</b></color>"); break;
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
            messageText.color = error ? (Color)new Color32(0xb3, 0x30, 0x45, 0xff) : Palette.Ink;
        }

        static string Format(long n) => n.ToString("N0", Es);

        static void Clear(Transform parent) => UIFactory.ClearChildren(parent);

        // ------------------------------------------------------------------ montaje

        static void EnsureEventSystem() => UIFactory.EnsureEventSystem();

        void BuildUI()
        {
            var root = UIFactory.CreateCanvas(transform);

            // Fondo: la sala de la entrevista. Pared, mesa a lo ancho de abajo (la mano queda
            // "sobre la mesa") y la entrevistadora en la columna derecha, tecleando.
            Art.Apply(UIFactory.Image(UIFactory.Rect("Background", root).Stretch(), Color.white), "wall_office", UnityEngine.UI.Image.Type.Tiled);
            var desk = UIFactory.Rect("Desk", root).Anchor(Vector2.zero, new Vector2(1, 0), 0, 0, 0, -DeskTop);
            Art.Apply(UIFactory.Image(desk, Color.white), "desk_surface");
            interviewer = InterviewerView.Create(root, InterviewerScale);
            var irt = (RectTransform)interviewer.transform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.86f, 0);
            irt.pivot = new Vector2(0.5f, 0);
            // El borde de abajo del portátil es el borde de su mesa: la alineamos con el de la mesa del fondo.
            irt.anchoredPosition = new Vector2(0, DeskTop - InterviewerView.RowsBelowDesk * InterviewerScale);

            // Barra superior: oferta · acumulado · tirada
            var top = UIFactory.Rect("TopBar", root).Anchor(new Vector2(0, 1), new Vector2(1, 1), 0, -130, 0, 0);
            Art.Apply(UIFactory.Image(top, Color.white), "panel_dark");
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(top, 20, new RectOffset(30, 30, 10, 10));
            offerText = UIFactory.Text(top, "Offer", "", 34, TextAlignmentOptions.Left);
            UIFactory.Size(offerText.rectTransform, flexWidth: 2);
            scoreText = UIFactory.Text(top, "Score", "", 40);
            UIFactory.Size(scoreText.rectTransform, flexWidth: 1);
            rollText = UIFactory.Text(top, "Roll", "", 34, TextAlignmentOptions.Right);
            UIFactory.Size(rollText.rectTransform, flexWidth: 1);

            // Barra de jokers, debajo de la barra superior
            var jokerRow = UIFactory.Rect("JokerBar", root).Anchor(new Vector2(0, 1), new Vector2(1, 1), 20, -235, 20, 142);
            jokerBar = new JokerBarView(jokerRow, this);

            // Zona de lectura: ahí se despliega el CV (el tablero va dentro del papel; se monta abajo).
            var readingZone = UIFactory.Rect("ReadingZone", root).Anchor(Vector2.zero, new Vector2(0.72f, 1), 20, 340, 10, 250);
            BuildRestOfUI(root, readingZone);
        }

        /// <summary>Tablero: tres columnas, una por sección, dentro del papel del CV.</summary>
        void BuildBoard(RectTransform board)
        {
            boardRoot = board;
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(board, 20);
            foreach (var section in CVBoard.Sections)
            {
                var column = UIFactory.Rect(Names.Of(section), board);
                // Sin forzar expansión: la cabecera se queda en su alto y los huecos reparten el resto.
                UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(column, 10, expandHeight: false);
                // Cabecera: etiqueta de papel con el icono y el nombre de la sección
                var header = UIFactory.Rect("Header", column);
                Art.Apply(UIFactory.Image(header, Color.white), "card_paper");
                var headerText = UIFactory.Text(header, "Text", Names.Of(section), 28, TextAlignmentOptions.Center, Palette.Ink);
                headerText.rectTransform.Stretch(40, 6, 8, 2);
                headerText.fontStyle = FontStyles.Bold;
                var headerIcon = Art.Icon(header, Art.SectionIcon(section), 32).rectTransform;
                headerIcon.anchorMin = headerIcon.anchorMax = new Vector2(0, 0.5f);
                headerIcon.anchoredPosition = new Vector2(30, 2);
                UIFactory.Size(header, height: 50, flexHeight: 0);
                headers[section] = header;
                // Un hueco más de los normales, para Fuente Arial 9 (oculto si no hace falta).
                for (int i = 0; i <= CVBoard.DefaultSlotsPerSection; i++)
                {
                    var slot = SlotView.Create(column, section, i, this);
                    UIFactory.Size((RectTransform)slot.transform, flexHeight: 1);
                    slots[(section, i)] = slot;
                }
            }
        }

        void BuildRestOfUI(RectTransform root, RectTransform readingZone)
        {
            // Contador fichas × mult (lo que anima ScoreAnimator)
            var scorePanel = UIFactory.Rect("ChipsTimesMult", root).Anchor(new Vector2(0.72f, 1), Vector2.one, 10, -370, 20, 250);
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(scorePanel, 8);
            chipsBox = UIFactory.Rect("ChipsBox", scorePanel);
            Art.Apply(UIFactory.Image(chipsBox, new Color32(0x3d, 0x7b, 0xd9, 0xFF)), "button");
            UIFactory.Size(chipsBox, flexWidth: 1);
            UIFactory.Text(chipsBox, "Label", "fichas", 18, TextAlignmentOptions.Top).rectTransform.Stretch(4, 0, 4, 6);
            chipsValue = UIFactory.Text(chipsBox, "Value", "0", 48, TextAlignmentOptions.Bottom);
            chipsValue.rectTransform.Stretch(6, 8, 6, 0);
            chipsValue.fontStyle = FontStyles.Bold;
            chipsValue.enableAutoSizing = true;
            chipsValue.fontSizeMin = 20;
            chipsValue.fontSizeMax = 48;
            var times = UIFactory.Text(scorePanel, "Times", "×", 48);
            UIFactory.Size(times.rectTransform, width: 40, flexWidth: 0);
            multBox = UIFactory.Rect("MultBox", scorePanel);
            Art.Apply(UIFactory.Image(multBox, new Color32(0xc8, 0x43, 0x3a, 0xFF)), "button");
            UIFactory.Size(multBox, flexWidth: 1);
            UIFactory.Text(multBox, "Label", "mult", 18, TextAlignmentOptions.Top).rectTransform.Stretch(4, 0, 4, 6);
            multValue = UIFactory.Text(multBox, "Value", "0", 48, TextAlignmentOptions.Bottom);
            multValue.rectTransform.Stretch(6, 8, 6, 0);
            multValue.fontStyle = FontStyles.Bold;
            multValue.enableAutoSizing = true;
            multValue.fontSizeMin = 20;
            multValue.fontSizeMax = 48;

            // Registro de la última puntuación
            var logPanel = UIFactory.Rect("ScoreLog", root).Anchor(new Vector2(0.72f, 0), Vector2.one, 10, 340, 20, 382);
            Art.Apply(UIFactory.Image(logPanel, Color.white), "panel_dark");
            var logTitle = UIFactory.Text(logPanel, "Title", "Última puntuación", 26, TextAlignmentOptions.Top);
            logTitle.rectTransform.Stretch(16, 0, 16, 12);
            logTitle.fontStyle = FontStyles.Bold;
            logText = UIFactory.Text(logPanel, "Log", "", 20, TextAlignmentOptions.TopLeft);
            logText.rectTransform.Stretch(16, 12, 16, 52);
            logText.overflowMode = TextOverflowModes.Truncate;
            // Ahora ese hueco es de la entrevistadora; el desglose ya se ve en los textos flotantes.
            logPanel.gameObject.SetActive(false);

            // Abajo: mano y botones
            var bottom = UIFactory.Rect("Bottom", root).Anchor(Vector2.zero, new Vector2(1, 0), 20, 20, 20, -310);
            // Bandeja del CV, a la izquierda de la mano
            var trayArea = UIFactory.Rect("CVTray", bottom);
            trayArea.anchorMin = trayArea.anchorMax = trayArea.pivot = Vector2.zero;
            trayArea.sizeDelta = new Vector2(192, 244);
            trayArea.anchoredPosition = new Vector2(0, 16);
            handArea = UIFactory.Rect("Hand", bottom).Stretch(216, 0, 380, 0);
            var handLayout = UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(handArea, 12,
                controlWidth: true, controlHeight: true, expandWidth: true, expandHeight: true);
            handLayout.childAlignment = TextAnchor.MiddleLeft;

            var controls = UIFactory.Rect("Controls", bottom).Anchor(new Vector2(1, 0), Vector2.one, -360, 0, 0, 0);
            UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(controls, 14);
            discardButton = UIFactory.Button(controls, "DiscardButton", "Descartar", Palette.Discard, Discard);
            UIFactory.Size((RectTransform)discardButton.transform, height: 80, flexHeight: 0);
            messageText = UIFactory.Text(controls, "Message", "", 22);
            UIFactory.Size(messageText.rectTransform, flexHeight: 1);
            messageText.Outlined(); // tinta oscura sobre la mesa clara

            DragLayer = UIFactory.Rect("DragLayer", root).Stretch();

            // El CV de papel: doblado en la bandeja, se abre en la zona de lectura y se le da a ella.
            paper = CVPaper.Create(root, readingZone, trayArea, (RectTransform)interviewer.transform, DragLayer);
            paper.Delivered = Send;
            paper.HoverInterviewer = () => interviewer.SetMood(InterviewerView.Mood.Happy, 0.8f);
            paper.PaperSound = pitch => sfx.Play(Sfx.Place, pitch);
            BuildBoard(paper.Board);

            // Tienda: ocupa todo menos la barra superior y la de jokers, que se ordena desde aquí.
            // Pantalla de la tanda: igual que la tienda, debajo de la barra de jokers.
            var selectRoot = UIFactory.Rect("AnteSelect", root).Stretch(0, 0, 0, 245);
            selectView = new OfferSelectView(selectRoot, PlayOffer, SkipOffer);

            var shopRoot = UIFactory.Rect("Shop", root).Stretch(0, 0, 0, 245);
            shopView = new ShopView(shopRoot, this, NextOffer);
            shopRoot.gameObject.SetActive(false);

            // Fin de oferta
            resultPanel = UIFactory.Rect("ResultPanel", root).Stretch();
            UIFactory.Image(resultPanel, new Color(0, 0, 0, 0.75f), raycast: true);
            var box = UIFactory.Rect("Box", resultPanel).Anchor(new Vector2(0.28f, 0.18f), new Vector2(0.72f, 0.82f));
            Art.Apply(UIFactory.Image(box, Color.white), "panel_dark");
            resultText = UIFactory.Text(box, "Text", "", 32);
            resultText.rectTransform.Stretch(30, 130, 30, 30);
            var buttons = UIFactory.Rect("Buttons", box).Anchor(Vector2.zero, new Vector2(1, 0), 30, 30, 30, -100);
            UIFactory.Layout<UnityEngine.UI.HorizontalLayoutGroup>(buttons, 20);
            UIFactory.Button(buttons, "MenuButton", "Menú", Palette.Neutral,
                () => UnityEngine.SceneManagement.SceneManager.LoadScene(Scenes.MainMenu));
            retryButton = UIFactory.Button(buttons, "RetryButton", "Nueva partida", Palette.Neutral, StartRun);
            nextButton = UIFactory.Button(buttons, "NextButton", "Ir a la tienda", Palette.Send, OpenShop);
            resultPanel.gameObject.SetActive(false);

            // Bloqueo durante la animación: no deja tocar nada y un clic la acelera.
            blocker = UIFactory.Rect("ScoringBlocker", root).Stretch();
            UIFactory.Image(blocker, new Color(0, 0, 0, 0), raycast: true);
            blocker.gameObject.AddComponent<ClickCatcher>().OnClick = () => animator.SpeedUp();
            blocker.gameObject.SetActive(false);

            // Textos flotantes, por encima de todo y sin bloquear clics.
            popupLayer = UIFactory.Rect("PopupLayer", root).Stretch();
        }
    }
}
