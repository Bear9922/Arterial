using ThunderRoad;

namespace Arterial
{
    /// <summary>The page in the book (Mods > Arterial). The game fills these in and remembers them.</summary>
    public static class Settings
    {
        [ModOption("Mod enabled", "Off: wounds bleed as they do in the normal game.", nameof(OnOff), order = 0, saveValue = true)]
        public static bool ModEnabled = true;

        [ModOptionSlider, ModOption("Spurt strength", "How much blood a spurt throws, and how far.", nameof(Amounts), order = 1, saveValue = true)]
        public static float Strength = 1f;

        [ModOptionSlider, ModOption("Bleeding duration", "How long wounds bleed. At 100% one open artery runs dry in about 50 seconds. Longer also means a slower death.", nameof(Amounts), order = 2, saveValue = true)]
        public static float Duration = 1f;

        [ModOptionSlider, ModOption("Blood loss damage", "How much open arteries weaken and hurt enemies. 100% kills even an unhurt enemy once the blood runs out. Off: bleeding only shows, and nobody clutches their neck or kneels.", nameof(Damages), order = 3, saveValue = true)]
        public static float Damage = 1f;

        public static ModOptionBool[] OnOff() => new[] { new ModOptionBool("Off", false), new ModOptionBool("On", true) };

        public static ModOptionFloat[] Amounts() => Steps(1);

        public static ModOptionFloat[] Damages() => Steps(0);

        // Quarter steps up to 200%.
        private static ModOptionFloat[] Steps(int first)
        {
            var values = new ModOptionFloat[9 - first];
            for (int i = 0; i < values.Length; i++)
            {
                int step = first + i;
                values[i] = new ModOptionFloat(step == 0 ? "Off" : 25 * step + "%", 0.25f * step);
            }
            return values;
        }
    }
}
