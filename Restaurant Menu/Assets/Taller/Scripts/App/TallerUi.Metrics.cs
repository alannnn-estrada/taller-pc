using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    public partial class TallerUi
    {
        static readonly string[] ConfidenceLabels = { "Nada", "Poco", "Regular", "Bastante", "Mucho" };

        /// <summary>The 1 to 5 confidence question from the proposal, asked before the first case and after the last.</summary>
        void ShowSurvey(bool before, Action then = null)
        {
            ShowModal(card =>
            {
                Txt(card, before ? "ANTES DE EMPEZAR" : "AL TERMINAR", 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
                Txt(card, "¿Qué tan seguro te sientes para abrir y revisar tu PC?", 54, Ink, TextAnchor.UpperLeft, Face.Title);
                Txt(card, "Responde con sinceridad: no hay respuestas malas. Sirve para medir si la app ayuda.", 32, Muted, TextAnchor.UpperLeft);

                var row = Node("Scale", card);
                Le(row.gameObject, -1, 190);
                HGroup(row, 12, null, TextAnchor.MiddleCenter, true);
                var colors = new[] { Red, Hex(0xF28C4B), Amber, Hex(0x9BC46A), Green };
                for (int i = 0; i < 5; i++)
                {
                    int value = i + 1;
                    var b = Btn(row, "Rate" + value, "", 30, colors[i], Ink, 22, () =>
                    {
                        Metrics.SetConfidence(before, value);
                        CloseModal();
                        then?.Invoke();
                    });
                    Le(b.gameObject, -1, -1, 1);
                    var col = Node("Col", b.GetComponent<RectTransform>());
                    Stretch(col);
                    VGroup(col, 0, new RectOffset(0, 0, 18, 8), TextAnchor.MiddleCenter);
                    Txt(col, value.ToString(), 80, Ink, TextAnchor.MiddleCenter, Face.Title);
                    var label = Txt(col, ConfidenceLabels[i], 24, Ink, TextAnchor.MiddleCenter, Face.BodyBold);
                    label.horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                var skip = Btn(card, "Skip", "Omitir", 32, Color.clear, Muted, 30, () => { CloseModal(); then?.Invoke(); });
                Le(skip.gameObject, -1, 84);
            });
        }

        IEnumerator DelayedSurvey()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            if (app.screen == AppScreen.Result) ShowSurvey(false);
        }

        static string Clock(float seconds) => ((int)seconds / 60) + ":" + ((int)seconds % 60).ToString("00");

        // ---- general results screen, always reachable from the home screen ----

        RectTransform statsBody;
        bool resetArmed;

        void BuildStats()
        {
            var s = NewScreen(AppScreen.Stats, canvasRt);
            var bg = Box(s.rt, "Bg", Wall);
            Stretch(bg);
            var sf = Node("Safe", s.rt);
            sf.anchorMin = safe.anchorMin;
            sf.anchorMax = safe.anchorMax;
            sf.offsetMin = sf.offsetMax = Vector2.zero;
            BackButton(sf, () => app.ShowHome());
            var title = Txt(sf, "RESULTADOS", 84, Chalk, TextAnchor.MiddleLeft, Face.Title);
            Outlined(title, Navy, 6f, 8f);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(170, -22), new Vector2(800, 110));
            var sub = Txt(sf, "Tu progreso y cómo vas aprendiendo.", 36, Chalk, TextAnchor.MiddleLeft, Face.BodyBold);
            Outlined(sub, Navy, 3f);
            Place(sub.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(172, -118), new Vector2(800, 54));
            var scroll = ScrollList(sf, "List", out statsBody, 28, new RectOffset(36, 36, 24, 110));
            Fill(scroll, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0, -200));
        }

        RectTransform StatCard(string label, float tilt = 0f)
        {
            var card = Box(statsBody, "Card", Panel, UiKit.Rounded, 34);
            Sticker(card.GetComponent<Image>(), 5f, 10f);
            VGroup(card, 14, new RectOffset(38, 38, 30, 34));
            card.localEulerAngles = new Vector3(0, 0, tilt);
            Txt(card, label, 22, Accent, TextAnchor.MiddleLeft, Face.Mono);
            return card;
        }

        void RefreshStats()
        {
            Clear(statsBody);
            var latest = Metrics.Latest();
            int solved = latest.Count;
            int total = Levels.All.Length;
            int stars = app.TotalStars;

            // progress
            var progress = StatCard("PROGRESO", -0.3f);
            var big = Node("Big", progress);
            Le(big.gameObject, -1, 110);
            HGroup(big, 20, null, TextAnchor.MiddleLeft);
            Sticker(Icon(big, Icons.Star, Amber, 96), 4f, 0f);
            Txt(big, stars + " / " + total * 3, 84, Ink, TextAnchor.MiddleLeft, Face.Title);
            var track = Box(progress, "Track", Line, UiKit.Rounded, 14);
            Sticker(track.GetComponent<Image>(), 3.5f, 0f);
            Le(track.gameObject, -1, 30);
            var fill = Box(track, "Fill", Green, UiKit.Rounded, 14);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Max(0.04f, stars / (float)(total * 3)), 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Txt(progress, solved + " de " + total + " casos resueltos", 32, Muted, TextAnchor.MiddleLeft);

            // confidence
            var conf = StatCard("TU CONFIANZA PARA ABRIR UNA PC", 0.3f);
            int before = Metrics.ConfidenceBefore, after = Metrics.ConfidenceAfter;
            var row = Node("Row", conf);
            Le(row.gameObject, -1, 170);
            HGroup(row, 18, null, TextAnchor.MiddleCenter, true);
            ConfidenceBlock(row, "ANTES", before, Accent);
            Icon(row, Icons.Play, Muted, 56);
            ConfidenceBlock(row, "DESPUÉS", after, Green);
            if (before > 0 && after > 0)
            {
                int delta = after - before;
                var pill = Pill(conf, "Delta", delta >= 0 ? Green : Red, 24);
                pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 8, 10);
                Txt(pill, delta == 0 ? "Igual que al inicio" : (delta > 0 ? "+" : "") + delta + (delta > 0 ? " · ¡Vas ganando confianza!" : ""), 30, Chalk, TextAnchor.MiddleCenter, Face.BodyBold);
            }
            string surveyLabel = before == 0 ? "Contestar encuesta de inicio" : after == 0 ? "Contestar encuesta final" : "Repetir encuesta final";
            bool surveyBefore = before == 0;
            var survey = Btn(conf, "Survey", surveyLabel, 30, Amber, Ink, 26, () => ShowSurvey(surveyBefore, RefreshStats), null, Face.BodyBold);
            Le(survey.gameObject, -1, 88);

            // how you play
            var how = StatCard("CÓMO JUEGAS", -0.2f);
            var tiles = Node("Tiles", how);
            Le(tiles.gameObject, -1, 170);
            HGroup(tiles, 14, null, TextAnchor.MiddleCenter, true);
            var first = latest.FirstOrDefault(r => r.level == 1);
            float faults = solved == 0 ? 0 : (float)latest.Average(r => r.faults);
            Tile(tiles, "SIN AYUDA", solved == 0 ? "—" : latest.Count(r => r.Unaided) + "/" + solved, "casos sin la respuesta");
            Tile(tiles, "SEGURIDAD", solved == 0 ? "—" : faults.ToString("0.0"), "fallos por caso");
            Tile(tiles, "CASO 1", first == null ? "—" : Clock(first.seconds), "tiempo");

            // levels
            var cases = StatCard("CASOS", 0.2f);
            foreach (var number in Levels.All.Select(l => l.number))
            {
                var def = app.LevelFor(number);
                var record = latest.FirstOrDefault(r => r.level == number);
                var line = Node("Case" + number, cases);
                Le(line.gameObject, -1, 100);
                HGroup(line, 18, null, TextAnchor.MiddleLeft);
                var badge = Box(line, "Badge", record != null ? Hex2(def.customerColor) : PanelHi, UiKit.Rounded, 18);
                Sticker(badge.GetComponent<Image>(), 3.5f, 0f);
                Le(badge.gameObject, 78, 78);
                Stretch(Txt(badge, number.ToString(), 44, record != null ? Ink : Muted, TextAnchor.MiddleCenter, Face.Title).rectTransform);
                var col = Node("Col", line);
                Le(col.gameObject, -1, -1, 1);
                VGroup(col, 0, null, TextAnchor.MiddleLeft);
                Txt(col, def.title, 34, record != null ? Ink : Muted, TextAnchor.MiddleLeft, Face.BodyBold);
                Txt(col, record == null ? "Sin resolver" : Clock(record.seconds) + " · " + record.faults + " fallos" + (record.Unaided ? " · sin ayuda" : ""), 26, Muted, TextAnchor.MiddleLeft);
                var starRow = StarRow(line, record?.stars ?? 0, 40);
                Le(starRow.gameObject, 150, -1);
            }

            // badges
            var badges = StatCard("INSIGNIAS", -0.25f);
            var grid = Node("Badges", badges);
            Le(grid.gameObject, -1, 200);
            HGroup(grid, 12, null, TextAnchor.MiddleCenter, true);
            BadgeTile(grid, Icons.Shield, "Seguro", solved > 0 && latest.All(r => r.faults == 0));
            BadgeTile(grid, Icons.Eye, "Sin trampas", Metrics.Records.Any(r => r.Unaided && r.stars == 3));
            BadgeTile(grid, Icons.Bulb, "Rápido", Metrics.Records.Any(r => r.seconds < 180f));
            BadgeTile(grid, Icons.Star, "Maestro", solved == total);

            var grid2 = Node("Badges2", badges);
            Le(grid2.gameObject, -1, 200);
            HGroup(grid2, 12, null, TextAnchor.MiddleCenter, true);
            BadgeTile(grid2, Icons.Book, "Libreta", Notebook.Complete);
            BadgeTile(grid2, Icons.Cube, "Taller lleno", stars >= Unlocks.Items[Unlocks.Items.Length - 1].stars);

            // the workshop fills up with stars
            var shop = StatCard("TU TALLER", 0.2f);
            foreach (var item in Unlocks.Items)
            {
                bool has = stars >= item.stars;
                var line = Node("Item", shop);
                Le(line.gameObject, -1, 64);
                HGroup(line, 16, null, TextAnchor.MiddleLeft, false, false);
                Icon(line, has ? Icons.Check : Icons.Lock, has ? Green : Muted, 40);
                Le(Txt(line, item.name, 34, has ? Ink : Muted, TextAnchor.MiddleLeft, Face.BodyBold).gameObject, -1, -1, 1);
                Txt(line, has ? "en tu taller" : item.stars + " ★", 24, Muted, TextAnchor.MiddleRight, Face.Mono);
            }
            var colours = Btn(shop, "ThemesBtn", "Colores del taller", 32, Amber, Ink, 26, ShowThemes, null, Face.BodyBold);
            Le(colours.gameObject, -1, 92);

            // evaluator tools, kept out of the way
            var tools = Node("Tools", statsBody);
            Le(tools.gameObject, -1, 90);
            HGroup(tools, 18, null, TextAnchor.MiddleCenter, true);
            var export = Btn(tools, "Export", "Exportar datos", 28, Color.clear, Chalk, 24, () =>
            {
                GUIUtility.systemCopyBuffer = Metrics.Csv();
                ShowToast("Datos copiados (CSV).", Tone.Good);
            });
            Outlined(export.GetComponentInChildren<Text>(), Navy, 2.5f);
            Le(export.gameObject, -1, -1, 1);
            resetArmed = false;
            Button reset = null;
            reset = Btn(tools, "Reset", "Nuevo participante", 28, Color.clear, Chalk, 24, () =>
            {
                if (!resetArmed)
                {
                    resetArmed = true;
                    reset.GetComponentInChildren<Text>().text = "¿Borrar todo? Toca otra vez";
                    return;
                }
                Metrics.Reset();
                app.ResetProgress();
                RefreshStats();
                ShowToast("Datos borrados.", Tone.Info);
            });
            Outlined(reset.GetComponentInChildren<Text>(), Navy, 2.5f);
            Le(reset.gameObject, -1, -1, 1);
        }

        void ConfidenceBlock(Transform parent, string label, int value, Color color)
        {
            var block = Box(parent, "Block", PanelHi, UiKit.Rounded, 24);
            Sticker(block.GetComponent<Image>(), 3.5f, 0f);
            Le(block.gameObject, -1, -1, 1);
            VGroup(block, 0, new RectOffset(10, 10, 14, 10), TextAnchor.MiddleCenter);
            Txt(block, label, 20, Muted, TextAnchor.MiddleCenter, Face.Mono);
            Txt(block, value > 0 ? value.ToString() : "—", 100, value > 0 ? color : Muted, TextAnchor.MiddleCenter, Face.Title);
        }

        void Tile(Transform parent, string label, string value, string note)
        {
            var tile = Box(parent, "Tile", PanelHi, UiKit.Rounded, 22);
            Sticker(tile.GetComponent<Image>(), 3.5f, 0f);
            Le(tile.gameObject, -1, -1, 1);
            VGroup(tile, 0, new RectOffset(8, 8, 14, 10), TextAnchor.MiddleCenter);
            Txt(tile, label, 18, Accent, TextAnchor.MiddleCenter, Face.Mono);
            Txt(tile, value, 60, Ink, TextAnchor.MiddleCenter, Face.Title);
            var n = Txt(tile, note, 24, Muted, TextAnchor.MiddleCenter);
            n.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        void BadgeTile(Transform parent, Sprite icon, string label, bool earned)
        {
            var tile = Node("Badge", parent);
            Le(tile.gameObject, -1, -1, 1);
            VGroup(tile, 6, null, TextAnchor.MiddleCenter);
            var disc = Box(tile, "Disc", earned ? Amber : Line, UiKit.Circle);
            Sticker(disc.GetComponent<Image>(), 4f, earned ? 5f : 0f);
            Le(disc.gameObject, 120, 120);
            var ic = Icon(disc, earned ? icon : Icons.Lock, earned ? Ink : Muted, 62);
            ic.rectTransform.sizeDelta = new Vector2(62, 62);
            var t = Txt(tile, label, 26, earned ? Ink : Muted, TextAnchor.MiddleCenter, Face.BodyBold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
        }
    }
}
