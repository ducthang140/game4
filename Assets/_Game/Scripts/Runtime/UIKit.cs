using UnityEngine;
using UnityEngine.UI;

namespace GridPuzzle
{
    /// <summary>Tiny helpers for building uGUI hierarchies from code.</summary>
    public static class UIKit
    {
        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Image(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 pos = default, Vector2? anchor = null)
        {
            var rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Text Text(string name, Transform parent, string text, int size, Color color, Vector2 rectSize, Vector2 pos = default, Vector2? anchor = null, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            var rt = Rect(name, parent, anchor ?? new Vector2(0.5f, 0.5f), pos, rectSize);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        public static Button Button(string name, Transform parent, Vector2 size, Vector2 pos, Vector2 anchor, Color color, System.Action onClick)
        {
            var img = Image(name, parent, SpriteFactory.Panel, color, size, pos, anchor);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
            cb.pressedColor = new Color(1.6f, 1.6f, 1.6f);
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            b.onClick.AddListener(() => onClick());
            return b;
        }
    }
}
