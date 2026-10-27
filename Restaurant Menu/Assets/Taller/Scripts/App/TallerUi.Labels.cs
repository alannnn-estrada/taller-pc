using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    public partial class TallerUi
    {
        RectTransform labelLayer;
        Image labelsButton;
        readonly Dictionary<PartId, RectTransform> labelChips = new();
        readonly List<(PartId id, Vector2 at, float depth)> labelCandidates = new();
        readonly List<Vector2> labelPlaced = new();

        void BuildLabels(RectTransform screenRoot)
        {
            labelLayer = Node("Labels", screenRoot);
            Stretch(labelLayer);
            labelChips.Clear();
        }

        RectTransform LabelChip(PartId id)
        {
            var chip = Box(labelLayer, "Label_" + id, Panel, UiKit.Rounded, 18);
            Sticker(chip.GetComponent<Image>(), 3f, 4f);
            chip.GetComponent<Image>().raycastTarget = true;
            chip.anchorMin = chip.anchorMax = new Vector2(0.5f, 0.5f);
            chip.pivot = new Vector2(0.5f, 0f);
            HGroup(chip, 0, new RectOffset(18, 18, 6, 8), TextAnchor.MiddleCenter);
            var fit = chip.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = Txt(chip, PartInfo.Short(id), 24, Ink, TextAnchor.MiddleCenter, Face.BodyBold);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var pin = Box(chip, "Pin", Accent, UiKit.Circle);
            Sticker(pin.GetComponent<Image>(), 2.5f, 0f);
            pin.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            pin.anchorMin = pin.anchorMax = new Vector2(0.5f, 0f);
            pin.sizeDelta = new Vector2(20, 20);
            pin.anchoredPosition = new Vector2(0, -20);
            var button = chip.gameObject.AddComponent<Button>();
            button.targetGraphic = chip.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => app.Select(id));
            return labelChips[id] = chip;
        }

        /// <summary>Puts a small name tag over each visible part, skipping tags that would overlap.</summary>
        void UpdateLabels()
        {
            if (labelLayer == null) return;
            bool modalOpen = modalRoot.gameObject.activeSelf && modalGroup.blocksRaycasts;
            bool on = app.LabelsOn;
            if (labelsButton != null) labelsButton.color = on ? Amber : Panel;
            var cam = app.pc != null ? app.pc.viewCamera : null;
            bool show = on && !modalOpen && cam != null && app.screen == AppScreen.Play && app.session != null && !app.Scrubbing;
            if (labelLayer.gameObject.activeSelf != show) labelLayer.gameObject.SetActive(show);
            if (!show) return;

            float top = canvasRt.rect.height / 2f - 270f;
            float bottom = -canvasRt.rect.height / 2f + dockHeight + BottomInset() + (sheet.gameObject.activeSelf ? sheet.rect.height + 14f : 0f) + 90f;
            float half = canvasRt.rect.width / 2f - 90f;
            labelCandidates.Clear();
            foreach (PartId id in System.Enum.GetValues(typeof(PartId)))
            {
                if (app.selected == id || !app.pc.LabelPoint(id, cam.transform.position, out var world)) continue;
                var screen = cam.WorldToScreenPoint(world);
                if (screen.z <= 0f) continue;
                var at = ToCanvas(screen);
                if (at.y > top || at.y < bottom || Mathf.Abs(at.x) > half) continue;
                labelCandidates.Add((id, at, screen.z));
            }
            labelCandidates.Sort((a, b) => a.depth.CompareTo(b.depth));
            labelPlaced.Clear();
            var used = new HashSet<PartId>();
            foreach (var c in labelCandidates)
            {
                bool clash = false;
                foreach (var p in labelPlaced)
                    if (Mathf.Abs(p.x - c.at.x) < 210f && Mathf.Abs(p.y - c.at.y) < 70f) { clash = true; break; }
                if (clash) continue;
                labelPlaced.Add(c.at);
                used.Add(c.id);
                if (!labelChips.TryGetValue(c.id, out var chip)) chip = LabelChip(c.id);
                chip.gameObject.SetActive(true);
                chip.anchoredPosition = c.at + new Vector2(0, 26f);
            }
            foreach (var kv in labelChips)
                if (!used.Contains(kv.Key) && kv.Value.gameObject.activeSelf) kv.Value.gameObject.SetActive(false);
        }
    }
}
