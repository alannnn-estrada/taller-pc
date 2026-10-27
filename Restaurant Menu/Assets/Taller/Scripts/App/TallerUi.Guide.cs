using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    /// <summary>
    /// The pointing hand of the first game: it shows where to turn the PC, which piece to touch, which button to press and which tool to pick.
    /// It works on any view (table or marker) because it follows the part's position on screen.
    /// </summary>
    public partial class TallerUi
    {
        RectTransform guideHand, guideLabelBox;
        Text guideLabel;
        Vector2 guideTarget, guideSmoothed;
        string guideText;

        void BuildGuide()
        {
            guideHand = Node("GuideHand", canvasRt);
            guideHand.sizeDelta = new Vector2(150, 150);
            guideHand.pivot = new Vector2(0.5f, 1f);
            var ring = Box(guideHand, "Ring", WithAlpha(Accent, 0.35f), UiKit.Circle);
            ring.anchorMin = ring.anchorMax = new Vector2(0.5f, 1f);
            ring.sizeDelta = new Vector2(120, 120);
            ring.anchoredPosition = Vector2.zero;
            var icon = Icon(guideHand, Icons.Hand, Chalk, 130);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            icon.rectTransform.pivot = new Vector2(0.5f, 1f);
            icon.rectTransform.sizeDelta = new Vector2(130, 130);
            icon.rectTransform.anchoredPosition = new Vector2(0, 34);
            Sticker(icon, 4f, 0f);
            guideLabelBox = Box(guideHand, "Label", Amber, UiKit.Rounded, 18);
            Sticker(guideLabelBox.GetComponent<Image>(), 3.5f, 4f);
            guideLabelBox.anchorMin = guideLabelBox.anchorMax = new Vector2(0.5f, 0f);
            guideLabelBox.pivot = new Vector2(0.5f, 1f);
            guideLabelBox.sizeDelta = new Vector2(400, 66);
            guideLabelBox.anchoredPosition = new Vector2(0, -110);
            guideLabel = Txt(guideLabelBox, "", 28, Ink, TextAnchor.MiddleCenter, Face.BodyBold);
            Stretch(guideLabel.rectTransform);
            guideHand.gameObject.SetActive(false);
            foreach (var graphic in guideHand.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }

        Vector2 ToCanvas(Vector3 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPoint, null, out var local);
            return local;
        }

        bool ButtonCenter(string name, out Vector2 local)
        {
            foreach (var s in Selectable.allSelectablesArray)
            {
                if (s.name != name || !s.gameObject.activeInHierarchy) continue;
                var rt = (RectTransform)s.transform;
                local = (Vector2)canvasRt.InverseTransformPoint(rt.TransformPoint(rt.rect.center));
                return true;
            }
            local = default;
            return false;
        }

        /// <summary>Decides what the hand should show now: a screen position and a few words, or nothing.</summary>
        bool GuideTarget(out Vector2 at, out string text, out bool swipe)
        {
            at = default;
            text = null;
            swipe = false;
            if (!app.GuideOn || app.screen != AppScreen.Play || app.session == null) return false;
            bool modalOpen = modalRoot.gameObject.activeSelf && modalGroup.blocksRaycasts;

            if (app.Scrubbing)
            {
                var cam = app.pc.viewCamera;
                if (cam == null) return false;
                var p = cam.WorldToScreenPoint(app.pc.WorldAnchor(app.ScrubPart.Value));
                at = ToCanvas(p) + new Vector2(Mathf.Sin(Time.unscaledTime * 5f) * 110f, 0);
                text = "Frota con el dedo";
                swipe = true;
                return true;
            }

            var task = app.CurrentTaskDef;
            if (modalOpen)
            {
                if (task != null && task.auto.Length > 0 && task.auto[0].action == ActionId.Clean && ButtonCenter("Tool_CompressedAir", out at))
                {
                    text = "Aire comprimido";
                    return true;
                }
                return false;
            }

            if (!app.OrbitedOnce && app.level.number == 1 && !app.selected.HasValue && app.session.TasksDone == 0)
            {
                at = new Vector2(Mathf.Sin(Time.unscaledTime * 2.2f) * 220f, 80f);
                text = "Arrastra para girar la PC";
                swipe = true;
                return true;
            }
            if (task == null) return false;

            bool rearPart = task.part == PartId.PsuSwitch || task.part == PartId.VideoCable;
            if (rearPart && !app.rig.ViewIsRear && !app.selected.HasValue && ButtonCenter("View2", out at))
            {
                text = "Mira por detrás";
                return true;
            }

            if (app.selected == task.part && task.auto.Length > 0)
            {
                string button = "Act_" + task.auto[0].action;
                if (task.auto[0].action == ActionId.PowerOn) button = "Power";
                if (ButtonCenter(button, out at)) { text = "Pulsa aquí"; return true; }
                if (task.auto[0].action == ActionId.RamPress && ButtonCenter("Act_RamOpenClips", out at)) { text = "Primero esto"; return true; }
                return false;
            }
            if (task.auto.Length > 0 && task.auto[0].action == ActionId.PowerOn && ButtonCenter("Power", out at))
            {
                text = "Pulsa «Encender»";
                return true;
            }
            if (!app.selected.HasValue || app.selected != task.part)
            {
                var cam = app.pc.viewCamera;
                if (cam == null) return false;
                var screen = cam.WorldToScreenPoint(app.pc.WorldAnchor(task.part));
                if (screen.z <= 0f) return false;
                at = ToCanvas(screen);
                text = "Toca esta pieza";
                return true;
            }
            return false;
        }

        void UpdateGuide()
        {
            if (guideHand == null) return;
            bool show = GuideTarget(out var at, out var text, out var swipe);
            if (guideHand.gameObject.activeSelf != show) guideHand.gameObject.SetActive(show);
            if (!show) return;
            guideSmoothed = Vector2.Lerp(guideSmoothed, at, 1f - Mathf.Exp(-(swipe ? 14f : 7f) * Time.unscaledDeltaTime));
            float bob = swipe ? 0f : Mathf.Sin(Time.unscaledTime * 6f) * 10f;
            guideHand.anchoredPosition = guideSmoothed + new Vector2(0, -bob);
            guideHand.SetAsLastSibling();
            float half = canvasRt.rect.width / 2f - guideLabelBox.sizeDelta.x / 2f - 12f;
            guideLabelBox.anchoredPosition = new Vector2(Mathf.Clamp(guideHand.anchoredPosition.x, -half, half) - guideHand.anchoredPosition.x, guideLabelBox.anchoredPosition.y);
            if (text != guideText)
            {
                guideText = text;
                guideLabel.text = text;
            }
        }
    }
}
