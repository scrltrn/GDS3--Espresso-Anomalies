// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
namespace NightShift.Brewing
{
    public enum DrinkType
    {
        None = 0,
        Espresso = 1,
        Cappuccino = 2,
        BlackMidnightDrip = 3
    }

    public enum DrinkQuality
    {
        Bad = 0,
        Good = 1,
        Perfect = 2
    }

    [System.Serializable]
    public struct BrewedCup
    {
        public DrinkType Type;
        public DrinkQuality Quality;

        public bool IsValid => Type != DrinkType.None;

        public static BrewedCup Empty => new BrewedCup { Type = DrinkType.None, Quality = DrinkQuality.Good };

        public static string GetDisplayName(DrinkType type)
        {
            switch (type)
            {
                case DrinkType.Espresso: return "Espresso";
                case DrinkType.Cappuccino: return "Cappuccino";
                case DrinkType.BlackMidnightDrip: return "Black Midnight Drip";
                default: return "Empty";
            }
        }

        public static int GetBasePrice(DrinkType type)
        {
            switch (type)
            {
                case DrinkType.BlackMidnightDrip: return 20;
                case DrinkType.Espresso: return 25;
                case DrinkType.Cappuccino: return 35;
                default: return 0;
            }
        }

        public static int GetTipAmount(DrinkQuality quality)
        {
            switch (quality)
            {
                case DrinkQuality.Perfect: return 12;
                case DrinkQuality.Good: return 5;
                default: return 0;
            }
        }
    }
}
