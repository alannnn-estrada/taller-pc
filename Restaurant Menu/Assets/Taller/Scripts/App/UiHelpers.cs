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
        /// <summary>Set by the interface so every button can click and buzz without knowing about audio.</summary>
        public static System.Action<string> Sfx;
        public static System.Action Haptic;

        // Workshop palette: warm paper and ink with safety orange, in the spirit of tactile sticker-style game UIs.
        public static readonly Color Navy = Hex(0x1E1B18);   // ink: outlines, shadows and text on bright buttons
        public static Color Wall => Unlocks.Theme.wall;      // workshop wall behind the 3D scene (the player can recolour it)
        public static float TextScale => new[] { 1f, 1.15f, 1.3f }[Mathf.Clamp(PlayerPrefs.GetInt("taller.text", 0), 0, 2)];
        public static bool ColorBlind => PlayerPrefs.GetInt("taller.cb", 0) == 1;
        public static readonly Color Panel = Hex(0xF4EBD8);  // paper
        public static readonly Color PanelHi = Hex(0xE6D8B8); // folded paper
        public static readonly Color Line = Hex(0xC9BA97);   // sand: tracks and inactive dots
        public static readonly Color Accent = Hex(0xF26B1D);   // accent: safety orange
        public static readonly Color Amber = Hex(0xFFC23D);  // marker yellow
        public static Color Red => ColorBlind ? Hex(0xCC79A7) : Hex(0xD6403A);
        public static Color Green => ColorBlind ? Hex(0x0072B2) : Hex(0x3FA66A);
        public static readonly Color Blue = Hex(0x2F7FA3);
        public static readonly Color Ink = Hex(0x1E1B18);    // text on paper
        public static readonly Color Muted = Hex(0x6E6354);
        public static readonly Color Chalk = Hex(0xFFF8E8);  // text on dark or colored areas
        public static readonly Color Glass = Panel;
        public const float Stroke = 5f;

        static Font title, body, bodyBold, mono;

        public static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static Color WithAlpha(Color c, float a) => new(c.r, c.g, c.b, a);

        public static Color ToneColor(Tone t) => t switch
        {
            Tone.Good => Green,
            Tone.Warn => Amber,
            Tone.Bad => Red,
            _ => Blue,
        };

        static Font F(Face face)
        {
            title ??= Resources.Load<Font>("Fonts/BowlbyOne-Regular");
            body ??= Resources.Load<Font>("Fonts/BarlowCondensed-Medium");
            bodyBold ??= Resources.Load<Font>("Fonts/BarlowCondensed-Bold");
            mono ??= Resources.Load<Font>("Fonts/SpaceMono-Bold");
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

        /// <summary>Hard ink outline and offset shadow: the sticker look.</summary>
        public static T Sticker<T>(T target, float stroke = Stroke, float drop = 8f) where T : Component
        {
            var g = target.GetComponent<Graphic>();
            if (g == null) return target;
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = Navy;
            o.effectDistance = new Vector2(stroke, stroke);
            o.useGraphicAlpha = false;
            if (drop > 0f)
            {
                var sh = g.gameObject.AddComponent<Shadow>();
                sh.effectColor = Navy;
                sh.effectDistance = new Vector2(0f, -drop);
                sh.useGraphicAlpha = false;
            }
            return target;
        }

        public static Text Outlined(Text t, Color outline, float d = 4f, float drop = 0f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = outline;
            o.effectDistance = new Vector2(d, d);
            o.useGraphicAlpha = false;
            if (drop > 0f)
            {
                var sh = t.gameObject.AddComponent<Shadow>();
                sh.effectColor = outline;
                sh.effectDistance = new Vector2(0f, -drop);
                sh.useGraphicAlpha = false;
            }
            return t;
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
            t.fontSize = Mathf.RoundToInt(size * (face == Face.Title ? 0.92f : face == Face.Mono ? 1.0f : 1.2f * TextScale));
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
            b.onClick.AddListener(() => { Sfx?.Invoke("tap"); Haptic?.Invoke(); });
            if (click != null) b.onClick.AddListener(click);
            rt.gameObject.AddComponent<PressScale>();
            if (bg.a > 0.1f) { Sticker(img); Gloss(rt, radius); }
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

        /// <summary>A lighter top half and a darker bottom lip: makes flat buttons read as raised keys.</summary>
        public static void Gloss(RectTransform rt, float radius)
        {
            var shine = Box(rt, "Shine", new Color(1f, 1f, 1f, 0.38f), UiKit.Rounded, 5f);
            shine.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            shine.anchorMin = new Vector2(0f, 1f);
            shine.anchorMax = new Vector2(1f, 1f);
            shine.offsetMin = new Vector2(Mathf.Min(radius, 26f) + 4f, -17f);
            shine.offsetMax = new Vector2(-(Mathf.Min(radius, 26f) + 4f), -9f);
            shine.SetAsFirstSibling();
            var shade = Box(rt, "Shade", new Color(0f, 0f, 0f, 0.16f), UiKit.Rounded, 5f);
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            shade.anchorMin = new Vector2(0f, 0f);
            shade.anchorMax = new Vector2(1f, 0f);
            shade.offsetMin = new Vector2(Mathf.Min(radius, 26f) + 4f, 9f);
            shade.offsetMax = new Vector2(-(Mathf.Min(radius, 26f) + 4f), 17f);
            shade.SetAsFirstSibling();
        }

        public static RectTransform Pill(Transform parent, string name, Color bg, float radius = 32)
        {
            var rt = Box(parent, name, bg, UiKit.Rounded, radius);
            Sticker(rt.GetComponent<Image>(), 4f, 5f);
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

        /// <summary>Pins a bar to the top edge, as wide as the screen minus a margin (so narrow phones do not clip it).</summary>
        public static void TopBar(RectTransform rt, float y, float height, float margin)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(margin, y - height);
            rt.offsetMax = new Vector2(-margin, y);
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
