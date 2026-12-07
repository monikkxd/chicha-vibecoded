using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>Atajos para montar la UI fea del prototipo desde código.</summary>
    public static class UIFactory
    {
        /// <summary>
        /// Canvas a pantalla completa con escala entera (pixel perfect). Devuelve el "marco":
        /// un rect fijo de 1920x1080 unidades (480x270 píxeles de arte) centrado en pantalla;
        /// lo que sobra alrededor se rellena con la pared de la oficina.
        /// </summary>
        public static RectTransform CreateCanvas(Transform parent)
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<PixelPerfectScaler>();
            var canvasRt = (RectTransform)canvasGo.transform;

            var bars = Image(Rect("Letterbox", canvasRt).Stretch(), Color.white);
            Art.Apply(bars, "wall_office", UnityEngine.UI.Image.Type.Tiled);

            var frame = Rect("Frame", canvasRt);
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.sizeDelta = new Vector2(1920, 1080);
            frame.anchoredPosition = Vector2.zero;
            frame.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            return frame;
        }

        /// <summary>Crea el EventSystem (con el Input System nuevo) si la escena no tiene.</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        /// <summary>Texto en tinta oscura, para que se lea sobre la pared de la oficina.</summary>
        public static TextMeshProUGUI Outlined(this TextMeshProUGUI text, float width = 0.2f)
        {
            text.fontStyle |= FontStyles.Bold;
            text.color = Palette.Ink;
            return text;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Estira el rect al padre con márgenes (izq, abajo, der, arriba).</summary>
        public static RectTransform Stretch(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Anclas en fracciones del padre más márgenes en píxeles.</summary>
        public static RectTransform Anchor(this RectTransform rt, Vector2 min, Vector2 max,
                                           float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static UnityEngine.UI.Image Image(RectTransform rt, Color color, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Text(RectTransform parent, string name, string text, float size,
                                           TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            var rt = Rect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color ?? Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.gameObject.AddComponent<PixelText>();
            return tmp;
        }

        /// <summary>Desactiva y destruye los hijos. Desactivar primero hace que el layout los ignore ya.</summary>
        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }

        public static UnityEngine.UI.Button Button(RectTransform parent, string name, string label, Color color,
                                                   UnityEngine.Events.UnityAction onClick, float fontSize = 30)
        {
            var rt = Rect(name, parent);
            var img = Art.Apply(Image(rt, color, raycast: true), "button");
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);
            var text = Text(rt, "Label", label, fontSize);
            text.rectTransform.Stretch(8, 14, 8, 4); // el labio inferior del botón no lleva texto
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        public static void SetLabel(this UnityEngine.UI.Button button, string label) =>
            button.GetComponentInChildren<TextMeshProUGUI>().text = label;

        public static T Layout<T>(RectTransform rt, float spacing, RectOffset padding = null,
                                  bool controlWidth = true, bool controlHeight = true,
                                  bool expandWidth = true, bool expandHeight = true)
            where T : UnityEngine.UI.HorizontalOrVerticalLayoutGroup
        {
            var group = rt.gameObject.AddComponent<T>();
            group.spacing = spacing;
            group.padding = padding ?? new RectOffset();
            group.childControlWidth = controlWidth;
            group.childControlHeight = controlHeight;
            group.childForceExpandWidth = expandWidth;
            group.childForceExpandHeight = expandHeight;
            group.childAlignment = TextAnchor.MiddleCenter;
            return group;
        }

        public static UnityEngine.UI.LayoutElement Size(RectTransform rt, float width = -1, float height = -1,
                                                        float flexWidth = -1, float flexHeight = -1)
        {
            if (!rt.TryGetComponent<UnityEngine.UI.LayoutElement>(out var le))
                le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = height;
            le.flexibleWidth = flexWidth;
            le.flexibleHeight = flexHeight;
            return le;
        }
    }
}
