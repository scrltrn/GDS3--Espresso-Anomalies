using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Art Bible & Single Color Source for Night Shift: Espresso & Anomalies.
    /// Style: "Cel-shaded midnight café: crisp 3-band toon ramps, warm espresso-amber interior lamps against cold rainy midnight blue outside."
    /// </summary>
    public static class CafePalette
    {
        // Environment & Architecture
        public static readonly Color FloorWalnut      = Hex("#4A3426");
        public static readonly Color FloorTileDark    = Hex("#352720");
        public static readonly Color WallCreamPlaster = Hex("#DEC8AA");
        public static readonly Color WallWainscotOak  = Hex("#6A4832");
        public static readonly Color CeilingTimber    = Hex("#3B2A20");
        public static readonly Color CounterMahogany  = Hex("#734930");
        public static readonly Color CounterTopSlate  = Hex("#2E343E");
        public static readonly Color BaseboardTrim    = Hex("#2D1F18");
        public static readonly Color OutsideStreet    = Hex("#161D2B");

        // Props & Coffee Machines
        public static readonly Color MachineCrimson   = Hex("#A63A32");
        public static readonly Color MachineSteel     = Hex("#B5C0CC");
        public static readonly Color MachineDarkMetal = Hex("#2A3038");
        public static readonly Color MachineBrass     = Hex("#DA9D3A");
        public static readonly Color CeramicCream     = Hex("#F3E7D3");
        public static readonly Color EspressoLiquid   = Hex("#3A1F12");
        public static readonly Color CremaGold        = Hex("#C9853B");
        public static readonly Color SteamedMilk      = Hex("#F7EFE2");
        public static readonly Color MidnightDripBrew = Hex("#1C1314");
        public static readonly Color CorkboardTan     = Hex("#9E7348");
        public static readonly Color NotePaperWarm    = Hex("#F2E5C6");
        public static readonly Color ClipboardWood    = Hex("#875B3B");

        // Lighting, Sky & Shadows (Never pure black)
        public static readonly Color ShadowMidnight   = Hex("#1E2638");
        public static readonly Color SkyTopNight      = Hex("#0B111E");
        public static readonly Color SkyHorizonRain   = Hex("#1A263B");
        public static readonly Color SkyGroundBounce  = Hex("#171215");
        public static readonly Color WarmLampLight    = Hex("#FFDCA8");
        public static readonly Color RainMoonLight    = Hex("#7E9EC9");
        public static readonly Color NeonCoral        = Hex("#FF4F79");
        public static readonly Color NeonCyan         = Hex("#3CD6E6");
        public static readonly Color RainStreak       = Hex("#8FB4DC");

        // UI & Feedback Accents
        public static readonly Color UiPanelDark      = Hex("#1B1514");
        public static readonly Color UiPanelCard      = Hex("#2A211F");
        public static readonly Color UiScrim          = new Color(0.08f, 0.06f, 0.08f, 0.82f);
        public static readonly Color UiTextCream      = Hex("#F5E8D3");
        public static readonly Color UiTextMuted      = Hex("#B8A58E");
        public static readonly Color AccentAmber      = Hex("#F2AA3C");
        public static readonly Color ValidMint        = Hex("#4BB884");
        public static readonly Color WarningOrange    = Hex("#E87A35");
        public static readonly Color AlertCrimson     = Hex("#DF3B3B");
        public static readonly Color IdCardPaper      = Hex("#EFE4CE");
        public static readonly Color IdCardHeader     = Hex("#2C3E54");
        public static readonly Color IdCardInk        = Hex("#221E1D");

        // Patron Skin & Outfit Palettes
        public static readonly Color SkinWarmLight    = Hex("#E8BE9E");
        public static readonly Color SkinOlive        = Hex("#CFA07A");
        public static readonly Color SkinDeepWarm     = Hex("#8D5B3E");
        public static readonly Color SkinPale         = Hex("#F0D1BA");

        public static readonly Color OutfitSage       = Hex("#557A66");
        public static readonly Color OutfitTrench     = Hex("#3D4654");
        public static readonly Color OutfitTerracotta = Hex("#C46345");
        public static readonly Color OutfitTweed      = Hex("#78614B");
        public static readonly Color HairEspresso     = Hex("#2B1E19");
        public static readonly Color HairSilver       = Hex("#C5C9D1");
        public static readonly Color HairAuburn       = Hex("#7D3828");
        public static readonly Color CobaltAccent     = Hex("#3B66A8");

        private static readonly Dictionary<int, Material> RuntimeMatCache = new Dictionary<int, Material>();
        private static Shader _cachedToonShader;

        public static Color Hex(string hex, float alpha = 1f)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
            {
                c.a = alpha;
                return c;
            }
            return new Color(0.85f, 0.75f, 0.6f, alpha);
        }

        public static Shader GetToonShader()
        {
            if (_cachedToonShader == null)
            {
                _cachedToonShader = Shader.Find("NightShift/CafeToon");
            }
            if (_cachedToonShader == null)
            {
                _cachedToonShader = Shader.Find("Universal Render Pipeline/Simple Lit");
            }
            return _cachedToonShader;
        }

        public static Material GetToonMaterial(Color baseColor, float emissionStrength = 0f, Color? emissionOverride = null)
        {
            Color em = emissionStrength > 0.001f ? (emissionOverride ?? baseColor) * emissionStrength : Color.black;
            int key = HashColor(baseColor) ^ (HashColor(em) * 397);

            if (RuntimeMatCache.TryGetValue(key, out Material existing) && existing != null)
            {
                return existing;
            }

            Shader shader = GetToonShader();
            var mat = new Material(shader)
            {
                name = $"ToonMat_{ColorUtility.ToHtmlStringRGB(baseColor)}"
            };
            mat.SetColor("_BaseColor", baseColor);
            mat.SetColor("_ShadowColor", ShadowMidnight);
            mat.SetColor("_RimColor", new Color(AccentAmber.r, AccentAmber.g, AccentAmber.b, 0.18f));
            mat.SetColor("_EmissionColor", em);
            RuntimeMatCache[key] = mat;
            return mat;
        }

        private static int HashColor(Color c)
        {
            int r = Mathf.RoundToInt(c.r * 255f);
            int g = Mathf.RoundToInt(c.g * 255f);
            int b = Mathf.RoundToInt(c.b * 255f);
            int a = Mathf.RoundToInt(c.a * 100f);
            return (r << 24) ^ (g << 16) ^ (b << 8) ^ a;
        }
    }
}
