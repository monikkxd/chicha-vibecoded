using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Palatro.Game.UI
{
    /// <summary>
    /// Menú principal: logo, hoja con Jugar / Opciones / Salir y el panel de opciones
    /// en un post-it. Monta su UI desde código, igual que OfferScreen.
    /// </summary>
    public sealed class MainMenuScreen : MonoBehaviour
    {
        const float LogoScale = Art.Px; // píxeles de pantalla por píxel del logo (sobre 1920x1080)

        Sfx sfx;
        RectTransform root, logo, optionsPanel;
        InterviewerView interviewer;
        TextMeshProUGUI volumeLabel;

        void Awake()
        {
            UIFactory.EnsureEventSystem();
            sfx = new Sfx(gameObject);
            root = UIFactory.CreateCanvas(transform);
            BuildBackground();
            BuildLogo();
            BuildMenu();
            BuildOptions();
        }

        IEnumerator Start()
        {
            // Pequeña entrada: el logo rebota y suena el sello.
            yield return null;
            sfx.Play(Sfx.Place, 0.8f);
            yield return Juice.Punch(logo, 0.12f, 0.35f);
        }

        void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && optionsPanel.gameObject.activeSelf)
                ShowOptions(false);
        }

        // ------------------------------------------------------------------ acciones

        void Play()
        {
            sfx.Play(Sfx.Money);
            SceneManager.LoadScene(Scenes.Game);
        }

        void ShowOptions(bool show)
        {
            sfx.Play(Sfx.Click, show ? 1.1f : 0.9f);
            if (show) interviewer.SetMood(InterviewerView.Mood.Surprised, 0.8f);
            optionsPanel.gameObject.SetActive(show);
            if (show) StartCoroutine(Juice.Punch(optionsPanel.GetChild(0), 0.06f, 0.2f));
        }

        void Quit()
        {
            sfx.Play(Sfx.Click, 0.7f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ montaje

        /// <summary>
        /// La sala de la entrevista: pared, mesa abajo y la entrevistadora a la derecha,
        /// tecleando mientras esperas en el menú.
        /// </summary>
        void BuildBackground()
        {
            const float deskTop = 260f, scale = Art.Px;
            Art.Apply(UIFactory.Image(UIFactory.Rect("Background", root).Stretch(), Color.white), "wall_office",
                UnityEngine.UI.Image.Type.Tiled);
            var desk = UIFactory.Rect("Desk", root).Anchor(Vector2.zero, new Vector2(1, 0), 0, 0, 0, -deskTop);
            Art.Apply(UIFactory.Image(desk, Color.white), "desk_surface");

            interviewer = InterviewerView.Create(root, scale);
            var rt = (RectTransform)interviewer.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.72f, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, deskTop - InterviewerView.RowsBelowDesk * scale); // su mesa, alineada con la del fondo
        }

        /// <summary>Fichas clavadas en el corcho, una taza y el sello de CONTRATADO.</summary>
        void BuildDecorations()
        {
            var deco = UIFactory.Rect("Decorations", root).Stretch();
            PinnedNote(deco, new Vector2(1180, 640), -7, Palatro.Core.Sector.Technology, "Máster en\nTecnología");
            PinnedNote(deco, new Vector2(1480, 700), 5, Palatro.Core.Sector.Creativity, "Photoshop\nexperto");
            PinnedNote(deco, new Vector2(1300, 330), 3, Palatro.Core.Sector.Sales, "8 años en\nVentas");
            PinnedNote(deco, new Vector2(1620, 380), -4, Palatro.Core.Sector.Operations, "Carné de\ncarretillero");

            var stamp = PixelImage(deco, "stamp_hired", Art.Px);
            stamp.anchoredPosition = new Vector2(1430, 520);
            stamp.localRotation = Quaternion.Euler(0, 0, 12);

            var mug = PixelImage(deco, "deco_mug", Art.Px);
            mug.anchoredPosition = new Vector2(1760, 140);
        }

        void PinnedNote(RectTransform parent, Vector2 position, float angle, Palatro.Core.Sector sector, string text)
        {
            var note = UIFactory.Rect("Note", parent);
            note.anchorMin = note.anchorMax = Vector2.zero;
            note.sizeDelta = new Vector2(220, 260);
            note.anchoredPosition = position;
            note.localRotation = Quaternion.Euler(0, 0, angle);
            Art.Apply(UIFactory.Image(note, Color.white), "card_paper");

            var band = UIFactory.Rect("Band", note).Anchor(new Vector2(0, 1), new Vector2(1, 1), 8, -96, 12, 30);
            Art.Apply(UIFactory.Image(band, Palette.For(sector)), "band");
            Art.Icon(band, Art.SectorIcon(sector), 64);

            UIFactory.Text(note, "Text", text, 26, TextAlignmentOptions.Center, Palette.Ink)
                .rectTransform.Stretch(14, 30, 18, 104);

            var pin = Art.Icon(note, "pin", 48).rectTransform;
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 1);
            pin.anchoredPosition = new Vector2(0, -6);
        }

        void BuildLogo()
        {
            logo = PixelImage(root, "logo_palatro", LogoScale);
            logo.anchorMin = logo.anchorMax = new Vector2(0, 1);
            logo.pivot = new Vector2(0, 1);
            logo.anchoredPosition = new Vector2(110, -90);

            var subtitle = UIFactory.Text(root, "Subtitle", "El roguelike de currículums", 36, TextAlignmentOptions.Left).Outlined();
            subtitle.rectTransform.anchorMin = subtitle.rectTransform.anchorMax = new Vector2(0, 1);
            subtitle.rectTransform.pivot = new Vector2(0, 1);
            subtitle.rectTransform.sizeDelta = new Vector2(800, 50);
            subtitle.rectTransform.anchoredPosition = new Vector2(120, -90 - logo.sizeDelta.y - 10);

            var footer = UIFactory.Text(root, "Version", "v0.1 · prototipo", 22, TextAlignmentOptions.BottomLeft).Outlined(0.2f);
            footer.rectTransform.Anchor(Vector2.zero, new Vector2(0.5f, 0), 30, 20, 0, -60);
        }

        /// <summary>La hoja de papel con los tres botones.</summary>
        void BuildMenu()
        {
            var sheet = UIFactory.Rect("MenuSheet", root);
            sheet.anchorMin = sheet.anchorMax = new Vector2(0, 0);
            sheet.pivot = new Vector2(0, 0);
            sheet.sizeDelta = new Vector2(560, 470);
            sheet.anchoredPosition = new Vector2(140, 120);
            Art.Apply(UIFactory.Image(sheet, Color.white), "card_paper");
            var pin = Art.Icon(sheet, "pin", 48).rectTransform;
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 1);
            pin.anchoredPosition = new Vector2(0, -8);

            var list = UIFactory.Rect("Buttons", sheet).Stretch(44, 44, 48, 60);
            UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(list, 22);

            MenuButton(list, "PlayButton", "Jugar", "icon_play", Palette.Send, Play);
            MenuButton(list, "OptionsButton", "Opciones", "icon_options", Palette.Neutral, () => ShowOptions(true));
            MenuButton(list, "QuitButton", "Salir", "icon_exit", Palette.Discard, Quit);
        }

        void MenuButton(RectTransform parent, string name, string label, string icon, Color color,
                        UnityEngine.Events.UnityAction action)
        {
            var button = UIFactory.Button(parent, name, label, color, action, 44);
            var rt = (RectTransform)button.transform;
            button.GetComponentInChildren<TextMeshProUGUI>().rectTransform.Stretch(96, 16, 16, 6);
            var iconImage = Art.Icon(rt, icon, 64).rectTransform;
            iconImage.anchorMin = iconImage.anchorMax = new Vector2(0, 0.5f);
            iconImage.anchoredPosition = new Vector2(60, 4);
            button.gameObject.AddComponent<HoverPunch>();
        }

        /// <summary>Panel de opciones en un post-it, sobre un velo oscuro.</summary>
        void BuildOptions()
        {
            optionsPanel = UIFactory.Rect("Options", root).Stretch();
            UIFactory.Image(optionsPanel, new Color(0, 0, 0, 0.6f), raycast: true);

            var note = UIFactory.Rect("Postit", optionsPanel);
            note.sizeDelta = new Vector2(760, 600);
            note.localRotation = Quaternion.Euler(0, 0, -1.5f);
            Art.Apply(UIFactory.Image(note, Color.white), "postit");

            var title = UIFactory.Text(note, "Title", "Opciones", 52, TextAlignmentOptions.Top, Palette.Ink);
            title.fontStyle = FontStyles.Bold;
            title.rectTransform.Stretch(40, 0, 40, 40);

            var rows = UIFactory.Rect("Rows", note).Stretch(70, 150, 70, 130);
            UIFactory.Layout<UnityEngine.UI.VerticalLayoutGroup>(rows, 26);

            // Volumen
            var volumeRow = UIFactory.Rect("Volume", rows);
            volumeLabel = UIFactory.Text(volumeRow, "Label", "", 32, TextAlignmentOptions.Left, Palette.Ink);
            volumeLabel.rectTransform.Anchor(Vector2.zero, new Vector2(0.45f, 1));
            var slider = BuildSlider(volumeRow);
            ((RectTransform)slider.transform).Anchor(new Vector2(0.45f, 0), Vector2.one, 10, 18, 10, 18);
            slider.value = Settings.Volume;
            slider.onValueChanged.AddListener(v => { Settings.Volume = v; UpdateVolumeLabel(); });
            UpdateVolumeLabel();

            Checkbox(rows, "Pantalla completa", Settings.Fullscreen, v => Settings.Fullscreen = v);
            Checkbox(rows, "Animación de puntuación rápida", Settings.FastScoring, v => Settings.FastScoring = v);

            var back = UIFactory.Button(note, "BackButton", "Volver", Palette.Neutral, () => ShowOptions(false), 34);
            ((RectTransform)back.transform).Anchor(new Vector2(0.3f, 0), new Vector2(0.7f, 0), 0, 34, 0, -120);

            optionsPanel.gameObject.SetActive(false);
        }

        void UpdateVolumeLabel() => volumeLabel.text = $"Volumen  <b>{Mathf.RoundToInt(Settings.Volume * 100)} %</b>";

        /// <summary>Deslizador con riel oscuro, relleno rojo y una chincheta como tirador.</summary>
        UnityEngine.UI.Slider BuildSlider(RectTransform parent)
        {
            var rt = UIFactory.Rect("Slider", parent);
            var slider = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();

            var track = UIFactory.Rect("Track", rt).Stretch(0, 8, 0, 8);
            Art.Apply(UIFactory.Image(track, Color.white, raycast: true), "slider_track");

            var fillArea = UIFactory.Rect("FillArea", rt).Stretch(10, 16, 10, 16);
            var fill = UIFactory.Rect("Fill", fillArea).Stretch();
            UIFactory.Image(fill, new Color32(0xc8, 0x43, 0x3a, 0xff));

            var handleArea = UIFactory.Rect("HandleArea", rt).Stretch(20, 0, 20, 0);
            var handle = UIFactory.Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(48, 20);
            var handleImage = UIFactory.Image(handle, Color.white, raycast: true);
            handleImage.sprite = Art.Get("pin");
            handleImage.preserveAspect = true;

            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handleImage;
            slider.minValue = 0;
            slider.maxValue = 1;
            return slider;
        }

        /// <summary>Casilla de formulario: vacía o tachada con una X roja.</summary>
        void Checkbox(RectTransform parent, string label, bool value, System.Action<bool> onChanged)
        {
            var row = UIFactory.Rect(label, parent);
            var toggle = row.gameObject.AddComponent<UnityEngine.UI.Toggle>();

            var box = UIFactory.Rect("Box", row);
            box.anchorMin = box.anchorMax = new Vector2(0, 0.5f);
            box.pivot = new Vector2(0, 0.5f);
            box.sizeDelta = new Vector2(48, 48);
            var boxImage = UIFactory.Image(box, Color.white, raycast: true);
            boxImage.sprite = Art.Get("checkbox_off");
            var check = UIFactory.Image(UIFactory.Rect("Check", box).Stretch(), Color.white);
            check.sprite = Art.Get("checkbox_on");

            var text = UIFactory.Text(row, "Label", label, 32, TextAlignmentOptions.Left, Palette.Ink);
            text.rectTransform.Stretch(80, 0, 0, 0);
            text.raycastTarget = true; // clic en el texto también marca la casilla

            toggle.targetGraphic = boxImage;
            toggle.graphic = check;
            toggle.isOn = value;
            toggle.onValueChanged.AddListener(v =>
            {
                sfx.Play(Sfx.Click, v ? 1.2f : 0.9f);
                onChanged(v);
            });
        }

        /// <summary>Imagen de pixel art a un tamaño entero (escala × píxeles del sprite).</summary>
        static RectTransform PixelImage(RectTransform parent, string name, float scale)
        {
            var image = Art.Icon(parent, name, 0);
            var sprite = image.sprite;
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            if (sprite != null) rt.sizeDelta = sprite.rect.size * scale;
            return rt;
        }
    }

    /// <summary>Los botones del menú crecen un poco al pasar el ratón.</summary>
    public sealed class HoverPunch : MonoBehaviour,
        UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData) => transform.localScale = Vector3.one * 1.05f;
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData) => transform.localScale = Vector3.one;
    }
}
