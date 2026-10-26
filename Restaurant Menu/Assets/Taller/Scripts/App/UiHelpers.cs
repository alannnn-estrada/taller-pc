using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Taller
{
    public enum Face { Title, Body, BodyBold, Mono }

    /// <summary>Small toolkit for building uGUI in code: palette, fonts, boxes, text, buttons and layout shortcuts.</summary>
    public static class UiH
    {
        public static readonly Color Navy = Hex(0x0B1424);
        public static readonly Color Panel = Hex(0x15233A);
        public static readonly Color PanelHi = Hex(0x1E3252);
        public static readonly Color Line = Hex(0x2C436B);
        public static readonly Color Teal = Hex(0x19B5A5);
        public static readonly Color Amber = Hex(0xFFB020);
        public static readonly Color Red = Hex(0xE5484D);
        public static readonly Color Green = Hex(0x30A46C);
        public static readonly Color Ink = Hex(0xF4F6F8);
        public static readonly Color Muted = Hex(0x93A6C2);
        public static readonly Color Glass = new Color(0.07f, 0.12f, 0.2f, 0.9f);

        static Font title, body, bodyBold, mono;

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static Color WithAlpha(Color c, float a) => new(c.r, c.g, c.b, a);

        public static Color ToneColor(Tone t) => t switch
        {
            Tone.Good => Green,
            Tone.Warn => Amber,
            Tone.Bad => Red,
            _ => Hex(0x4A78C2),
        };

        static Font F(Face face)
        {
            title ??= Resources.Load<Font>("Fonts/SpaceGrotesk-Bold");
            body ??= Resources.Load<Font>("Fonts/DMSans-Regular");
            bodyBold ??= Resources.Load<Font>("Fonts/DMSans-Bold");
            mono ??= Resources.Load<Font>("Fonts/JetBrainsMono-Bold");
            return face switch { Face.Title => title, Face.BodyBold => bodyBold, Face.Mono => mono, _ => body };
        }

        // ---- widgets ----

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Box(Transform parent, string name, Color color, Sprite sprite = null, float radius = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.preserveAspect = sprite.border == Vector4.zero;
                if (sprite.border != Vector4.zero)
                {
                    img.type = Image.Type.Sliced;
                    if (radius > 0) img.pixelsPerUnitMultiplier = sprite.border.x / radius;
                }
            }
            return (RectTransform)go.transform;
        }

        public static Image Icon(Transform parent, Sprite sprite, Color color, float size)
        {
            var rt = Box(parent, "Icon", color, sprite);
            var img = rt.GetComponent<Image>();
            img.preserveAspect = true;
            Le(rt.gameObject, size, size);
            return img;
        }

        public static Text Txt(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleLeft, Face face = Face.Body)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = F(face);
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Normal;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 1.08f;
            return t;
        }

        public static Button Btn(Transform parent, string name, string label, int size, Color bg, Color fg, float radius, UnityAction click, Sprite icon = null, Face face = Face.BodyBold)
        {
            var rt = Box(parent, name, bg, UiKit.Rounded, radius);
            var img = rt.GetComponent<Image>();
            img.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            if (click != null) b.onClick.AddListener(click);
            rt.gameObject.AddComponent<PressScale>();
            var row = rt;
            if (icon != null && !string.IsNullOrEmpty(label))
            {
                var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.childAlignment = TextAnchor.MiddleCenter;
                h.spacing = 14;
                h.childControlWidth = h.childControlHeight = true;
                h.childForceExpandWidth = h.childForceExpandHeight = false;
                Icon(rt, icon, fg, size * 1.25f);
                var t = Txt(rt, label, size, fg, TextAnchor.MiddleCenter, face);
                Le(t.gameObject, -1, -1, 0);
            }
            else if (icon != null)
            {
                var ic = Icon(rt, icon, fg, size);
                var irt = ic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(size, size);
                irt.anchoredPosition = Vector2.zero;
                Object.Destroy(irt.GetComponent<LayoutElement>());
            }
            else Stretch(Txt(rt, label, size, fg, TextAnchor.MiddleCenter, face).rectTransform);
            _ = row;
            return b;
        }

        public static RectTransform Pill(Transform parent, string name, Color bg, float radius = 32)
        {
            var rt = Box(parent, name, bg, UiKit.Rounded, radius);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.padding = new RectOffset(26, 26, 10, 10);
            h.spacing = 12;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return rt;
        }

        // ---- layout ----

        public static void Le(GameObject go, float w = -1, float h = -1, float flexW = -1, float flexH = -1)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = w;
            if (h >= 0) le.preferredHeight = h;
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        public static void Fill(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        public static VerticalLayoutGroup VGroup(RectTransform rt, int spacing = 0, RectOffset padding = null, TextAnchor align = TextAnchor.UpperLeft, bool expandWidth = true)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset();
            v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = expandWidth;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HGroup(RectTransform rt, int spacing = 0, RectOffset padding = null, TextAnchor align = TextAnchor.MiddleLeft, bool expandWidth = false, bool expandHeight = true)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = padding ?? new RectOffset();
            h.childAlignment = align;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = expandHeight;
            return h;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                t.GetChild(i).gameObject.SetActive(false);
                Object.Destroy(t.GetChild(i).gameObject);
            }
        }

        public static RectTransform ScrollList(Transform parent, string name, out RectTransform content, int spacing, RectOffset padding)
        {
            var scroll = Node(name, parent);
            var vp = Node("Viewport", scroll);
            Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            content = Node("Content", vp);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var hit = content.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            VGroup(content, spacing, padding);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.viewport = vp;
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 50;
            return scroll;
        }
    }

    /// <summary>Coroutines for the small animations that make the UI feel alive.</summary>
    public static class UiAnim
    {
        public static float Back(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f + 2.6f * Mathf.Pow(t - 1f, 3f) + 1.6f * Mathf.Pow(t - 1f, 2f);
        }

        public static IEnumerator Pop(RectTransform rt, float from, float seconds)
        {
            for (float e = 0; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = from + (1f - from) * Back(e / seconds);
                rt.localScale = new Vector3(k, k, 1f);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        public static IEnumerator Fade(CanvasGroup g, float to, float seconds)
        {
            float from = g.alpha;
            for (float e = 0; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (g == null) yield break;
                g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / seconds));
                yield return null;
            }
            if (g != null) g.alpha = to;
        }

        public static IEnumerator Slide(RectTransform rt, Vector2 from, Vector2 to, float seconds)
        {
            for (float e = 0; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, 1f - Mathf.Pow(1f - Mathf.Clamp01(e / seconds), 3f));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = to;
        }

        public static IEnumerator Shake(RectTransform rt, float amount, float seconds)
        {
            var origin = rt.anchoredPosition;
            for (float e = 0; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                float k = 1f - e / seconds;
                rt.anchoredPosition = origin + new Vector2(Mathf.Sin(e * 60f) * amount * k, 0);
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = origin;
        }

        public static IEnumerator Count(Text label, int from, int to, string prefix = "", string suffix = "", float seconds = 0.6f)
        {
            for (float e = 0; e < seconds; e += Time.unscaledDeltaTime)
            {
                if (label == null) yield break;
                label.text = prefix + Mathf.RoundToInt(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, e / seconds))) + suffix;
                yield return null;
            }
            if (label != null) label.text = prefix + to + suffix;
        }
    }
}
