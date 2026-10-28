using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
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
        CanvasScaler scaler;
        RectTransform canvasRt, safe;
        float lastAspect;

        /// <summary>Taller and narrower phones keep the full 1080 width; wider screens (tablets) keep the full 1920 height.</summary>
        void FitScaler()
        {
            float aspect = UnityEngine.Screen.width / (float)Mathf.Max(1, UnityEngine.Screen.height);
            lastAspect = aspect;
            scaler.matchWidthOrHeight = aspect < 1080f / 1920f ? 0f : 1f;
        }
        readonly Dictionary<AppScreen, ScreenRoot> screens = new();
        AppScreen shown = (AppScreen)(-1);
        Rect lastSafe;

        void Start()
        {
            BuildEventSystem();
            UiH.Sfx = name => app.audio.Play(name);
            UiH.Haptic = () => Haptics.Tap(8);
            BuildCanvas();
            app.Changed += OnChanged;
            app.Toast += ShowToast;
            app.Acted += OnActed;
            app.Said += ShowBubble;
            OnChanged();
        }

        /// <summary>Rebuilds every screen (text size and colour-blind mode are applied when the interface is built).</summary>
        public void RebuildUi(System.Action then = null)
        {
            StopAllCoroutines();
            StartCoroutine(RebuildRoutine(then));
        }

        IEnumerator RebuildRoutine(System.Action then)
        {
            var old = canvasRt.gameObject;
            old.SetActive(false);
            Destroy(old);
            screens.Clear();
            shown = (AppScreen)(-1);
            yield return null;
            BuildCanvas();
            OnChanged();
            then?.Invoke();
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            FitScaler();
            canvasRt = (RectTransform)go.transform;
            safe = Node("Safe", canvasRt);
            ApplySafeArea();

            BuildHome();
            BuildLevels();
            BuildIntro();
            BuildPlay();
            BuildResult();
            BuildStats();
            BuildModalLayer();
            BuildToastLayer();
            BuildGuide();
        }

        void OnDestroy()
        {
            if (app == null) return;
            app.Changed -= OnChanged;
            app.Toast -= ShowToast;
            app.Acted -= OnActed;
            app.Said -= ShowBubble;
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
            if (!Mathf.Approximately(UnityEngine.Screen.width / (float)Mathf.Max(1, UnityEngine.Screen.height), lastAspect)) FitScaler();
            if (UnityEngine.Screen.safeArea != lastSafe) ApplySafeArea();
            UpdatePlay();
            UpdateGuide();
            UpdateLabels();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnBack();
        }

        /// <summary>Android's back button (reported as Escape): close what is on top, then go one screen back.</summary>
        void OnBack()
        {
            if (modalRoot != null && modalRoot.gameObject.activeSelf && modalGroup.blocksRaycasts) { CloseModal(); return; }
            switch (app.screen)
            {
                case AppScreen.Play: ShowPause(); break;
                case AppScreen.Intro: app.ShowLevels(); break;
                case AppScreen.Levels: app.ShowHome(); break;
                case AppScreen.Stats: app.ShowHome(); break;
                case AppScreen.Result: app.ShowLevels(); break;
            }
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
                case AppScreen.Stats: RefreshStats(); break;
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
            var tex = new Texture2D(8, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                var c = new Color(Wall.r * 0.55f, Wall.g * 0.55f, Wall.b * 0.55f, Mathf.Lerp(0.92f, 0.0f, Mathf.Pow(t, 0.7f)));
                for (int x = 0; x < 8; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return gradient = Sprite.Create(tex, new Rect(0, 0, 8, 64), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static Sprite hazard;

        /// <summary>Yellow and black diagonal warning stripes, tiled.</summary>
        static Sprite Hazard()
        {
            if (hazard != null) return hazard;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                    tex.SetPixel(x, y, ((x + y) % N) < N / 2 ? Amber : Navy);
            tex.Apply();
            return hazard = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        RectTransform HazardBar(Transform parent, float height)
        {
            var bar = Box(parent, "Hazard", Color.white, Hazard());
            var img = bar.GetComponent<Image>();
            img.type = Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = 100f / height * 0.5f;
            var top = Box(bar, "Edge", Navy);
            Fill(top, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -5), Vector2.zero);
            var bottom = Box(bar, "Edge", Navy);
            Fill(bottom, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 5));
            return bar;
        }

        Button BackButton(Transform parent, UnityEngine.Events.UnityAction click)
        {
            var b = Btn(parent, "Back", "", 40, Amber, Ink, 28, click, Icons.Back);
            Place(b.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -34), new Vector2(104, 104));
            return b;
        }

        RectTransform StarRow(Transform parent, int filled, float size)
        {
            var row = Node("Stars", parent);
            HGroup(row, 4, null, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var icon = Icon(row, i < filled ? Icons.Star : Icons.StarRing, i < filled ? Amber : Line, size);
                if (i < filled) Sticker(icon, 3f, 0f);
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
            var scrim = Node("Scrim", s.rt);
            Stretch(scrim);
            const int bands = 24;
            for (int i = 0; i < bands; i++)
            {
                float t = i / (bands - 1f);
                var band = Box(scrim, "Band", new Color(Wall.r * 0.55f, Wall.g * 0.55f, Wall.b * 0.55f, Mathf.Lerp(0.92f, 0f, Mathf.Pow(t, 0.7f))));
                band.anchorMin = new Vector2(0, 1f - (i + 1f) / bands);
                band.anchorMax = new Vector2(1, 1f - i / (float)bands);
                band.offsetMin = band.offsetMax = Vector2.zero;
            }

            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;

            var head = Node("Head", sf);
            Place(head, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(980, 700));
            VGroup(head, 0, null, TextAnchor.UpperCenter);
            var tag = Pill(head, "Tag", Amber, 22);
            tag.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(34, 34, 12, 14);
            tag.localEulerAngles = new Vector3(0, 0, -2.5f);
            Txt(tag, "TALLER DE REPARACIÓN · AR", 28, Ink, TextAnchor.MiddleCenter, Face.Mono);
            var spaceA = Node("Gap", head);
            Le(spaceA.gameObject, -1, 26);
            var t1 = Txt(head, "TALLER", 210, Chalk, TextAnchor.MiddleCenter, Face.Title);
            Outlined(t1, Navy, 9f, 14f);
            Le(t1.gameObject, -1, 220);
            t1.rectTransform.localEulerAngles = new Vector3(0, 0, 2f);
            var t2 = Txt(head, "PC", 290, Accent, TextAnchor.MiddleCenter, Face.Title);
            Outlined(t2, Navy, 10f, 16f);
            t2.raycastTarget = true;
            t2.gameObject.AddComponent<Button>().onClick.AddListener(() => app.TitleTap());
            Le(t2.gameObject, -1, 270);
            t2.rectTransform.localEulerAngles = new Vector3(0, 0, -2f);
            var sub = Txt(head, "Diagnostica y repara una compu sin miedo a romperla.", 44, Chalk, TextAnchor.UpperCenter, Face.BodyBold);
            Outlined(sub, Navy, 3.5f);
            Le(sub.gameObject, -1, 110);

            var bar = HazardBar(sf, 46);
            Fill(bar, new Vector2(0, 0), new Vector2(1, 0), new Vector2(-40, 600), new Vector2(40, 646));

            var foot = Node("Foot", sf);
            Fill(foot, new Vector2(0, 0), new Vector2(1, 0), new Vector2(56, 50), new Vector2(-56, 570));
            VGroup(foot, 26, null, TextAnchor.LowerCenter);
            var play = Btn(foot, "Play", "COMENZAR", 64, Accent, Chalk, 40, () =>
            {
                if (Metrics.ConfidenceBefore == 0 && Metrics.Records.Count == 0) ShowSurvey(true, () => app.ShowLevels());
                else app.ShowLevels();
            }, Icons.Play, Face.Title);
            Outlined(play.GetComponentInChildren<Text>(), Navy, 4f);
            Le(play.gameObject, -1, 170);
            var helpRow = Node("HelpRow", foot);
            Le(helpRow.gameObject, -1, 120);
            HGroup(helpRow, 18, null, TextAnchor.MiddleCenter, true);
            var how = Btn(helpRow, "How", "Cómo funciona", 36, Panel, Ink, 36, () => ShowTutorial(), null, Face.BodyBold);
            Le(how.gameObject, -1, -1, 1.25f);
            var book = Btn(helpRow, "Notebook", "Libreta", 36, Panel, Ink, 36, ShowNotebook, Icons.Book, Face.BodyBold);
            Le(book.gameObject, -1, -1, 1);

            var row = Node("Row", foot);
            Le(row.gameObject, -1, 116);
            HGroup(row, 18, null, TextAnchor.MiddleCenter, true);
            var stats = Btn(row, "Stats", "0 / 18", 40, Panel, Ink, 30, () => app.ShowStats(), Icons.Star, Face.Title);
            Le(stats.gameObject, -1, -1, 1.5f);
            Sticker(stats.GetComponentsInChildren<Image>().First(i => i.sprite == Icons.Star), 3f, 0f).color = Amber;
            starsChipText = stats.GetComponentInChildren<Text>();
            var settings = Btn(row, "Settings", "", 62, Panel, Ink, 30, ShowSettings, Icons.Gear);
            Le(settings.gameObject, 116, -1, 0);
            var credits = Btn(row, "Credits", "Créditos", 34, Panel, Ink, 30, ShowCredits);
            Le(credits.gameObject, -1, -1, 1);
        }

        void RefreshHome()
        {
            starsChipText.text = app.TotalStars + " / " + Levels.All.Length * 3;
        }

        // ---- LEVELS ----

        RectTransform levelList;

        void BuildLevels()
        {
            var s = NewScreen(AppScreen.Levels, canvasRt);
            var bg = Box(s.rt, "Bg", Wall);
            Stretch(bg);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BackButton(sf, () => app.ShowHome());
            var title = Txt(sf, "CASOS", 84, Chalk, TextAnchor.MiddleLeft, Face.Title);
            Outlined(title, Navy, 6f, 8f);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -22), new Vector2(700, 110));
            var sub = Txt(sf, "Cada cliente llega con un síntoma distinto.", 36, Chalk, TextAnchor.MiddleLeft, Face.BodyBold);
            Outlined(sub, Navy, 3f);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(172, -118), new Vector2(800, 54));

            var scroll = ScrollList(sf, "List", out levelList, 30, new RectOffset(36, 36, 24, 90));
            Fill(scroll, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -200));
        }

        void RefreshLevels()
        {
            Clear(levelList);
            foreach (var number in Levels.All.Select(l => l.number))
            {
                var def = app.LevelFor(number);
                bool unlocked = app.Unlocked(def.number);
                int stars = app.Stars(def.number);
                var card = Box(levelList, "Level" + def.number, unlocked ? Panel : Line, UiKit.Rounded, 36);
                var img = card.GetComponent<Image>();
                img.raycastTarget = true;
                Sticker(img, 5f, 10f);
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
                Le(card.gameObject, -1, 200);
                HGroup(card, 26, new RectOffset(26, 34, 22, 26), TextAnchor.MiddleLeft);
                card.localEulerAngles = new Vector3(0, 0, def.number % 2 == 0 ? 0.5f : -0.5f);

                var badge = Box(card, "Badge", unlocked ? Hex2(def.customerColor) : PanelHi, UiKit.Rounded, 26);
                Sticker(badge.GetComponent<Image>(), 4f, 0f);
                Le(badge.gameObject, 130, 130);
                var num = Txt(badge, def.number.ToString(), 78, unlocked ? Ink : Muted, TextAnchor.MiddleCenter, Face.Title);
                Stretch(num.rectTransform);

                var col = Node("Text", card);
                Le(col.gameObject, -1, -1, 1);
                VGroup(col, 4, null, TextAnchor.MiddleLeft);
                Txt(col, def.title, 46, unlocked ? Ink : Muted, TextAnchor.MiddleLeft, Face.Title);
                Txt(col, def.symptom, 32, Muted, TextAnchor.MiddleLeft);

                if (unlocked)
                {
                    var stack = StarRow(card, stars, 52);
                    Le(stack.gameObject, 190, -1);
                }
                else Icon(card, Icons.Lock, Muted, 60);
                if (unlocked) StartCoroutine(UiAnim.Pop(card, 0.94f, 0.3f));
            }
        }

        static Color Hex2(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Accent;

        // ---- INTRO (customer briefing, drawn as a work order) ----

        RectTransform introBody;

        void BuildIntro()
        {
            var s = NewScreen(AppScreen.Intro, canvasRt);
            var bg = Box(s.rt, "Bg", Wall);
            Stretch(bg);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BackButton(sf, () => app.ShowLevels());
            introBody = Node("Body", sf);
            Fill(introBody, Vector2.zero, Vector2.one, new Vector2(48, 0), new Vector2(-48, -170));
        }

        void RefreshIntro()
        {
            Clear(introBody);
            var l = app.level;
            var col = Node("Col", introBody);
            Stretch(col);
            VGroup(col, 30, new RectOffset(0, 0, 0, 44), TextAnchor.UpperCenter);

            var sheet = Box(col, "Order", Panel, UiKit.Rounded, 36);
            Sticker(sheet.GetComponent<Image>(), 5f, 12f);
            VGroup(sheet, 22, new RectOffset(48, 48, 46, 50));
            sheet.localEulerAngles = new Vector3(0, 0, -0.6f);
            StartCoroutine(UiAnim.Pop(sheet, 0.94f, 0.4f));

            var tape = Box(introBody, "Tape", WithAlpha(Amber, 0.92f));
            tape.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(tape, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(40, 8), new Vector2(240, 64));
            tape.localEulerAngles = new Vector3(0, 0, 3f);

            var top = Node("Top", sheet);
            Le(top.gameObject, -1, 50);
            HGroup(top, 10, null, TextAnchor.MiddleLeft);
            Le(Txt(top, "ORDEN DE TRABAJO", 26, Muted, TextAnchor.MiddleLeft, Face.Mono).gameObject, -1, -1, 1);
            Txt(top, "Nº 0" + l.number, 30, Accent, TextAnchor.MiddleRight, Face.Mono);
            var rule = Box(sheet, "Rule", Ink);
            Le(rule.gameObject, -1, 4);

            var head = Node("Head", sheet);
            Le(head.gameObject, -1, 220);
            HGroup(head, 32, null, TextAnchor.MiddleLeft);
            var avatar = Box(head, "Avatar", Hex2(l.customerColor), UiKit.Rounded, 36);
            Sticker(avatar.GetComponent<Image>(), 5f, 0f);
            Le(avatar.gameObject, 200, 200);
            avatar.localEulerAngles = new Vector3(0, 0, -3f);
            Stretch(Txt(avatar, l.customerName.Substring(0, 1), 130, Ink, TextAnchor.MiddleCenter, Face.Title).rectTransform);
            var who = Node("Who", head);
            Le(who.gameObject, -1, -1, 1);
            VGroup(who, 2, null, TextAnchor.MiddleLeft);
            Txt(who, "CLIENTE", 24, Muted, TextAnchor.MiddleLeft, Face.Mono);
            Txt(who, l.customerName, 64, Ink, TextAnchor.MiddleLeft, Face.Title);
            Txt(who, l.customerRole, 38, Muted, TextAnchor.MiddleLeft);

            var bubble = Box(sheet, "Quote", PanelHi, UiKit.Rounded, 26);
            VGroup(bubble, 0, new RectOffset(34, 34, 26, 30));
            Txt(bubble, "«" + l.customerQuote + "»", 44, Ink, TextAnchor.UpperLeft);

            var sym = Node("Symptom", sheet);
            VGroup(sym, 2);
            Txt(sym, "SÍNTOMA", 24, Accent, TextAnchor.MiddleLeft, Face.Mono);
            Txt(sym, l.symptom, 54, Ink, TextAnchor.MiddleLeft, Face.Title);

            var goal = Node("Goal", sheet);
            VGroup(goal, 2);
            Txt(goal, "TU MISIÓN", 24, Accent, TextAnchor.MiddleLeft, Face.Mono);
            Txt(goal, l.goal, 40, Muted, TextAnchor.UpperLeft);

            var rules = Node("Rules", sheet);
            Le(rules.gameObject, -1, 100);
            HGroup(rules, 14, null, TextAnchor.MiddleLeft, true);
            foreach (var (icon, text) in new[] { (Icons.Shield, "Seguridad"), (Icons.Eye, "Revisa lo simple"), (Icons.Check, "Sin forzar") })
            {
                var chip = Pill(rules, "Rule", Amber, 24);
                chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 10, 12);
                Icon(chip, icon, Ink, 38);
                Le(Txt(chip, text, 28, Ink, TextAnchor.MiddleCenter, Face.BodyBold).gameObject, -1, -1, 0);
            }

            var spacer = Node("Spacer", col);
            Le(spacer.gameObject, -1, -1, 0, 1);
            var go = Btn(col, "Start", "EMPEZAR CASO", 52, Accent, Chalk, 40, () => app.StartPlay(), Icons.Play, Face.Title);
            Outlined(go.GetComponentInChildren<Text>(), Navy, 3.5f);
            Le(go.gameObject, -1, 160);
        }
    }
}
