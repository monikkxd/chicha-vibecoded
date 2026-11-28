using TMPro;
using UnityEngine;

namespace Palatro.Game.UI
{
    /// <summary>Atajos para montar la UI fea del prototipo desde código.</summary>
    public static class UIFactory
    {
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
            var img = Image(rt, color, raycast: true);
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.onClick.AddListener(onClick);
            var text = Text(rt, "Label", label, fontSize);
            text.rectTransform.Stretch(8, 4, 8, 4);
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
