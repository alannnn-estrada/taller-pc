using UnityEngine;

namespace Taller
{
    public struct UnlockItem
    {
        public string key, name;
        public int stars;
    }

    public struct WallTheme
    {
        public string name;
        public int stars;
        public Color wall, pegBase, pegHole;
    }

    /// <summary>The workshop fills up with the stars the player earns: new things on the desk and new wall colours.</summary>
    public static class Unlocks
    {
        public static readonly UnlockItem[] Items =
        {
            new UnlockItem { key = "duck", name = "Patito de hule", stars = 2 },
            new UnlockItem { key = "plant", name = "Planta", stars = 3 },
            new UnlockItem { key = "robot", name = "Robot de cuerda", stars = 5 },
            new UnlockItem { key = "mug", name = "Taza de café", stars = 6 },
            new UnlockItem { key = "floppy", name = "Disquete", stars = 8 },
            new UnlockItem { key = "lamp", name = "Lámpara", stars = 9 },
            new UnlockItem { key = "penguin", name = "Pingüino", stars = 11 },
            new UnlockItem { key = "tools", name = "Herramientas", stars = 12 },
            new UnlockItem { key = "cube", name = "Cubo misterioso", stars = 15 },
            new UnlockItem { key = "trophy", name = "Trofeo del taller", stars = 21 },
        };

        public static readonly WallTheme[] Themes =
        {
            new WallTheme { name = "Taller", stars = 0, wall = Hex(0x2D4F55), pegBase = Hex(0x3B6A70), pegHole = Hex(0x1F3D42) },
            new WallTheme { name = "Mostaza", stars = 6, wall = Hex(0x6B5420), pegBase = Hex(0x8C7230), pegHole = Hex(0x4A3A14) },
            new WallTheme { name = "Ciruela", stars = 12, wall = Hex(0x4A2F55), pegBase = Hex(0x634070), pegHole = Hex(0x2E1B38) },
            new WallTheme { name = "Noche", stars = 18, wall = Hex(0x1B2640), pegBase = Hex(0x2B3A60), pegHole = Hex(0x111A2E) },
        };

        static Color Hex(int rgb) => new(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        public static int TotalStars
        {
            get
            {
                int total = 0;
                for (int i = 1; i <= Levels.All.Length; i++) total += PlayerPrefs.GetInt("taller.stars." + i, 0);
                return total;
            }
        }

        public static bool Has(string key)
        {
            foreach (var item in Items) if (item.key == key) return TotalStars >= item.stars;
            return true;
        }

        public static int ThemeIndex
        {
            get
            {
                int index = Mathf.Clamp(PlayerPrefs.GetInt("taller.theme", 0), 0, Themes.Length - 1);
                return TotalStars >= Themes[index].stars ? index : 0;
            }
        }

        public static void SetTheme(int index) => PlayerPrefs.SetInt("taller.theme", index);

        public static WallTheme Theme => Themes[ThemeIndex];
    }
}
