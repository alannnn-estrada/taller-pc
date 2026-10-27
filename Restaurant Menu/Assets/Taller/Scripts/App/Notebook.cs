using System.Linq;
using UnityEngine;

namespace Taller
{
    /// <summary>The player's notebook: every part touched at least once gets a page to review later.</summary>
    public static class Notebook
    {
        const string Pref = "taller.notebook";

        static int Bit(PartId part) => 1 << (int)PartInfo.Canon(part);

        public static bool Has(PartId part) => (PlayerPrefs.GetInt(Pref, 0) & Bit(part)) != 0;

        public static int Count => PartInfo.Pages.Count(Has);

        public static bool Complete => Count == PartInfo.Pages.Length;

        /// <summary>Returns true when this is the first time the part is seen.</summary>
        public static bool Mark(PartId part)
        {
            if (Has(part)) return false;
            PlayerPrefs.SetInt(Pref, PlayerPrefs.GetInt(Pref, 0) | Bit(part));
            return true;
        }

        public static void Reset() => PlayerPrefs.DeleteKey(Pref);
    }
}
