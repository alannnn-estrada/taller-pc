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
        // HUD pieces
        RectTransform taskStrip, taskPips, scrubBar, scrubFill, bubble, bubbleAvatar;
        CanvasGroup bubbleGroup;
        Text bubbleText, bubbleInitial;
        Coroutine bubbleRun;
        Text scrubText;
        Text taskLabel, taskText, taskBadge;
        Text levelTag, levelTitle, scoreText, powerLabel, tempText, arText, hintCostText, goalsLabel;
        Image arIcon, powerIcon, tempFill;
        RectTransform chipsRow, tempBar, sheet, sheetContent, dock, arBanner, scorePill;
        Button powerButton;
        RectTransform toast, bootCard;
        Image toastBar;
        Text toastText;
        CanvasGroup toastGroup, bootGroup;
        Coroutine toastRun, bootRun;
        int shownScore;
        float dockHeight;
        readonly Dictionary<PartId, (string text, Tone tone)> notes = new();

        // ---- build ----

        void BuildPlay()
        {
            var s = NewScreen(AppScreen.Play, canvasRt);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BuildLabels(s.rt);
            sf.SetAsLastSibling();

            // top bar
            var menu = Btn(sf, "Menu", "", 40, Glass, Ink, 48, ShowPause, Icons.Menu);
            Place(menu.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -20), new Vector2(96, 96));
            var titleChip = Box(sf, "Title", Glass, UiKit.Rounded, 30);
            Sticker(titleChip.GetComponent<Image>(), 4f, 6f);
            Place(titleChip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-40, -20), new Vector2(440, 96));
            VGroup(titleChip, 0, new RectOffset(30, 20, 10, 10), TextAnchor.MiddleLeft);
            levelTag = Txt(titleChip, "NIVEL 1", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
            levelTitle = Txt(titleChip, "", 32, Ink, TextAnchor.MiddleLeft, Face.Title);
            levelTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            levelTitle.resizeTextForBestFit = true;
            levelTitle.resizeTextMinSize = 16;
            levelTitle.resizeTextMaxSize = 32;
            Le(levelTitle.gameObject, -1, 44);
            scorePill = Box(sf, "Score", Amber, UiKit.Rounded, 30);
            Sticker(scorePill.GetComponent<Image>(), 4f, 6f);
            Place(scorePill, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-136, -20), new Vector2(208, 96));
            HGroup(scorePill, 10, new RectOffset(22, 22, 0, 0), TextAnchor.MiddleCenter);
            Sticker(Icon(scorePill, Icons.Star, Chalk, 46), 3f, 0f);
            scoreText = Txt(scorePill, "100", 40, Ink, TextAnchor.MiddleCenter, Face.Mono);
            var ar = Btn(sf, "Mode", "", 40, Glass, Ink, 48, () => app.ToggleMode(), Icons.Cube);
            Place(ar.GetComponent<RectTransform>(), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(96, 96));
            arIcon = ar.GetComponentsInChildren<Image>().Last();

            // safety chips + temperature
            chipsRow = Node("Chips", sf);
            TopBar(chipsRow, -132, 64, 12);
            HGroup(chipsRow, 8, null, TextAnchor.MiddleCenter);

            taskStrip = Box(sf, "TaskStrip", Hex(0xFFD45E), UiKit.Rounded, 14);
            Sticker(taskStrip.GetComponent<Image>(), 4f, 7f);
            TopBar(taskStrip, -212, 108, 20);
            taskStrip.localEulerAngles = new Vector3(0, 0, 0.5f);
            taskStrip.GetComponent<Image>().raycastTarget = true;
            var stripButton = taskStrip.gameObject.AddComponent<Button>();
            stripButton.targetGraphic = taskStrip.GetComponent<Image>();
            stripButton.transition = Selectable.Transition.None;
            stripButton.onClick.AddListener(ShowTasks);
            taskStrip.gameObject.AddComponent<PressScale>();
            HGroup(taskStrip, 18, new RectOffset(26, 16, 8, 22), TextAnchor.MiddleLeft);
            var tape = Box(taskStrip, "Tape", new Color(1f, 0.97f, 0.9f, 0.85f));
            tape.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(tape, new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(120, 2), new Vector2(120, 30));
            tape.localEulerAngles = new Vector3(0, 0, 4f);
            var taskCol = Node("Col", taskStrip);
            Le(taskCol.gameObject, -1, -1, 1);
            VGroup(taskCol, 0, null, TextAnchor.MiddleLeft);
            var labelRow = Node("LabelRow", taskCol);
            Le(labelRow.gameObject, -1, 26);
            HGroup(labelRow, 12, null, TextAnchor.MiddleLeft);
            taskLabel = Txt(labelRow, "TAREA", 18, Ink, TextAnchor.MiddleLeft, Face.Mono);
            taskBadge = Txt(labelRow, "1/9", 18, Ink, TextAnchor.MiddleLeft, Face.Mono);
            taskText = Txt(taskCol, "", 32, Ink, TextAnchor.MiddleLeft, Face.BodyBold);
            taskText.horizontalOverflow = HorizontalWrapMode.Overflow;
            taskText.resizeTextForBestFit = true;
            taskText.resizeTextMinSize = 20;
            taskText.resizeTextMaxSize = 40;
            Le(taskText.gameObject, -1, 54);
            var go = Btn(taskStrip, "StripShow", "", 30, Accent, Chalk, 16, () => app.ShowCurrentTask(), Icons.Play);
            Le(go.gameObject, 84, 70);
            taskPips = Node("Pips", taskStrip);
            taskPips.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Fill(taskPips, new Vector2(0, 0), new Vector2(1, 0), new Vector2(26, 7), new Vector2(-110, 19));
            HGroup(taskPips, 6, null, TextAnchor.MiddleLeft, true, true);

            tempBar = Box(sf, "Temp", Glass, UiKit.Rounded, 28);
            Sticker(tempBar.GetComponent<Image>(), 4f, 6f);
            Place(tempBar, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -322), new Vector2(720, 60));
            Txt(tempBar, "CPU", 24, Muted, TextAnchor.MiddleLeft, Face.Mono).rectTransform.offsetMin = new Vector2(24, 0);
            Fill((RectTransform)tempBar.GetChild(0), Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0));
            var track = Box(tempBar, "Track", Line, UiKit.Rounded, 10);
            Fill(track, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(100, -9), new Vector2(-150, 9));
            var fill = Box(track, "Fill", Green, UiKit.Rounded, 10);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0.3f, 1);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            tempFill = fill.GetComponent<Image>();
            tempText = Txt(tempBar, "24 °C", 28, Ink, TextAnchor.MiddleRight, Face.Mono);
            Fill(tempText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(-24, 0));
            tempBar.gameObject.SetActive(false);

            // AR banner
            arBanner = Box(sf, "ArBanner", Glass, UiKit.Rounded, 36);
            Sticker(arBanner.GetComponent<Image>(), 5f, 10f);
            Place(arBanner, new Vector2(0.5f, 0.55f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 250));
            VGroup(arBanner, 10, new RectOffset(40, 40, 30, 30), TextAnchor.MiddleCenter);
            Txt(arBanner, "Apunta al marcador", 44, Ink, TextAnchor.MiddleCenter, Face.Title);
            arText = Txt(arBanner, "Busca buena luz y mantén el marcador completo en pantalla.", 30, Muted, TextAnchor.MiddleCenter);
            arBanner.gameObject.SetActive(false);

            // dock
            dock = Node("Dock", s.rt);
            dockHeight = 190f;
            dock.anchorMin = new Vector2(0, 0);
            dock.anchorMax = new Vector2(1, 0);
            dock.pivot = new Vector2(0.5f, 0);
            var dockBg = Box(dock, "Bg", Wall, UiKit.Rounded, 40);
            Sticker(dockBg.GetComponent<Image>(), 5f, 0f);
            Stretch(dockBg);
            dockBg.offsetMin = new Vector2(0, -80);
            var row = Node("Row", dock);
            Stretch(row);
            HGroup(row, 12, new RectOffset(20, 20, 26, 24), TextAnchor.MiddleCenter, true);
            var hint = Btn(row, "Hint", "Pista", 30, Amber, Ink, 30, OnHint, Icons.Bulb);
            Le(hint.gameObject, -1, -1, 1);
            hintCostText = Txt(hint.GetComponent<RectTransform>(), "", 20, Ink, TextAnchor.LowerCenter, Face.Mono);
            Stretch(hintCostText.rectTransform);
            hintCostText.rectTransform.offsetMin = new Vector2(0, 6);
            var goals = Btn(row, "Goals", "Tareas", 30, Panel, Ink, 30, ShowTasks, Icons.List);
            Le(goals.gameObject, -1, -1, 1.1f);
            goalsLabel = goals.GetComponentInChildren<Text>();
            var solution = Btn(row, "Solution", "Solución", 30, Panel, Ink, 30, ShowSolution, Icons.Check);
            Le(solution.gameObject, -1, -1, 1.1f);
            powerButton = Btn(row, "Power", "ENCENDER", 28, Accent, Chalk, 30, OnPower, Icons.Power, Face.Title);
            Le(powerButton.gameObject, -1, -1, 1.35f);
            powerIcon = powerButton.GetComponentsInChildren<Image>().First(i => i.sprite == Icons.Power);
            powerLabel = powerButton.GetComponentInChildren<Text>();

            // camera shortcuts: the back of the case is hard to reach by dragging
            var views = Node("Views", sf);
            Place(views, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 100), new Vector2(112, 312));
            VGroup(views, 10, null, TextAnchor.UpperRight);
            string[] viewNames = { "Cristal", "Frente", "Atrás" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                var v = Btn(views, "View" + i, viewNames[i], 22, Panel, Ink, 20, () => app.ShowView(index));
                Le(v.gameObject, 112, 68);
            }
            var names = Btn(views, "Labels", "Nombres", 20, Panel, Ink, 20, () => { app.SetLabels(!app.LabelsOn); app.audio.Play("toggle"); });
            Le(names.gameObject, 112, 68);
            labelsButton = names.GetComponent<Image>();

            // the customer talks
            bubble = Box(sf, "CustomerBubble", Panel, UiKit.Rounded, 26);
            Sticker(bubble.GetComponent<Image>(), 4f, 6f);
            bubble.anchorMin = new Vector2(0, 0);
            bubble.anchorMax = new Vector2(1, 0);
            bubble.pivot = new Vector2(0.5f, 0);
            bubble.offsetMin = new Vector2(24, 400);
            bubble.offsetMax = new Vector2(-24, 520);
            bubbleGroup = bubble.gameObject.AddComponent<CanvasGroup>();
            bubbleGroup.alpha = 0f;
            bubbleGroup.blocksRaycasts = false;
            HGroup(bubble, 18, new RectOffset(16, 22, 12, 12), TextAnchor.MiddleLeft);
            bubbleAvatar = Box(bubble, "Avatar", Accent, UiKit.Rounded, 16);
            Sticker(bubbleAvatar.GetComponent<Image>(), 3.5f, 0f);
            Le(bubbleAvatar.gameObject, 84, 84);
            bubbleInitial = Txt(bubbleAvatar, "", 54, Ink, TextAnchor.MiddleCenter, Face.Title);
            Stretch(bubbleInitial.rectTransform);
            bubbleText = Txt(bubble, "", 34, Ink, TextAnchor.MiddleLeft, Face.BodyBold);
            bubbleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bubbleText.resizeTextForBestFit = true;
            bubbleText.resizeTextMinSize = 20;
            bubbleText.resizeTextMaxSize = 40;
            Le(bubbleText.gameObject, -1, 96, 1);

            // rubbing progress while cleaning with a finger
            scrubBar = Box(sf, "ScrubBar", Panel, UiKit.Rounded, 24);
            Sticker(scrubBar.GetComponent<Image>(), 4f, 7f);
            TopBar(scrubBar, -400, 150, 40);
            HGroup(scrubBar, 16, new RectOffset(26, 16, 14, 14), TextAnchor.MiddleLeft);
            var scrubCol = Node("Col", scrubBar);
            Le(scrubCol.gameObject, -1, -1, 1);
            VGroup(scrubCol, 8, null, TextAnchor.MiddleLeft);
            scrubText = Txt(scrubCol, "", 32, Ink, TextAnchor.MiddleLeft, Face.BodyBold);
            var scrubTrack = Box(scrubCol, "Track", Line, UiKit.Rounded, 12);
            Sticker(scrubTrack.GetComponent<Image>(), 3f, 0f);
            Le(scrubTrack.gameObject, -1, 30);
            scrubFill = Box(scrubTrack, "Fill", Green, UiKit.Rounded, 12);
            scrubFill.anchorMin = Vector2.zero;
            scrubFill.anchorMax = new Vector2(0.02f, 1f);
            scrubFill.offsetMin = scrubFill.offsetMax = Vector2.zero;
            var scrubCancel = Btn(scrubBar, "ScrubCancel", "", 26, PanelHi, Ink, 18, () => app.CancelScrub(), Icons.Close);
            Le(scrubCancel.gameObject, 84, 84);
            scrubBar.gameObject.SetActive(false);

            // part sheet
            sheet = Box(s.rt, "Sheet", Glass, UiKit.Rounded, 36);
            Sticker(sheet.GetComponent<Image>(), 5f, 10f);
            sheet.anchorMin = new Vector2(0, 0);
            sheet.anchorMax = new Vector2(1, 0);
            sheet.pivot = new Vector2(0.5f, 0);
            sheet.offsetMin = new Vector2(24, 0);
            sheet.offsetMax = new Vector2(-24, 0);
            sheet.GetComponent<Image>().raycastTarget = true;
            VGroup(sheet);
            sheet.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sheetContent = Node("Content", sheet);
            VGroup(sheetContent, 14, new RectOffset(36, 36, 30, 32));
        }

        void BuildToastLayer()
        {
            toast = Box(safe, "Toast", Glass, UiKit.Rounded, 30);
            Sticker(toast.GetComponent<Image>(), 5f, 8f);
            TopBar(toast, -400, 0, 60);
            toast.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            VGroup(toast, 0, new RectOffset(54, 36, 26, 28), TextAnchor.MiddleLeft);
            toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            var bar = Box(toast, "Bar", Accent, UiKit.Rounded, 8);
            bar.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            bar.anchorMin = new Vector2(0, 0);
            bar.anchorMax = new Vector2(0, 1);
            bar.pivot = new Vector2(0, 0.5f);
            bar.offsetMin = new Vector2(20, 22);
            bar.offsetMax = new Vector2(28, -22);
            toastBar = bar.GetComponent<Image>();
            toastText = Txt(toast, "", 34, Ink, TextAnchor.MiddleLeft, Face.BodyBold);

            bootCard = Box(safe, "BootCard", Glass, UiKit.Rounded, 34);
            Sticker(bootCard.GetComponent<Image>(), 5f, 10f);
            TopBar(bootCard, -400, 0, 60);
            bootCard.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            bootGroup = bootCard.gameObject.AddComponent<CanvasGroup>();
            bootGroup.alpha = 0f;
            bootGroup.blocksRaycasts = false;
        }

        // ---- enter / refresh / update ----

        void EnterPlay()
        {
            notes.Clear();
            shownScore = app.session.score;
            toastGroup.alpha = 0f;
            bootGroup.alpha = 0f;
            if (!app.tutorialSeen) StartCoroutine(DelayedTutorial());
        }

        IEnumerator DelayedTutorial()
        {
            yield return new WaitForSecondsRealtime(0.7f);
            if (app.screen == AppScreen.Play) ShowTutorial();
        }

        void RefreshPlay()
        {
            var session = app.session;
            if (session == null) return;
            var sim = session.sim;
            levelTag.text = "NIVEL " + app.level.number;
            levelTitle.text = app.level.title;
            if (shownScore != session.score)
            {
                StartCoroutine(UiAnim.Count(scoreText, shownScore, session.score, "", "", 0.5f));
                if (session.score < shownScore) StartCoroutine(UiAnim.Shake(scorePill, 12f, 0.35f));
                shownScore = session.score;
            }
            else scoreText.text = session.score.ToString();

            arIcon.color = app.rig.Mode == ViewMode.Ar ? Accent : Ink;
            arBanner.gameObject.SetActive(app.rig.Mode == ViewMode.Ar && !app.rig.Tracked);
            if (arBanner.gameObject.activeSelf && app.rig.ArError != null)
                arText.text = "No se pudo iniciar la cámara AR (" + app.rig.ArError + "). Revisa el permiso de cámara.";

            BuildChips(sim);
            scrubBar.gameObject.SetActive(app.Scrubbing);
            if (app.Scrubbing) scrubText.text = "Pasa el dedo sobre " + PartInfo.Name(app.ScrubPart.Value).ToLowerInvariant() + " para limpiarlo";
            goalsLabel.text = "Tareas " + session.TasksDone + "/" + session.Tasks.Length;
            var current = app.CurrentTaskDef;
            int doneCount = session.TasksDone;
            taskBadge.text = Mathf.Min(doneCount + 1, session.Tasks.Length) + " DE " + session.Tasks.Length;
            taskLabel.text = current == null ? "TODO LISTO ·" : "TAREA";
            taskText.text = current == null ? "Pulsa Encender y prueba la PC" : current.text;
            Clear(taskPips);
            for (int i = 0; i < session.Tasks.Length; i++)
            {
                var pip = Box(taskPips, "Pip", session.Tasks[i].done(session) ? Green : Hex(0xE6B93A), UiKit.Rounded, 4);
                Sticker(pip.GetComponent<Image>(), 2.5f, 0f);
            }
            tempBar.gameObject.SetActive(sim.running);
            powerLabel.text = sim.running ? "APAGAR" : "ENCENDER";
            powerIcon.color = Chalk;
            hintCostText.text = session.hintsUsed >= app.level.hints.Length ? "sin pistas" : "-" + Session.HintCost[session.hintsUsed] + " pts";
            BuildSheet();
        }

        void UpdatePlay()
        {
            if (app == null || app.screen != AppScreen.Play || app.session == null) return;
            if (app.Scrubbing) scrubFill.anchorMax = new Vector2(Mathf.Max(0.02f, app.ScrubProgress), 1f);
            float bubbleY = dockHeight + BottomInset() + (sheet.gameObject.activeSelf ? sheet.rect.height + 14f : 0f) + 26f;
            bubble.offsetMin = new Vector2(24, bubbleY);
            bubble.offsetMax = new Vector2(-24, bubbleY + 120f);
            var sim = app.session.sim;
            if (sim.running)
            {
                float t = Mathf.InverseLerp(PcSim.Ambient, PcSim.ShutdownTemp, sim.temp);
                tempFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t), 1);
                tempFill.color = sim.temp > PcSim.HotLimit ? Color.Lerp(Amber, Red, Mathf.InverseLerp(PcSim.HotLimit, PcSim.ShutdownTemp, sim.temp)) : Color.Lerp(Green, Amber, Mathf.InverseLerp(50f, PcSim.HotLimit, sim.temp));
                tempText.text = Mathf.RoundToInt(sim.temp) + " °C";
            }
            float h = (sheet.gameObject.activeSelf ? sheet.rect.height : 0f) + dockHeight + BottomInset();
            app.rig.SheetFraction = Mathf.Clamp01(h / Mathf.Max(canvasRt.rect.height, 1f));
            dock.sizeDelta = new Vector2(0, dockHeight + BottomInset());
            sheet.anchoredPosition = new Vector2(0, dockHeight + BottomInset() + 14);
        }

        void BuildChips(PcSim sim)
        {
            Clear(chipsRow);
            Chip(sim.wallPlugged ? "Con corriente" : "Sin corriente", sim.wallPlugged ? Red : Green,
                sim.wallPlugged ? ActionId.Unplug : ActionId.Plug, PartId.PowerCable);
            Chip(sim.grounded ? "Sin estática" : "Con estática", sim.grounded ? Green : Amber, ActionId.Ground, PartId.Chassis);
            Chip(sim.panelOpen ? "Panel abierto" : "Panel cerrado", sim.panelOpen ? Blue : Muted,
                sim.panelOpen ? ActionId.ClosePanel : ActionId.OpenPanel, PartId.SidePanel);
            Chip(sim.running ? "Encendida" : "Apagada", sim.running ? Accent : Muted,
                sim.running ? ActionId.PowerOff : ActionId.PowerOn, PartId.PowerButton);
        }

        void Chip(string text, Color dot, ActionId action, PartId part)
        {
            var chip = Pill(chipsRow, "Chip_" + part, Glass);
            chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(16, 18, 8, 10);
            chip.GetComponent<Image>().raycastTarget = true;
            var button = chip.gameObject.AddComponent<Button>();
            button.targetGraphic = chip.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => app.Perform(action, part));
            chip.gameObject.AddComponent<PressScale>();
            chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 22, 8, 8);
            chip.GetComponent<HorizontalLayoutGroup>().spacing = 10;
            Le(Sticker(Box(chip, "Dot", dot, UiKit.Circle).GetComponent<Image>(), 2.5f, 0f).gameObject, 22, 22);
            Le(Txt(chip, text, 23, Ink, TextAnchor.MiddleCenter, Face.BodyBold).gameObject, -1, -1, 0);
        }

        // ---- part sheet ----

        void BuildSheet()
        {
            Clear(sheetContent);
            sheet.gameObject.SetActive(true);
            var session = app.session;
            if (!app.selected.HasValue)
            {
                if (!app.HowTo)
                {
                    sheet.gameObject.SetActive(false);
                    return;
                }
                var task = app.CurrentTaskDef;
                var col = Node("Empty", sheetContent);
                VGroup(col, 8);
                if (task == null)
                {
                    Txt(col, "¡Todas las tareas listas!", 40, Green, TextAnchor.MiddleLeft, Face.Title);
                    return;
                }
                var howHead = Node("HowHead", col);
                Le(howHead.gameObject, -1, 60);
                HGroup(howHead, 12, null, TextAnchor.MiddleLeft);
                Le(Txt(howHead, "CÓMO HACERLO", 20, Accent, TextAnchor.MiddleLeft, Face.Mono).gameObject, -1, -1, 1);
                var hide = Btn(howHead, "HideHow", "", 24, PanelHi, Ink, 16, () => app.SetHowTo(false), Icons.Close);
                Le(hide.gameObject, 56, 56);
                Txt(col, task.how, 34, Ink, TextAnchor.UpperLeft);
                return;
            }

            var part = app.selected.Value;
            var head = Node("Head", sheetContent);
            Le(head.gameObject, -1, 80);
            HGroup(head, 14, null, TextAnchor.MiddleLeft);
            var name = Txt(head, PartInfo.Name(part), 46, Ink, TextAnchor.MiddleLeft, Face.Title);
            Le(name.gameObject, -1, -1, 1);
            var close = Btn(head, "Close", "", 30, PanelHi, Muted, 36, () => app.Select(null), Icons.Close);
            Le(close.gameObject, 72, 72);

            var about = Txt(sheetContent, PartInfo.About(part), 29, Muted, TextAnchor.UpperLeft);
            Le(about.gameObject, -1, -1);

            if (notes.TryGetValue(part, out var note))
            {
                var box = Box(sheetContent, "Note", WithAlpha(ToneColor(note.tone), 0.18f), UiKit.Rounded, 28);
                VGroup(box, 0, new RectOffset(26, 26, 18, 20));
                Txt(box, note.text, 30, Ink, TextAnchor.UpperLeft, Face.BodyBold);
            }

            var options = session.Options(part);
            var grid = Node("Actions", sheetContent);
            VGroup(grid, 12);
            for (int i = 0; i < options.Count; i += 2)
            {
                var row = Node("Row", grid);
                Le(row.gameObject, -1, 104);
                HGroup(row, 12, null, TextAnchor.MiddleCenter, true);
                ActionButton(row, options[i]);
                if (i + 1 < options.Count) ActionButton(row, options[i + 1]);
                else Le(Node("Spacer", row).gameObject, -1, -1, 1);
            }
        }

        void ActionButton(Transform row, ActionOption opt)
        {
            bool primary = opt.primary && opt.enabled;
            Color bg = !opt.enabled ? WithAlpha(Line, 0.55f) : primary ? Accent : PanelHi;
            Color fg = !opt.enabled ? Muted : primary ? Navy : Ink;
            string label = opt.enabled || string.IsNullOrEmpty(opt.note) ? opt.label : opt.label + "\n<size=22>" + opt.note + "</size>";
            var icon = opt.id == ActionId.Inspect ? Icons.Eye : null;
            var b = Btn(row, "Act_" + opt.id, label, 29, bg, fg, 32, () => OnAction(opt), icon);
            b.interactable = true;
            Le(b.gameObject, -1, -1, 1);
            if (!opt.enabled) b.GetComponent<PressScale>().enabled = false;
        }

        void OnAction(ActionOption opt)
        {
            if (!opt.enabled)
            {
                ShowToast(opt.note ?? "Todavía no puedes hacer eso.", Tone.Info);
                return;
            }
            if (opt.id == ActionId.Clean) app.Do(ActionId.Clean, -1);
            else app.Do(opt.id);
        }

        void OnActed(Outcome o)
        {
            if (o.action == ActionId.Inspect && o.message != null) notes[o.part] = (o.message, o.tone);
            else notes.Remove(o.part);
            if (o.needsTool) ShowToolModal(o.part);
            if (o.delta < 0) StartCoroutine(FloatDelta(o.delta));
            if (o.booted) ShowBootCard(o.boot);
            if (o.tone == Tone.Bad) StartCoroutine(UiAnim.Shake(sheet, 14f, 0.35f));
            if (o.action == ActionId.PowerOff) HideBootCard();
        }

        IEnumerator FloatDelta(int delta)
        {
            var t = Txt(safe, delta.ToString(), 64, delta < 0 ? Red : Green, TextAnchor.MiddleCenter, Face.Mono);
            Outlined(t, Navy, 4f);
            Place(t.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-170, -130), new Vector2(200, 70));
            var g = t.gameObject.AddComponent<CanvasGroup>();
            for (float e = 0; e < 1.1f; e += Time.unscaledDeltaTime)
            {
                t.rectTransform.anchoredPosition = new Vector2(-170, -130 - e * 70f);
                g.alpha = 1f - Mathf.Clamp01((e - 0.5f) / 0.6f);
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ---- dock actions ----

        void OnPower()
        {
            var session = app.session;
            if (session == null) return;
            app.Perform(session.sim.running ? ActionId.PowerOff : ActionId.PowerOn, PartId.PowerButton);
        }

        void OnHint()
        {
            if (app.Hint(out var text, out var cost))
            {
                ShowModal(card =>
                {
                    Txt(card, "PISTA " + app.session.hintsUsed + " DE " + app.level.hints.Length, 26, Accent, TextAnchor.MiddleLeft, Face.Mono);
                    Txt(card, text, 40, Ink, TextAnchor.UpperLeft);
                    Txt(card, "−" + cost + " puntos", 28, Muted, TextAnchor.MiddleLeft, Face.Mono);
                    var ok = Btn(card, "Ok", "Entendido", 38, Accent, Navy, 40, CloseModal, null, Face.Title);
                    Le(ok.gameObject, -1, 112);
                });
            }
            else ShowToast("Ya usaste todas las pistas de este caso.", Tone.Info);
        }

        // ---- toast and boot card ----

        void ShowBubble(string text)
        {
            if (app.screen != AppScreen.Play || bubble == null) return;
            var def = app.level;
            bubbleAvatar.GetComponent<Image>().color = Hex2(def.customerColor);
            bubbleInitial.text = def.customerName.Substring(0, 1);
            bubbleText.text = text;
            if (bubbleRun != null) StopCoroutine(bubbleRun);
            bubbleRun = StartCoroutine(BubbleRoutine());
        }

        IEnumerator BubbleRoutine()
        {
            StartCoroutine(UiAnim.Pop(bubble, 0.9f, 0.3f));
            yield return UiAnim.Fade(bubbleGroup, 1f, 0.2f);
            yield return new WaitForSecondsRealtime(4.2f);
            yield return UiAnim.Fade(bubbleGroup, 0f, 0.4f);
        }

        void ShowToast(string text, Tone tone)
        {
            if (app.screen != AppScreen.Play && app.screen != AppScreen.Levels && app.screen != AppScreen.Home) return;
            toast.SetAsLastSibling();
            toastText.text = text;
            toastBar.color = ToneColor(tone);
            if (toastRun != null) StopCoroutine(toastRun);
            toastRun = StartCoroutine(ToastRoutine(2.6f + text.Length * 0.03f));
        }

        IEnumerator ToastRoutine(float hold)
        {
            bootCard.gameObject.SetActive(false);
            toastGroup.alpha = 0f;
            StartCoroutine(UiAnim.Slide(toast, new Vector2(0, -340), new Vector2(0, -400), 0.3f));
            yield return UiAnim.Fade(toastGroup, 1f, 0.2f);
            yield return new WaitForSecondsRealtime(hold);
            yield return UiAnim.Fade(toastGroup, 0f, 0.35f);
            bootCard.gameObject.SetActive(true);
        }

        void HideBootCard()
        {
            if (bootRun != null) StopCoroutine(bootRun);
            bootGroup.alpha = 0f;
        }

        void ShowBootCard(BootInfo info)
        {
            if (bootRun != null) StopCoroutine(bootRun);
            if (toastRun != null) StopCoroutine(toastRun);
            toastGroup.alpha = 0f;
            bootCard.gameObject.SetActive(true);
            Clear(bootCard);
            VGroupOnce(bootCard);
            Color tone = info.Good ? Green : info.kind == BootKind.NoSignal || info.kind == BootKind.OkSingleChannel || info.kind == BootKind.OkHot ? Hex(0xC27A00) : Red;
            string title = info.kind switch
            {
                BootKind.Ok => "Arranque correcto",
                BootKind.OkHot => "Arranca, pero caliente",
                BootKind.OkSingleChannel => "Arranca en canal único",
                BootKind.NoSignal => "Enciende, sin imagen",
                BootKind.Beeps => "Pitidos al arrancar",
                BootKind.Overheat => "Se sobrecalienta",
                BootKind.ButtonDead => "El botón no responde",
                _ => "No enciende",
            };
            Txt(bootCard, "RESULTADO DE LA PRUEBA", 22, Muted, TextAnchor.MiddleLeft, Face.Mono);
            Txt(bootCard, title, 46, tone, TextAnchor.MiddleLeft, Face.Title);
            Txt(bootCard, info.text, 31, Ink, TextAnchor.UpperLeft);
            var dots = new List<Image>();
            if (!string.IsNullOrEmpty(info.beeps))
            {
                var row = Node("Beeps", bootCard);
                Le(row.gameObject, -1, 70);
                HGroup(row, 14, null, TextAnchor.MiddleLeft);
                foreach (char c in info.beeps)
                {
                    var dot = Box(row, "Beep", Line, UiKit.Rounded, 20);
                    Le(dot.gameObject, c == 'l' ? 120 : 40, 40);
                    dots.Add(dot.GetComponent<Image>());
                }
                Txt(bootCard, "Corto = pitido breve · largo = pitido largo", 24, Muted, TextAnchor.MiddleLeft);
            }
            bootRun = StartCoroutine(BootRoutine(dots, info.beeps ?? "", tone));
        }

        void VGroupOnce(RectTransform rt)
        {
            var v = rt.GetComponent<VerticalLayoutGroup>();
            if (v == null) v = VGroup(rt, 8, new RectOffset(46, 40, 26, 30));
            else v.padding = new RectOffset(46, 40, 26, 30);
        }

        IEnumerator BootRoutine(List<Image> dots, string pattern, Color tone)
        {
            bootGroup.alpha = 0f;
            StartCoroutine(UiAnim.Slide(bootCard, new Vector2(0, -340), new Vector2(0, -400), 0.3f));
            yield return UiAnim.Fade(bootGroup, 1f, 0.2f);
            for (int i = 0; i < dots.Count; i++)
            {
                dots[i].color = Red;
                float len = pattern[i] == 'l' ? 0.45f : 0.12f;
                yield return new WaitForSecondsRealtime(len);
                dots[i].color = Amber;
                yield return new WaitForSecondsRealtime(0.12f);
            }
            yield return new WaitForSecondsRealtime(dots.Count > 0 ? 6f : 5f);
            yield return UiAnim.Fade(bootGroup, 0f, 0.4f);
        }
    }
}
