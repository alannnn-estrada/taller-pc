using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    public partial class TallerUi
    {
        RectTransform modalRoot, modalCard;
        CanvasGroup modalGroup;
        Coroutine modalRun;
        bool modalClosable = true;

        void BuildModalLayer()
        {
            modalRoot = Box(canvasRt, "Modal", new Color(0.02f, 0.04f, 0.09f, 0.72f));
            modalRoot.GetComponent<Image>().raycastTarget = true;
            Stretch(modalRoot);
            var dim = modalRoot.gameObject.AddComponent<Button>();
            dim.targetGraphic = modalRoot.GetComponent<Image>();
            dim.transition = Selectable.Transition.None;
            dim.onClick.AddListener(() => { if (modalClosable) CloseModal(); });
            modalGroup = modalRoot.gameObject.AddComponent<CanvasGroup>();
            modalGroup.alpha = 0f;
            modalGroup.blocksRaycasts = false;

            modalCard = Box(modalRoot, "Card", Panel, UiKit.Rounded, 36);
            Sticker(modalCard.GetComponent<Image>(), 5f, 12f);
            modalCard.GetComponent<Image>().raycastTarget = true;
            modalCard.anchorMin = modalCard.anchorMax = new Vector2(0.5f, 0.5f);
            modalCard.pivot = new Vector2(0.5f, 0.5f);
            modalCard.sizeDelta = new Vector2(920, 0);
            VGroup(modalCard, 24, new RectOffset(52, 52, 48, 48));
            modalCard.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var swallow = modalCard.gameObject.AddComponent<Button>();
            swallow.targetGraphic = modalCard.GetComponent<Image>();
            swallow.transition = Selectable.Transition.None;
            modalRoot.gameObject.SetActive(false);
        }

        public void ShowModal(Action<RectTransform> fill, bool closable = true)
        {
            Clear(modalCard);
            modalClosable = closable;
            modalCard.GetComponent<Image>().color = Panel;
            var layout = modalCard.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(52, 52, 48, 48);
            layout.spacing = 24;
            fill(modalCard);
            modalRoot.gameObject.SetActive(true);
            modalGroup.blocksRaycasts = true;
            if (modalRun != null) StopCoroutine(modalRun);
            modalRun = StartCoroutine(ModalIn());
        }

        IEnumerator ModalIn()
        {
            app.audio.Play("whoosh");
            StartCoroutine(UiAnim.Pop(modalCard, 0.9f, 0.35f));
            yield return UiAnim.Fade(modalGroup, 1f, 0.2f);
        }

        public void CloseModal()
        {
            if (modalRoot == null || !modalRoot.gameObject.activeSelf) return;
            if (modalRun != null) StopCoroutine(modalRun);
            modalGroup.blocksRaycasts = false;
            modalRun = StartCoroutine(ModalOut());
        }

        IEnumerator ModalOut()
        {
            yield return UiAnim.Fade(modalGroup, 0f, 0.16f);
            modalRoot.gameObject.SetActive(false);
        }

        // ---- tutorial ----

        static readonly (string title, string body, int icon)[] Pages =
        {
            ("Toca una pieza", "Toca una parte de la PC para saber qué es. Arrastra para girarla y junta dos dedos para acercar.", 0),
            ("Seguridad primero", "Antes de abrir, desconecta el cable y toca el metal. Las etiquetas de arriba son botones: tócalas.", 1),
            ("Sigue la lista", "«Tareas» te dice qué hacer. ¿Te atoraste? Pulsa «Mostrar» o «Hazlo por mí» (cuesta 10 puntos).", 2),
        };

        public void ShowTutorial(int page = 0)
        {
            ShowModal(card =>
            {
                var (title, body, icon) = Pages[page];
                var sprite = icon == 0 ? Icons.Eye : icon == 1 ? Icons.Shield : Icons.Bulb;
                var badge = Box(card, "Badge", WithAlpha(Accent, 0.18f), UiKit.Circle);
                Le(badge.gameObject, 170, 170);
                var ic = Icon(badge, sprite, Accent, 90);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ic.rectTransform.sizeDelta = new Vector2(90, 90);
                var hold = Node("Holder", card);
                Le(hold.gameObject, -1, 170);
                badge.SetParent(hold, false);
                badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 0.5f);
                badge.sizeDelta = new Vector2(170, 170);
                badge.anchoredPosition = Vector2.zero;
                Txt(card, title, 56, Ink, TextAnchor.MiddleCenter, Face.Title);
                var t = Txt(card, body, 36, Muted, TextAnchor.UpperCenter);
                Le(t.gameObject, -1, 200);
                var dots = Node("Dots", card);
                Le(dots.gameObject, -1, 30);
                HGroup(dots, 14, null, TextAnchor.MiddleCenter);
                for (int i = 0; i < Pages.Length; i++) Le(Box(dots, "Dot", i == page ? Accent : Line, UiKit.Circle).gameObject, 18, 18);
                bool last = page == Pages.Length - 1;
                var next = Btn(card, "Next", last ? "¡Comenzar!" : "Siguiente", 42, Accent, Navy, 44, () =>
                {
                    if (last) { app.MarkTutorialSeen(); CloseModal(); }
                    else ShowTutorial(page + 1);
                }, null, Face.Title);
                Le(next.gameObject, -1, 120);
                if (!last)
                {
                    var skip = Btn(card, "Skip", "Omitir", 32, Color.clear, Muted, 30, () => { app.MarkTutorialSeen(); CloseModal(); });
                    Le(skip.gameObject, -1, 80);
                }
            });
        }

        // ---- full solution ----

        void ShowSolution()
        {
            var session = app.session;
            if (session == null) return;
            if (session.solutionViewed) { ShowSolutionList(); return; }
            ShowModal(card =>
            {
                Txt(card, "¿VER LA SOLUCIÓN?", 56, Ink, TextAnchor.MiddleLeft, Face.Title);
                Txt(card, "Te muestro el procedimiento completo, paso a paso, con el porqué de cada uno. Cuenta como ayuda completa y cuesta " + Session.HelpCost + " puntos.", 36, Muted, TextAnchor.UpperLeft);
                var yes = Btn(card, "ShowSolution", "VER SOLUCIÓN  −" + Session.HelpCost, 36, Accent, Chalk, 30, () =>
                {
                    session.ChargeSolution();
                    app.Refresh();
                    ShowSolutionList();
                }, null, Face.Title);
                Le(yes.gameObject, -1, 112);
                var no = Btn(card, "KeepTrying", "Mejor sigo intentando", 34, PanelHi, Ink, 30, CloseModal);
                Le(no.gameObject, -1, 100);
            });
        }

        void ShowSolutionList()
        {
            var session = app.session;
            ShowModal(card =>
            {
                Txt(card, "CASO " + app.level.number + " · " + app.level.title.ToUpperInvariant(), 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(card, "Solución paso a paso", 54, Ink, TextAnchor.MiddleLeft, Face.Title);
                var scroll = ScrollList(card, "SolutionList", out var list, 14, new RectOffset(0, 0, 4, 10));
                Le(scroll.gameObject, -1, 900);
                for (int i = 0; i < session.Tasks.Length; i++)
                {
                    var task = session.Tasks[i];
                    bool done = task.done(session);
                    var row = Box(list, "Step" + (i + 1), done ? PanelHi : Hex(0xFFFFFF), UiKit.Rounded, 22);
                    Sticker(row.GetComponent<Image>(), 3.5f, 0f);
                    HGroup(row, 16, new RectOffset(18, 14, 16, 16), TextAnchor.UpperLeft, false, false);
                    var badge = Box(row, "Badge", done ? Green : Accent, UiKit.Rounded, 16);
                    Sticker(badge.GetComponent<Image>(), 3f, 0f);
                    Le(badge.gameObject, 64, 64);
                    if (done) { var mark = Icon(badge, Icons.Check, Chalk, 42); mark.rectTransform.sizeDelta = new Vector2(42, 42); }
                    else Stretch(Txt(badge, (i + 1).ToString(), 34, Chalk, TextAnchor.MiddleCenter, Face.Title).rectTransform);
                    var col = Node("Col", row);
                    Le(col.gameObject, -1, -1, 1);
                    VGroup(col, 4, null, TextAnchor.UpperLeft);
                    Txt(col, task.text, 34, done ? Muted : Ink, TextAnchor.UpperLeft, Face.BodyBold);
                    Txt(col, task.how, 28, Ink, TextAnchor.UpperLeft);
                    if (!string.IsNullOrEmpty(task.why)) Txt(col, "Por qué: " + task.why, 26, Muted, TextAnchor.UpperLeft);
                    var go = Btn(row, "GoTo", "", 28, Accent, Chalk, 18, () => { CloseModal(); app.GoToTask(task); }, Icons.Play);
                    Le(go.gameObject, 72, 72);
                }
                var close = Btn(card, "Close", "CERRAR", 36, Accent, Chalk, 30, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 104);
            });
        }

        // ---- settings ----

        void ShowSettings()
        {
            ShowModal(card =>
            {
                card.GetComponent<VerticalLayoutGroup>().spacing = 14;
                card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(52, 52, 40, 40);
                Txt(card, "AJUSTES", 64, Ink, TextAnchor.MiddleCenter, Face.Title);
                SwitchRow(card, "Efectos de sonido", Icons.Sound, app.audio.enabledSounds, () => app.ToggleSound());
                SwitchRow(card, "Música", Icons.Play, app.audio.enabledMusic, () => app.ToggleMusic());
                SwitchRow(card, "Vibración", Icons.Bulb, Haptics.Enabled, () => app.ToggleHaptics());
                SwitchRow(card, "Ayuda «Cómo hacerlo»", Icons.Eye, app.HowTo, () => app.SetHowTo(!app.HowTo));
                SwitchRow(card, "Mano que te guía", Icons.Hand, app.GuideOn, () => app.SetGuide(!app.GuideOn));
                SwitchRow(card, "Nombres sobre las piezas", Icons.Menu, app.LabelsOn, () => app.SetLabels(!app.LabelsOn));
                SwitchRow(card, "Modo daltónico", Icons.Shield, UiH.ColorBlind, () => app.ToggleColorBlind(), true);
                string[] sizes = { "Normal", "Grande", "Muy grande" };
                ChoiceRow(card, "TextSize", "Tamaño del texto", Icons.List, sizes[Mathf.Clamp(PlayerPrefs.GetInt("taller.text", 0), 0, 2)],
                    () => { app.CycleTextSize(); RebuildUi(ShowSettings); });
                ChoiceRow(card, "Themes", "Colores del taller", Icons.Cube, "Elegir", () => { CloseModal(); ShowThemes(); });
                ChoiceRow(card, "Walls", "Fondo del monitor", Icons.Eye, Wallpapers.Open(Wallpapers.Choice) && Wallpapers.Choice > 0 ? Wallpapers.Extras[Wallpapers.Choice - 1].name : "Del cliente", () => { CloseModal(); ShowWalls(); });
                var close = Btn(card, "Close", "LISTO", 38, Accent, Chalk, 32, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 112);
            });
        }

        /// <summary>The wall colours the player has earned.</summary>
        void ShowThemes()
        {
            ShowModal(card =>
            {
                int stars = Unlocks.TotalStars;
                Txt(card, "COLORES DEL TALLER", 52, Ink, TextAnchor.MiddleLeft, Face.Title);
                Txt(card, "Tienes " + stars + " estrellas. Cada color se abre con más estrellas.", 30, Muted, TextAnchor.UpperLeft);
                for (int i = 0; i < Unlocks.Themes.Length; i++)
                {
                    int index = i;
                    var theme = Unlocks.Themes[i];
                    bool open = stars >= theme.stars;
                    bool current = Unlocks.ThemeIndex == i;
                    var row = Btn(card, "Theme" + i, "", 30, current ? Hex(0xFFE08A) : PanelHi, Ink, 26, () =>
                    {
                        if (!open) { ShowToast("Te faltan " + (theme.stars - stars) + " estrellas.", Tone.Info); return; }
                        Unlocks.SetTheme(index);
                        app.ApplyTheme();
                        app.RebuildPc();
                        RebuildUi(ShowThemes);
                    });
                    Le(row.gameObject, -1, 120);
                    var rt = row.GetComponent<RectTransform>();
                    var content = Node("Content", rt);
                    Stretch(content);
                    HGroup(content, 20, new RectOffset(26, 26, 0, 0), TextAnchor.MiddleLeft, false, false);
                    var swatch = Box(content, "Swatch", open ? theme.wall : Line, UiKit.Rounded, 16);
                    Sticker(swatch.GetComponent<Image>(), 3.5f, 0f);
                    Le(swatch.gameObject, 84, 84);
                    Le(Txt(content, theme.name, 40, open ? Ink : Muted, TextAnchor.MiddleLeft, Face.Title).gameObject, -1, -1, 1);
                    if (!open) Icon(content, Icons.Lock, Muted, 44);
                    Txt(content, current ? "ACTUAL" : open ? "" : theme.stars + " ★", 26, current ? Accent : Muted, TextAnchor.MiddleRight, Face.Mono);
                }
                var close = Btn(card, "Close", "LISTO", 38, Accent, Chalk, 32, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 112);
            });
        }

        /// <summary>A labelled on/off switch drawn as a sticker with a sliding knob.</summary>
        /// <summary>A settings row that shows the current value and changes it (or opens a list) when tapped.</summary>
        void ChoiceRow(Transform parent, string name, string label, Sprite icon, string value, Action act)
        {
            var row = Box(parent, name, PanelHi, UiKit.Rounded, 26);
            Sticker(row.GetComponent<Image>(), 4f, 0f);
            row.GetComponent<Image>().raycastTarget = true;
            Le(row.gameObject, -1, 104);
            HGroup(row, 20, new RectOffset(28, 28, 0, 0), TextAnchor.MiddleLeft, false, false);
            Icon(row, icon, Ink, 52);
            Le(Txt(row, label, 38, Ink, TextAnchor.MiddleLeft, Face.BodyBold).gameObject, -1, -1, 1);
            Txt(row, value.ToUpperInvariant(), 26, Accent, TextAnchor.MiddleRight, Face.Mono);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            row.gameObject.AddComponent<PressScale>();
            button.onClick.AddListener(() => { app.audio.Play("toggle"); act(); });
        }

        void SwitchRow(Transform parent, string label, Sprite icon, bool on, Action toggle, bool rebuild = false)
        {
            var row = Box(parent, "Switch_" + label, PanelHi, UiKit.Rounded, 26);
            Sticker(row.GetComponent<Image>(), 4f, 0f);
            row.GetComponent<Image>().raycastTarget = true;
            Le(row.gameObject, -1, 104);
            HGroup(row, 20, new RectOffset(28, 28, 0, 0), TextAnchor.MiddleLeft, false, false);
            Icon(row, icon, Ink, 52);
            Le(Txt(row, label, 38, Ink, TextAnchor.MiddleLeft, Face.BodyBold).gameObject, -1, -1, 1);
            var track = Box(row, "Track", on ? Green : Line, UiKit.Rounded, 30);
            Sticker(track.GetComponent<Image>(), 4f, 0f);
            Le(track.gameObject, 132, 68);
            var knob = Box(track, "Knob", Chalk, UiKit.Circle);
            Sticker(knob.GetComponent<Image>(), 3.5f, 0f);
            knob.anchorMin = knob.anchorMax = new Vector2(on ? 1f : 0f, 0.5f);
            knob.pivot = new Vector2(on ? 1f : 0f, 0.5f);
            knob.sizeDelta = new Vector2(54, 54);
            knob.anchoredPosition = new Vector2(on ? -7f : 7f, 0f);
            var button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = row.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            row.gameObject.AddComponent<PressScale>();
            button.onClick.AddListener(() =>
            {
                toggle();
                app.audio.Play("toggle");
                if (rebuild) RebuildUi(ShowSettings);
                else ShowSettings();
            });
        }

        // ---- credits ----

        void ShowCredits()
        {
            ShowModal(card =>
            {
                Txt(card, "CRÉDITOS", 60, Ink, TextAnchor.MiddleCenter, Face.Title);
                var scroll = ScrollList(card, "CreditsList", out var list, 12, new RectOffset(0, 0, 4, 10));
                Le(scroll.gameObject, -1, 820);

                Txt(list, "EQUIPO", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                foreach (var person in new[] { "Alan Estrada", "Victor Zacarias", "Carlos Villeda", "Luis Cruz" })
                {
                    var chip = Box(list, "Person", PanelHi, UiKit.Rounded, 20);
                    Sticker(chip.GetComponent<Image>(), 3.5f, 0f);
                    Le(chip.gameObject, -1, 84);
                    Stretch(Txt(chip, person, 42, Ink, TextAnchor.MiddleCenter, Face.Title).rectTransform);
                }
                Txt(list, "MODELOS 3D · CC BY 4.0 · SKETCHFAB", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(list, "«RAM Corsair Vengeance LPX» de supahot\n«Noctua fan» de BlackCube\n«Noctua NH-D15 CPU cooler» de SzaBa\n«Monstera Deliciosa Potted» de Giora\n«Coffee Mug» de Ole Gunnar Isager\n«Lowpoly Tools» de Loïc Norgeot\n«Mechanical keyboard» de FelikinRuslan", 32, Ink, TextAnchor.UpperLeft);
                Txt(list, "TIPOGRAFÍAS · SIL OFL", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(list, "Bowlby One, Barlow Condensed y Space Mono (Google Fonts).", 32, Ink, TextAnchor.UpperLeft);
                Txt(list, "SONIDO", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(list, "Efectos y música generados en código.", 32, Ink, TextAnchor.UpperLeft);

                var close = Btn(card, "Close", "Cerrar", 38, Accent, Chalk, 32, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 112);
            });
        }

        // ---- pause and objectives ----

        void ShowPause()
        {
            ShowModal(card =>
            {
                Txt(card, "PAUSA", 64, Ink, TextAnchor.MiddleCenter, Face.Title);
                var resume = Btn(card, "Resume", "CONTINUAR", 40, Accent, Chalk, 32, CloseModal, Icons.Play, Face.Title);
                Le(resume.gameObject, -1, 120);
                var restart = Btn(card, "Restart", "Reiniciar caso", 38, PanelHi, Ink, 32, () => { CloseModal(); app.Retry(); }, Icons.Refresh);
                Le(restart.gameObject, -1, 110);
                var notes = Btn(card, "Notebook", "Mi libreta", 36, PanelHi, Ink, 32, ShowNotebook, Icons.Book);
                Le(notes.gameObject, -1, 110);
                var settings = Btn(card, "Settings", "Ajustes", 36, PanelHi, Ink, 32, ShowSettings, Icons.Gear);
                Le(settings.gameObject, -1, 110);
                var quit = Btn(card, "Quit", "Salir al menú", 38, PanelHi, Red, 32, () => { CloseModal(); app.ShowLevels(); });
                Le(quit.gameObject, -1, 110);
            });
        }

        /// <summary>The checklist as a clipboard: paper with ruled lines, ticked boxes and struck-through finished tasks.</summary>
        void ShowTasks()
        {
            var level = app.level;
            var session = app.session;
            ShowModal(card =>
            {
                var cardImage = card.GetComponent<Image>();
                cardImage.color = Hex(0xB5834F);
                var group = card.GetComponent<VerticalLayoutGroup>();
                group.padding = new RectOffset(26, 26, 64, 28);
                group.spacing = 18;
                int current = session.CurrentTask;
                int total = session.Tasks.Length;

                // paper
                var paper = Box(card, "Paper", Hex(0xFBF4E2), UiKit.Rounded, 16);
                Sticker(paper.GetComponent<Image>(), 3.5f, 0f);
                VGroup(paper, 8, new RectOffset(34, 34, 40, 26));

                var head = Node("Head", paper);
                Le(head.gameObject, -1, 84);
                HGroup(head, 16, null, TextAnchor.MiddleLeft);
                var title = Txt(head, "LISTA DE TAREAS", 46, Ink, TextAnchor.MiddleLeft, Face.Title);
                Le(title.gameObject, -1, -1, 1);
                var count = Box(head, "Count", session.TasksDone == total ? Green : Accent, UiKit.Circle);
                Sticker(count.GetComponent<Image>(), 4f, 0f);
                Le(count.gameObject, 84, 84);
                Stretch(Txt(count, session.TasksDone + "/" + total, 26, Chalk, TextAnchor.MiddleCenter, Face.Mono).rectTransform);
                Txt(paper, "CASO " + level.number + " · " + level.title.ToUpperInvariant(), 20, Muted, TextAnchor.MiddleLeft, Face.Mono);
                var rule1 = Box(paper, "Rule", Ink);
                Le(rule1.gameObject, -1, 5);

                var scroll = ScrollList(paper, "TaskList", out var list, 0, new RectOffset(0, 0, 6, 12));
                Le(scroll.gameObject, -1, 760);
                RectTransform currentRow = null;
                for (int i = 0; i < total; i++)
                {
                    var task = session.Tasks[i];
                    bool done = task.done(session);
                    bool isCurrent = i == current;
                    if (isCurrent) task = app.CurrentTaskDef ?? task;
                    RectTransform row;
                    if (isCurrent)
                    {
                        row = Box(list, "Task" + (i + 1), Hex(0xFFE08A), UiKit.Rounded, 18);
                        Sticker(row.GetComponent<Image>(), 4.5f, 7f);
                        VGroup(row, 8, new RectOffset(18, 18, 18, 20));
                        row.localEulerAngles = new Vector3(0, 0, -0.4f);
                        currentRow = row;
                        var tag = Box(row, "Now", Accent, UiKit.Rounded, 12);
                        tag.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                        Sticker(tag.GetComponent<Image>(), 3f, 0f);
                        tag.anchorMin = tag.anchorMax = new Vector2(1f, 1f);
                        tag.pivot = new Vector2(1f, 0.5f);
                        tag.sizeDelta = new Vector2(118, 40);
                        tag.anchoredPosition = new Vector2(-14f, 4f);
                        tag.localEulerAngles = new Vector3(0, 0, 3f);
                        Stretch(Txt(tag, "AHORA", 20, Chalk, TextAnchor.MiddleCenter, Face.Mono).rectTransform);
                    }
                    else
                    {
                        row = Node("Task" + (i + 1), list);
                        VGroup(row, 4, new RectOffset(4, 4, 10, 6));
                        row.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? 0.25f : -0.25f);
                    }

                    var line = Node("Line", row);
                    Le(line.gameObject, -1, 64);
                    HGroup(line, 18, new RectOffset(10, 8, 0, 0), TextAnchor.MiddleLeft);

                    var box = Box(line, "Check", Hex(0xFFFFFF), UiKit.Rounded, 10);
                    Sticker(box.GetComponent<Image>(), 3.5f, 0f);
                    Le(box.gameObject, 52, 52);
                    if (done)
                    {
                        var x = Icon(box, Icons.Close, Red, 78);
                        x.rectTransform.sizeDelta = new Vector2(78, 78);
                        x.rectTransform.localEulerAngles = new Vector3(0, 0, -8f);
                    }

                    var holder = Node("Label", line);
                    Le(holder.gameObject, -1, 56, 1);
                    var text = Txt(holder, task.text, isCurrent ? 31 : 28, done ? Muted : Ink, TextAnchor.MiddleLeft, isCurrent ? Face.BodyBold : Face.Body);
                    text.horizontalOverflow = HorizontalWrapMode.Overflow;
                    var trt = text.rectTransform;
                    trt.anchorMin = new Vector2(0, 0);
                    trt.anchorMax = new Vector2(0, 1);
                    trt.pivot = new Vector2(0, 0.5f);
                    trt.anchoredPosition = Vector2.zero;
                    trt.sizeDelta = new Vector2(Mathf.Min(text.preferredWidth + 8f, 640f), 0);
                    if (done)
                    {
                        var strike = Box(holder, "Strike", Navy);
                        strike.anchorMin = strike.anchorMax = new Vector2(0, 0.5f);
                        strike.pivot = new Vector2(0, 0.5f);
                        strike.sizeDelta = new Vector2(Mathf.Min(text.preferredWidth + 14f, 650f), 5f);
                        strike.anchoredPosition = new Vector2(-4f, -5f);
                        strike.localEulerAngles = new Vector3(0, 0, i % 2 == 0 ? 1.2f : -1.2f);
                    }
                    Txt(line, (i + 1).ToString("00"), 22, Muted, TextAnchor.MiddleRight, Face.Mono);

                    if (isCurrent)
                    {
                        var how = Txt(row, task.how, 28, Ink, TextAnchor.UpperLeft);
                        how.rectTransform.offsetMin = Vector2.zero;
                        var buttons = Node("Buttons", row);
                        Le(buttons.gameObject, -1, 96);
                        HGroup(buttons, 14, new RectOffset(0, 0, 6, 6), TextAnchor.MiddleCenter, true);
                        var show = Btn(buttons, "Show", "Mostrar", 30, Accent, Chalk, 22, () => { CloseModal(); app.ShowCurrentTask(); }, Icons.Eye, Face.Title);
                        Le(show.gameObject, -1, -1, 1);
                        var help = Btn(buttons, "DoIt", "Hazlo por mí  −" + Session.HelpCost, 28, Panel, Ink, 22, () => { app.AutoStep(); if (app.screen == AppScreen.Play) ShowTasks(); });
                        Le(help.gameObject, -1, -1, 1.3f);
                    }
                    else
                    {
                        var ruled = Box(row, "Ruled", Line);
                        Le(ruled.gameObject, -1, 3);
                    }
                }
                if (currentRow != null) StartCoroutine(ScrollToRow(scroll, list, currentRow));

                if (current < 0)
                {
                    var stamp = Box(paper, "Stamp", Color.clear);
                    Le(stamp.gameObject, -1, 100);
                    var st = Txt(stamp, "¡LISTO PARA PROBAR!", 54, Red, TextAnchor.MiddleCenter, Face.Title);
                    Stretch(st.rectTransform);
                    Outlined(st, WithAlpha(Red, 0.35f), 3f);
                    stamp.localEulerAngles = new Vector3(0, 0, -4f);
                }

                var close = Btn(card, "Close", "SEGUIR", 38, Accent, Chalk, 30, CloseModal, null, Face.Title);
                Outlined(close.GetComponentInChildren<Text>(), Navy, 3f);
                Le(close.gameObject, -1, 112);

                // metal clip overlapping the top edge of the board
                var clip = Box(card, "Clip", Hex(0xC7CDD3), UiKit.Rounded, 20);
                clip.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Sticker(clip.GetComponent<Image>(), 4f, 5f);
                clip.anchorMin = clip.anchorMax = new Vector2(0.5f, 1f);
                clip.pivot = new Vector2(0.5f, 0.5f);
                clip.sizeDelta = new Vector2(320, 92);
                clip.anchoredPosition = new Vector2(0, -4);
                var slot = Box(clip, "Slot", Navy, UiKit.Rounded, 10);
                slot.anchorMin = slot.anchorMax = new Vector2(0.5f, 0.5f);
                slot.sizeDelta = new Vector2(190, 22);
                slot.anchoredPosition = Vector2.zero;
                foreach (var side in new[] { -1f, 1f })
                {
                    var bolt = Box(clip, "Bolt", Hex(0x8B939B), UiKit.Circle);
                    Sticker(bolt.GetComponent<Image>(), 2.5f, 0f);
                    bolt.anchorMin = bolt.anchorMax = new Vector2(0.5f, 0.5f);
                    bolt.sizeDelta = new Vector2(24, 24);
                    bolt.anchoredPosition = new Vector2(side * 125f, 0);
                }
            });
        }

        IEnumerator ScrollToRow(RectTransform viewport, RectTransform content, RectTransform row)
        {
            yield return null;
            yield return null;
            if (row == null || content == null) yield break;
            float max = Mathf.Max(0f, content.rect.height - viewport.rect.height);
            content.anchoredPosition = new Vector2(0f, Mathf.Clamp(-row.anchoredPosition.y - 220f, 0f, max));
        }

        // ---- cleaning tool chooser ----

        void ShowToolModal(PartId part)
        {
            var tools = new[]
            {
                (CleanTool.CompressedAir, "Aire comprimido", "Ráfagas cortas, sin tocar las piezas."),
                (CleanTool.AntistaticBrush, "Brocha antiestática", "Suave, no genera estática."),
                (CleanTool.Vacuum, "Aspiradora", "Potente y rápida."),
                (CleanTool.WetCloth, "Trapo húmedo", "Para quitar la suciedad pegada."),
                (CleanTool.Alcohol, "Alcohol isopropílico", "Con un paño sin pelusa."),
            };
            ShowModal(card =>
            {
                Txt(card, PartInfo.Name(part).ToUpperInvariant(), 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(card, "¿Con qué lo limpias?", 54, Ink, TextAnchor.MiddleLeft, Face.Title);
                Txt(card, "Cada pieza pide una herramienta distinta. Piensa en la estática, la humedad y los residuos.", 30, Muted, TextAnchor.UpperLeft);
                foreach (var (tool, name, hint) in tools)
                {
                    var t = tool;
                    var b = Btn(card, "Tool_" + t, "", 30, PanelHi, Ink, 36, () => { CloseModal(); app.CleanWith(part, t); });
                    Le(b.gameObject, -1, 130);
                    var col = Node("Col", b.GetComponent<RectTransform>());
                    Stretch(col);
                    VGroup(col, 4, new RectOffset(36, 30, 18, 14), TextAnchor.MiddleLeft);
                    Txt(col, name, 38, Ink, TextAnchor.MiddleLeft, Face.Title);
                    Txt(col, hint, 28, Muted, TextAnchor.MiddleLeft);
                }
                var cancel = Btn(card, "Cancel", "Cancelar", 32, Color.clear, Muted, 30, CloseModal);
                Le(cancel.gameObject, -1, 80);
            });
        }

        // ---- result ----

        RectTransform resultBody, confetti;

        void BuildResult()
        {
            var s = NewScreen(AppScreen.Result, canvasRt);
            var bg = Box(s.rt, "Bg", Wall);
            Stretch(bg);
            confetti = Node("Confetti", s.rt);
            Stretch(confetti);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            var scroll = ScrollList(sf, "Scroll", out resultBody, 28, new RectOffset(48, 48, 40, 60));
            Stretch(scroll);
        }

        void RefreshResult()
        {
            var session = app.session;
            if (session == null) return;
            Clear(resultBody);
            Clear(confetti);
            if (app.level.number == Levels.All.Length && Metrics.ConfidenceAfter == 0) StartCoroutine(DelayedSurvey());
            var l = app.level;

            Outlined(Txt(resultBody, "¡CASO RESUELTO!", 32, Amber, TextAnchor.MiddleCenter, Face.Mono), Navy, 3f);
            Outlined(Txt(resultBody, l.title, 78, Chalk, TextAnchor.MiddleCenter, Face.Title), Navy, 6f, 8f);
            var reaction = Box(resultBody, "Reaction", Panel, UiKit.Rounded, 28);
            Sticker(reaction.GetComponent<Image>(), 4f, 6f);
            HGroup(reaction, 18, new RectOffset(18, 24, 16, 18), TextAnchor.MiddleLeft, false, false);
            var face = Box(reaction, "Avatar", Hex2(l.customerColor), UiKit.Rounded, 18);
            Sticker(face.GetComponent<Image>(), 3.5f, 0f);
            Le(face.gameObject, 96, 96);
            Stretch(Txt(face, l.customerName.Substring(0, 1), 60, Ink, TextAnchor.MiddleCenter, Face.Title).rectTransform);
            var said = Node("Said", reaction);
            Le(said.gameObject, -1, -1, 1);
            VGroup(said, 2, null, TextAnchor.MiddleLeft);
            Txt(said, l.customerName.ToUpperInvariant() + " · " + l.customerRole.ToUpperInvariant(), 20, Muted, TextAnchor.MiddleLeft, Face.Mono);
            Txt(said, "«" + Customers.ForStars(l.number, session.stars) + "»", 38, Ink, TextAnchor.MiddleLeft, Face.BodyBold);

            var starsRow = Node("Stars", resultBody);
            Le(starsRow.gameObject, -1, 190);
            HGroup(starsRow, 24, null, TextAnchor.MiddleCenter);
            var icons = new List<RectTransform>();
            for (int i = 0; i < 3; i++)
            {
                var ic = Icon(starsRow, i < session.stars ? Icons.Star : Icons.StarRing, i < session.stars ? Amber : Line, 170);
                if (i < session.stars) Sticker(ic, 6f, 8f);
                ic.rectTransform.localScale = Vector3.zero;
                icons.Add(ic.rectTransform);
            }
            var score = Txt(resultBody, "0", 140, Chalk, TextAnchor.MiddleCenter, Face.Title);
            Outlined(score, Navy, 7f, 10f);
            Outlined(Txt(resultBody, "PUNTOS", 28, Chalk, TextAnchor.MiddleCenter, Face.Mono), Navy, 2.5f);
            StartCoroutine(ResultRoutine(icons, score, session));

            var card = Box(resultBody, "Breakdown", Panel, UiKit.Rounded, 32);
            Sticker(card.GetComponent<Image>(), 5f, 10f);
            VGroup(card, 12, new RectOffset(40, 40, 34, 36));
            Txt(card, "CÓMO TE FUE", 24, Amber, TextAnchor.MiddleLeft, Face.Mono);
            Line2(card, "Puntaje inicial", "+100", Green);
            foreach (var e in session.log) Line2(card, e.text, e.delta.ToString(), e.delta < 0 ? Red : Green);
            if (session.log.Count == 0) Txt(card, "Sin errores: ¡trabajo limpio!", 32, Green, TextAnchor.MiddleLeft, Face.BodyBold);

            var learned = Box(resultBody, "Learned", Panel, UiKit.Rounded, 32);
            Sticker(learned.GetComponent<Image>(), 5f, 10f);
            VGroup(learned, 16, new RectOffset(40, 40, 34, 36));
            Txt(learned, "LO QUE APRENDISTE", 26, Accent, TextAnchor.MiddleLeft, Face.Mono);
            foreach (var point in l.learned)
            {
                var row = Node("Row", learned);
                HGroup(row, 18, null, TextAnchor.UpperLeft);
                Icon(row, Icons.Check, Accent, 40);
                Le(Txt(row, point, 33, Ink, TextAnchor.UpperLeft).gameObject, -1, -1, 1);
            }

            bool hasNext = l.number < Levels.All.Length;
            var next = Btn(resultBody, "Next", hasNext ? "SIGUIENTE CASO" : "VER LOS CASOS", 44, Accent, Chalk, 40, () => app.NextLevel(), Icons.Play, Face.Title);
            Outlined(next.GetComponentInChildren<Text>(), Navy, 3.5f);
            Le(next.gameObject, -1, 140);
            var retry = Btn(resultBody, "Retry", "Repetir para mejorar", 38, Panel, Ink, 36, () => app.Retry(), Icons.Refresh);
            Le(retry.gameObject, -1, 110);
            var menu = Btn(resultBody, "Menu", "Menú de casos", 36, Color.clear, Chalk, 36, () => app.ShowLevels());
            Outlined(menu.GetComponentInChildren<Text>(), Navy, 3f);
            Le(menu.gameObject, -1, 90);
            StartCoroutine(ConfettiRoutine());
        }

        void Line2(Transform parent, string left, string right, Color rightColor)
        {
            var row = Node("Line", parent);
            HGroup(row, 12, null, TextAnchor.MiddleLeft);
            Le(Txt(row, left, 31, Ink, TextAnchor.MiddleLeft).gameObject, -1, -1, 1);
            Txt(row, right, 33, rightColor, TextAnchor.MiddleRight, Face.Mono);
        }

        IEnumerator ResultRoutine(List<RectTransform> stars, Text score, Session session)
        {
            yield return new WaitForSecondsRealtime(0.45f);
            for (int i = 0; i < stars.Count; i++)
            {
                if (stars[i] == null) yield break;
                if (i < session.stars) { app.audio.Play("star"); Haptics.Tap(25); }
                yield return UiAnim.Pop(stars[i], 0f, 0.5f);
                yield return new WaitForSecondsRealtime(0.12f);
            }
            yield return UiAnim.Count(score, 0, session.score, "", "", 0.9f);
        }

        IEnumerator ConfettiRoutine()
        {
            var colors = new[] { Accent, Amber, Red, Hex(0x7B8CDE), Green, Ink };
            var pieces = new List<(RectTransform rt, float speed, float spin, float sway, float phase)>();
            for (int i = 0; i < 46; i++)
            {
                var rt = Box(confetti, "Piece", colors[i % colors.Length]);
                float w = UnityEngine.Random.Range(14f, 28f);
                rt.sizeDelta = new Vector2(w, w * UnityEngine.Random.Range(0.4f, 1.1f));
                rt.anchorMin = rt.anchorMax = new Vector2(UnityEngine.Random.value, 1f);
                rt.anchoredPosition = new Vector2(0, UnityEngine.Random.Range(0f, 700f));
                pieces.Add((rt, UnityEngine.Random.Range(380f, 760f), UnityEngine.Random.Range(-260f, 260f), UnityEngine.Random.Range(20f, 90f), UnityEngine.Random.value * 6f));
            }
            float time = 0f;
            while (time < 5f && app.screen == AppScreen.Result)
            {
                time += Time.unscaledDeltaTime;
                foreach (var p in pieces)
                {
                    if (p.rt == null) continue;
                    var pos = p.rt.anchoredPosition;
                    pos.y -= p.speed * Time.unscaledDeltaTime;
                    pos.x = Mathf.Sin(time * 2f + p.phase) * p.sway;
                    p.rt.anchoredPosition = pos;
                    p.rt.Rotate(0, 0, p.spin * Time.unscaledDeltaTime);
                }
                yield return null;
            }
            Clear(confetti);
        }
    }
}
