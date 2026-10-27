using UnityEngine;
using UnityEngine.UI;
using static Taller.UiH;

namespace Taller
{
    public partial class TallerUi
    {
        /// <summary>Every part the player has touched, with what it does and a practical tip.</summary>
        void ShowNotebook()
        {
            ShowModal(card =>
            {
                card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(44, 44, 40, 40);
                Txt(card, "MI LIBRETA", 60, Ink, TextAnchor.MiddleCenter, Face.Title);
                Txt(card, Notebook.Count + " de " + PartInfo.Pages.Length + " piezas anotadas.", 28, Muted, TextAnchor.MiddleCenter);
                int known = Notebook.Count, missing = PartInfo.Pages.Length - known;
                var scroll = ScrollList(card, "NotebookList", out var list, 14, new RectOffset(0, 0, 6, 10));
                Le(scroll.gameObject, -1, Mathf.Clamp(known * 310 + 170, 260, 1000));
                foreach (var page in PartInfo.Pages)
                {
                    if (!Notebook.Has(page)) continue;
                    var entry = Box(list, "Page_" + page, PanelHi, UiKit.Rounded, 24);
                    Sticker(entry.GetComponent<Image>(), 3.5f, 0f);
                    VGroup(entry, 6, new RectOffset(26, 26, 18, 20), TextAnchor.UpperLeft);
                    Txt(entry, PartInfo.NotebookName(page), 38, Ink, TextAnchor.MiddleLeft, Face.BodyBold);
                    Txt(entry, PartInfo.About(page), 30, Ink, TextAnchor.UpperLeft);
                    Txt(entry, "CONSEJO", 18, Accent, TextAnchor.MiddleLeft, Face.Mono);
                    Txt(entry, PartInfo.Tip(page), 28, Muted, TextAnchor.UpperLeft);
                }
                if (missing > 0)
                {
                    var rest = Box(list, "Missing", Line, UiKit.Rounded, 24);
                    VGroup(rest, 10, new RectOffset(26, 26, 22, 22), TextAnchor.MiddleCenter);
                    var lockRow = Node("Lock", rest);
                    HGroup(lockRow, 14, null, TextAnchor.MiddleCenter, false, false);
                    Icon(lockRow, Icons.Lock, Muted, 44);
                    Txt(lockRow, missing == 1 ? "Falta 1 pieza" : "Faltan " + missing + " piezas", 36, Muted, TextAnchor.MiddleCenter, Face.BodyBold);
                    Txt(rest, known == 0 ? "Empieza un caso y toca las piezas de la PC: cada una se anota aquí con su explicación." : "Sigue tocando piezas en los casos para completar la libreta.", 28, Muted, TextAnchor.MiddleCenter);
                }
                var close = Btn(card, "Close", "Cerrar", 36, Accent, Chalk, 32, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 104);
            });
        }

        /// <summary>The picture on the monitor once the PC works: the customer's own or one earned with stars.</summary>
        void ShowWalls()
        {
            ShowModal(card =>
            {
                int stars = Unlocks.TotalStars;
                Txt(card, "FONDO DEL MONITOR", 52, Ink, TextAnchor.MiddleLeft, Face.Title);
                Txt(card, "Se ve cuando la PC ya funciona. Tienes " + stars + " estrellas.", 30, Muted, TextAnchor.UpperLeft);
                for (int i = 0; i <= Wallpapers.Extras.Length; i++)
                {
                    int index = i;
                    string name = i == 0 ? "Del cliente" : Wallpapers.Extras[i - 1].name;
                    int need = i == 0 ? 0 : Wallpapers.Extras[i - 1].stars;
                    bool open = stars >= need;
                    bool current = Wallpapers.Choice == i;
                    var row = Btn(card, "Wall" + i, "", 30, current ? Hex(0xFFE08A) : PanelHi, Ink, 26, () =>
                    {
                        if (!open) { ShowToast("Te faltan " + (need - stars) + " estrellas.", Tone.Info); return; }
                        Wallpapers.Choose(index);
                        ShowWalls();
                    });
                    Le(row.gameObject, -1, 104);
                    var content = Node("Content", row.GetComponent<RectTransform>());
                    Stretch(content);
                    HGroup(content, 20, new RectOffset(26, 26, 0, 0), TextAnchor.MiddleLeft, false, false);
                    Le(Txt(content, name, 40, open ? Ink : Muted, TextAnchor.MiddleLeft, Face.Title).gameObject, -1, -1, 1);
                    if (!open) Icon(content, Icons.Lock, Muted, 44);
                    Txt(content, current ? "ACTUAL" : open ? "" : need + " ★", 26, current ? Accent : Muted, TextAnchor.MiddleRight, Face.Mono);
                }
                var close = Btn(card, "Close", "LISTO", 38, Accent, Chalk, 32, CloseModal, null, Face.Title);
                Le(close.gameObject, -1, 112);
            });
        }
    }
}
