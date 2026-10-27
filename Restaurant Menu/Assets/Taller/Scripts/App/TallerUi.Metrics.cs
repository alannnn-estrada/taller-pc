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
                Txt(card, "Responde con sinceridad: no hay respuestas malas. Sirve para medir si el juego ayuda.", 32, Muted, TextAnchor.UpperLeft);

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

        bool resetArmed;

        /// <summary>Progress and the measures from the proposal, plus a CSV export for the test sessions.</summary>
        void ShowResults()
        {
            ShowModal(card =>
            {
                var latest = Metrics.Latest();
                Txt(card, "MIS RESULTADOS", 60, Ink, TextAnchor.MiddleLeft, Face.Title);

                var conf = Box(card, "Confidence", PanelHi, UiKit.Rounded, 24);
                Sticker(conf.GetComponent<Image>(), 3.5f, 0f);
                VGroup(conf, 4, new RectOffset(30, 30, 22, 24));
                Txt(conf, "CONFIANZA PARA ABRIR UNA PC (1 A 5)", 20, Accent, TextAnchor.MiddleLeft, Face.Mono);
                int before = Metrics.ConfidenceBefore, after = Metrics.ConfidenceAfter;
                string text = (before > 0 ? before.ToString() : "—") + "  →  " + (after > 0 ? after.ToString() : "—");
                if (before > 0 && after > 0) text += "   (" + (after - before >= 0 ? "+" : "") + (after - before) + ")";
                Txt(conf, text, 64, Ink, TextAnchor.MiddleLeft, Face.Title);

                int solved = latest.Count;
                int unaided = latest.Count(r => r.Unaided);
                float faults = solved == 0 ? 0 : (float)latest.Average(r => r.faults);
                Stat(card, "Casos resueltos", solved + " de " + Levels.All.Length);
                Stat(card, "Sin la respuesta completa", solved == 0 ? "—" : unaided + " de " + solved);
                Stat(card, "Fallos de seguridad (promedio)", solved == 0 ? "—" : faults.ToString("0.0"));
                var first = latest.FirstOrDefault(r => r.level == 1);
                Stat(card, "Tiempo del primer caso", first == null ? "—" : Clock(first.seconds));

                foreach (var r in latest)
                    Txt(card, "Caso " + r.level + " · " + r.stars + "★ · " + Clock(r.seconds) + " · " + r.faults + " fallos · " + r.hints + " pistas", 26, Muted, TextAnchor.MiddleLeft);

                var buttons = Node("Buttons", card);
                Le(buttons.gameObject, -1, 104);
                HGroup(buttons, 14, null, TextAnchor.MiddleCenter, true);
                var survey = Btn(buttons, "Survey", after > 0 ? "Repetir encuesta" : "Encuesta final", 32, Amber, Ink, 26, () => { CloseModal(); ShowSurvey(false, ShowResults); }, null, Face.BodyBold);
                Le(survey.gameObject, -1, -1, 1);
                var copy = Btn(buttons, "Copy", "Copiar datos", 32, Accent, Chalk, 26, () =>
                {
                    GUIUtility.systemCopyBuffer = Metrics.Csv();
                    ShowToast("Datos copiados (CSV). Pégalos en un mensaje o una hoja.", Tone.Good);
                }, null, Face.BodyBold);
                Le(copy.gameObject, -1, -1, 1);

                resetArmed = false;
                Button reset = null;
                reset = Btn(card, "Reset", "Nuevo participante (borra los datos)", 28, Color.clear, Red, 26, () =>
                {
                    if (!resetArmed)
                    {
                        resetArmed = true;
                        reset.GetComponentInChildren<Text>().text = "¿Seguro? Toca otra vez";
                        return;
                    }
                    Metrics.Reset();
                    app.ResetProgress();
                    CloseModal();
                    RefreshHome();
                    ShowToast("Datos borrados.", Tone.Info);
                });
                Le(reset.gameObject, -1, 80);
                Txt(card, Metrics.FilePath, 18, Muted, TextAnchor.MiddleCenter, Face.Mono);

                var close = Btn(card, "Close", "CERRAR", 36, Accent, Chalk, 30, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 104);
            });
        }

        void Stat(Transform parent, string label, string value)
        {
            var row = Node("Stat", parent);
            Le(row.gameObject, -1, 54);
            HGroup(row, 12, null, TextAnchor.MiddleLeft);
            Le(Txt(row, label, 32, Ink, TextAnchor.MiddleLeft).gameObject, -1, -1, 1);
            Txt(row, value, 34, Accent, TextAnchor.MiddleRight, Face.Mono);
        }
    }
}
