using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    /// <summary>The whole interface, built in code: home, case list, briefing, in-game HUD, modals and results.</summary>
    public partial class TallerUi : MonoBehaviour
    {
        public TallerApp app;

        class ScreenRoot
        {
            public RectTransform rt;
            public CanvasGroup group;
            public Coroutine run;
        }

        Canvas canvas;
        RectTransform canvasRt, safe;
        readonly Dictionary<AppScreen, ScreenRoot> screens = new();
        AppScreen shown = (AppScreen)(-1);
        Rect lastSafe;

        void Start()
        {
            BuildEventSystem();
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRt = (RectTransform)go.transform;
            safe = Node("Safe", canvasRt);
            ApplySafeArea();

            BuildHome();
            BuildLevels();
            BuildIntro();
            BuildPlay();
            BuildResult();
            BuildModalLayer();
            BuildToastLayer();

            app.Changed += OnChanged;
            app.Toast += ShowToast;
            app.Acted += OnActed;
            OnChanged();
        }

        void OnDestroy()
        {
            if (app == null) return;
            app.Changed -= OnChanged;
            app.Toast -= ShowToast;
            app.Acted -= OnActed;
        }

        static void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        void ApplySafeArea()
        {
            lastSafe = UnityEngine.Screen.safeArea;
            var min = lastSafe.position;
            var max = lastSafe.position + lastSafe.size;
            safe.anchorMin = new Vector2(min.x / UnityEngine.Screen.width, min.y / UnityEngine.Screen.height);
            safe.anchorMax = new Vector2(max.x / UnityEngine.Screen.width, max.y / UnityEngine.Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        float BottomInset() => UnityEngine.Screen.safeArea.yMin / Mathf.Max(canvas.scaleFactor, 0.01f);

        void Update()
        {
            if (UnityEngine.Screen.safeArea != lastSafe) ApplySafeArea();
            UpdatePlay();
        }

        // ---- screen switching ----

        ScreenRoot NewScreen(AppScreen id, Transform parent)
        {
            var rt = Node(id.ToString(), parent);
            Stretch(rt);
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            rt.gameObject.SetActive(false);
            var s = new ScreenRoot { rt = rt, group = g };
            screens[id] = s;
            return s;
        }

        void OnChanged()
        {
            if (app.screen != shown) SwitchTo(app.screen);
            switch (app.screen)
            {
                case AppScreen.Home: RefreshHome(); break;
                case AppScreen.Play: RefreshPlay(); break;
            }
        }

        void SwitchTo(AppScreen next)
        {
            var previous = shown;
            shown = next;
            switch (next)
            {
                case AppScreen.Levels: RefreshLevels(); break;
                case AppScreen.Intro: RefreshIntro(); break;
                case AppScreen.Result: RefreshResult(); break;
                case AppScreen.Play: EnterPlay(); break;
            }
            foreach (var kv in screens)
            {
                var s = kv.Value;
                if (s.run != null) StopCoroutine(s.run);
                bool on = kv.Key == next;
                s.run = StartCoroutine(on ? ShowScreen(s) : HideScreen(s));
            }
            CloseModal();
            _ = previous;
        }

        IEnumerator ShowScreen(ScreenRoot s)
        {
            s.rt.gameObject.SetActive(true);
            s.group.blocksRaycasts = true;
            s.rt.localScale = Vector3.one;
            yield return UiAnim.Fade(s.group, 1f, 0.28f);
        }

        IEnumerator HideScreen(ScreenRoot s)
        {
            s.group.blocksRaycasts = false;
            yield return UiAnim.Fade(s.group, 0f, 0.18f);
            if (s.group.alpha <= 0.01f) s.rt.gameObject.SetActive(false);
        }

        // ---- shared pieces ----

        static Sprite gradient;

        static Sprite Gradient()
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                tex.SetPixel(0, y, new Color(Navy.r, Navy.g, Navy.b, Mathf.Lerp(0.97f, 0.28f, Mathf.Pow(t, 0.8f))));
            }
            tex.Apply();
            return gradient = Sprite.Create(tex, new Rect(0, 0, 1, 64), new Vector2(0.5f, 0.5f), 100f);
        }

        Button BackButton(Transform parent, UnityEngine.Events.UnityAction click)
        {
            var b = Btn(parent, "Back", "", 40, Panel, Ink, 48, click, Icons.Back);
            Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -28), new Vector2(96, 96));
            return b;
        }

        RectTransform StarRow(Transform parent, int filled, float size)
        {
            var row = Node("Stars", parent);
            HGroup(row, 6, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var icon = Icon(row, i < filled ? Icons.Star : Icons.StarRing, i < filled ? Amber : Muted, size);
                icon.name = "Star" + i;
            }
            return row;
        }

        // ---- HOME ----

        Text starsChipText;
        Image soundIcon;

        void BuildHome()
        {
            var s = NewScreen(AppScreen.Home, canvasRt);
            var scrim = Box(s.rt, "Scrim", Color.white, Gradient());
            scrim.GetComponent<Image>().type = Image.Type.Simple;
            scrim.GetComponent<Image>().raycastTarget = false;
            Stretch(scrim);

            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;

            var head = Node("Head", sf);
            Place(head, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(960, 560));
            VGroup(head, 14, null, TextAnchor.UpperCenter);
            Txt(head, "AR · TALLER DE REPARACIÓN", 30, Teal, TextAnchor.MiddleCenter, Face.Mono);
            Txt(head, "Taller PC", 168, Ink, TextAnchor.MiddleCenter, Face.Title);
            var sub = Txt(head, "Diagnostica y repara una computadora sin riesgo de romperla. Pierde el miedo a abrirla.", 40, Muted, TextAnchor.UpperCenter);
            Le(sub.gameObject, -1, 130);

            var foot = Node("Foot", sf);
            Fill(foot, new Vector2(0, 0), new Vector2(1, 0), new Vector2(56, 60), new Vector2(-56, 560));
            VGroup(foot, 22, null, TextAnchor.LowerCenter);
            var play = Btn(foot, "Play", "Jugar", 56, Teal, Navy, 56, () => app.ShowLevels(), Icons.Play, Face.Title);
            Le(play.gameObject, -1, 150);
            var how = Btn(foot, "How", "Cómo se juega", 40, Panel, Ink, 52, () => ShowTutorial(), null, Face.BodyBold);
            Le(how.gameObject, -1, 118);

            var row = Node("Row", foot);
            Le(row.gameObject, -1, 100);
            HGroup(row, 18, null, TextAnchor.MiddleCenter);
            var chip = Pill(row, "Stars", Panel);
            Icon(chip, Icons.Star, Amber, 40);
            starsChipText = Txt(chip, "0 / 18", 34, Ink, TextAnchor.MiddleCenter, Face.Mono);
            var snd = Btn(row, "Sound", "", 40, Panel, Ink, 50, () => app.ToggleSound(), Icons.Sound);
            Le(snd.gameObject, 100, 100);
            soundIcon = snd.GetComponentsInChildren<Image>().Last();
            Txt(foot, "Proyecto escolar · Unity + Vuforia", 26, Muted, TextAnchor.MiddleCenter);
        }

        void RefreshHome()
        {
            starsChipText.text = app.TotalStars + " / " + Levels.All.Length * 3;
            soundIcon.sprite = app.audio.enabledSounds ? Icons.Sound : Icons.Mute;
        }

        // ---- LEVELS ----

        RectTransform levelList;

        void BuildLevels()
        {
            var s = NewScreen(AppScreen.Levels, canvasRt);
            var bg = Box(s.rt, "Bg", Navy);
            Stretch(bg);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BackButton(sf, () => app.ShowHome());
            var title = Txt(sf, "Casos del taller", 64, Ink, TextAnchor.MiddleLeft, Face.Title);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -24), new Vector2(700, 104));
            var sub = Txt(sf, "Cada cliente llega con un síntoma distinto.", 30, Muted, TextAnchor.MiddleLeft);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -108), new Vector2(800, 50));

            var scroll = ScrollList(sf, "List", out levelList, 26, new RectOffset(32, 32, 20, 80));
            Fill(scroll, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -190));
        }

        void RefreshLevels()
        {
            Clear(levelList);
            foreach (var level in Levels.All)
            {
                var def = level;
                bool unlocked = app.Unlocked(def.number);
                int stars = app.Stars(def.number);
                var card = Box(levelList, "Level" + def.number, unlocked ? PanelHi : Panel, UiKit.Rounded, 44);
                var img = card.GetComponent<Image>();
                img.raycastTarget = true;
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                button.transition = Selectable.Transition.None;
                card.gameObject.AddComponent<PressScale>();
                button.onClick.AddListener(() =>
                {
                    if (unlocked) app.OpenIntro(def.number);
                    else
                    {
                        StartCoroutine(UiAnim.Shake(card, 16f, 0.35f));
                        ShowToast("Resuelve el caso " + (def.number - 1) + " para desbloquear este.", Tone.Info);
                    }
                });
                Le(card.gameObject, -1, 210);
                HGroup(card, 28, new RectOffset(28, 32, 20, 20), TextAnchor.MiddleLeft);

                var badge = Box(card, "Badge", unlocked ? Hex2(def.customerColor) : Line, UiKit.Circle);
                Le(badge.gameObject, 130, 130);
                var num = Txt(badge, def.number.ToString(), 64, Navy, TextAnchor.MiddleCenter, Face.Title);
                Stretch(num.rectTransform);

                var col = Node("Text", card);
                Le(col.gameObject, -1, -1, 1);
                VGroup(col, 6, null, TextAnchor.MiddleLeft);
                Txt(col, def.title, 46, unlocked ? Ink : Muted, TextAnchor.MiddleLeft, Face.Title);
                Txt(col, def.symptom, 30, Muted, TextAnchor.MiddleLeft);

                if (unlocked)
                {
                    var stack = StarRow(card, stars, 46);
                    Le(stack.gameObject, 190, -1);
                }
                else
                {
                    var lockIcon = Icon(card, Icons.Lock, Muted, 56);
                    _ = lockIcon;
                }
                if (unlocked) StartCoroutine(UiAnim.Pop(card, 0.94f, 0.3f));
            }
        }

        static Color Hex2(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Teal;

        // ---- INTRO (customer briefing) ----

        RectTransform introBody;

        void BuildIntro()
        {
            var s = NewScreen(AppScreen.Intro, canvasRt);
            var bg = Box(s.rt, "Bg", Navy);
            Stretch(bg);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BackButton(sf, () => app.ShowLevels());
            introBody = Node("Body", sf);
            Fill(introBody, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-48, -150));
        }

        void RefreshIntro()
        {
            Clear(introBody);
            var l = app.level;
            var col = Node("Col", introBody);
            Stretch(col);
            VGroup(col, 26, new RectOffset(0, 0, 0, 40), TextAnchor.UpperCenter);

            var head = Node("Head", col);
            Le(head.gameObject, -1, 250);
            HGroup(head, 32, null, TextAnchor.MiddleLeft);
            var avatar = Box(head, "Avatar", Hex2(l.customerColor), UiKit.Circle);
            Le(avatar.gameObject, 220, 220);
            Stretch(Txt(avatar, l.customerName.Substring(0, 1), 120, Navy, TextAnchor.MiddleCenter, Face.Title).rectTransform);
            var who = Node("Who", head);
            Le(who.gameObject, -1, -1, 1);
            VGroup(who, 6, null, TextAnchor.MiddleLeft);
            Txt(who, "CASO " + l.number + " DE " + Levels.All.Length, 28, Teal, TextAnchor.MiddleLeft, Face.Mono);
            Txt(who, l.customerName, 66, Ink, TextAnchor.MiddleLeft, Face.Title);
            Txt(who, l.customerRole, 34, Muted, TextAnchor.MiddleLeft);

            var bubble = Box(col, "Bubble", PanelHi, UiKit.Rounded, 52);
            VGroup(bubble, 0, new RectOffset(44, 44, 36, 40));
            Txt(bubble, "«" + l.customerQuote + "»", 42, Ink, TextAnchor.UpperLeft);
            StartCoroutine(UiAnim.Pop(bubble, 0.92f, 0.4f));

            var sym = Box(col, "Symptom", Color.clear);
            VGroup(sym, 8);
            Txt(sym, "SÍNTOMA", 26, Amber, TextAnchor.MiddleLeft, Face.Mono);
            Txt(sym, l.symptom, 48, Ink, TextAnchor.MiddleLeft, Face.Title);

            var goal = Box(col, "Goal", Color.clear);
            VGroup(goal, 8);
            Txt(goal, "TU MISIÓN", 26, Teal, TextAnchor.MiddleLeft, Face.Mono);
            Txt(goal, l.goal, 36, Muted, TextAnchor.UpperLeft);

            var rules = Node("Rules", col);
            Le(rules.gameObject, -1, 90);
            HGroup(rules, 14, null, TextAnchor.MiddleLeft, true);
            foreach (var (icon, text) in new[] { (Icons.Shield, "Seguridad primero"), (Icons.Eye, "Revisa lo simple"), (Icons.Check, "Sin forzar") })
            {
                var chip = Pill(rules, "Rule", Panel);
                chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 10, 10);
                Icon(chip, icon, Teal, 36);
                Le(Txt(chip, text, 26, Ink, TextAnchor.MiddleCenter, Face.BodyBold).gameObject, -1, -1, 0);
            }

            var spacer = Node("Spacer", col);
            Le(spacer.gameObject, -1, -1, 0, 1);
            var go = Btn(col, "Start", "Empezar caso", 54, Teal, Navy, 56, () => app.StartPlay(), Icons.Play, Face.Title);
            Le(go.gameObject, -1, 150);
        }
    }
}
