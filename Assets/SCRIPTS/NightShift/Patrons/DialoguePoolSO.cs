// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Brewing;
using UnityEngine;

namespace NightShift.Patrons
{
    [CreateAssetMenu(fileName = "NightShiftDialoguePool", menuName = "Night Shift/Dialogue Pool")]
    public class DialoguePoolSO : ScriptableObject
    {
        [Header("Order Greetings")]
        public string[] EspressoOrders =
        {
            "Rain's relentless tonight... One sharp Espresso, please. Here's my ID.",
            "Double shift at the harbour. Just an Espresso to keep my eyes open.",
            "Evening. One Espresso, hot and clean. My transit card is on the counter.",
            "Feels colder than usual outside. Pull me a quick Espresso?"
        };

        public string[] CappuccinoOrders =
        {
            "Hey, could I get a warm Cappuccino? Extra velvety foam if you can.",
            "Something comforting against that storm—one Cappuccino, please.",
            "My hands are freezing. One Cappuccino, and here is my Crossroads ID.",
            "Late train got cancelled again... Make it a Cappuccino tonight."
        };

        public string[] MidnightDripOrders =
        {
            "One Black Midnight Drip, filled right to the rim. ID's on the board.",
            "No milk, no fuss—just a mug of Black Midnight Drip.",
            "Long walk past the neon district. Pour me a Black Midnight Drip.",
            "Smells warm in here. I'll take a Black Midnight Drip, please."
        };

        [Header("Reactions")]
        public string[] ImpatientLines =
        {
            "Excuse me—is that drink almost ready? I don't want to stay out late.",
            "*Taps counter* Sorry to rush, the streets feel strange tonight...",
            "Any minute now? My bus leaves soon!"
        };

        public string[] ServedPerfectLines =
        {
            "Incredible crema—best cup on the Crossroads! Keep the extra tip.",
            "Spot on! That warms the soul. Here's a little extra for you.",
            "Perfection in a mug. Stay safe behind that counter tonight."
        };

        public string[] ServedGoodLines =
        {
            "Thanks, that hits the spot. Have a quiet shift.",
            "Solid cup. Appreciate it—goodnight!",
            "Warm enough for the walk home. Cheers."
        };

        public string[] ServedBadOrWrongLines =
        {
            "Wait... this tastes burnt—or isn't what I ordered at all.",
            "Ugh, did you mix up my order? I expected better from this café.",
            "That's barely drinkable... I won't be recommending this shift."
        };

        public string[] HumanFalseRejectLines =
        {
            "What?! Sounding the alarm on ME?! My ID is completely legitimate!",
            "Are you out of your mind?! I'm reporting this café to the Bureau!",
            "Hey! I'm human! Check your eyes before you hit that alarm!"
        };

        public string[] MimicExposedLines =
        {
            "Khh—HOW DID YOU SPOT THE SEAL?! WE ALMOST HAD THE SHAPE RIGHT...",
            "Ssshhk—THE INK WAS SUPPOSED TO FOOL YOU, LITTLE BARISTA...",
            "ERR//SKIN_MISMATCH—NEXT TIME WE WEAR A BETTER FACE!"
        };

        public string[] MimicBreachedLines =
        {
            "Mm... warm coffee... AND AN INVITATION INSIDE. THANK YOU, BARISTA.",
            "YOU SERVED US WILLINGLY. THE CROSSROADS DOOR OPENS WIDER...",
            "DELICIOUS. ONE MORE SEAT AT YOUR COUNTER BELONGS TO US NOW."
        };

        public string GetOrderLine(DrinkType drink)
        {
            switch (drink)
            {
                case DrinkType.Espresso: return Pick(EspressoOrders, "One Espresso, please.");
                case DrinkType.Cappuccino: return Pick(CappuccinoOrders, "One Cappuccino, please.");
                case DrinkType.BlackMidnightDrip: return Pick(MidnightDripOrders, "One Black Midnight Drip, please.");
                default: return "One coffee, please.";
            }
        }

        public static string Pick(string[] pool, string fallback)
        {
            if (pool == null || pool.Length == 0) return fallback;
            return pool[Random.Range(0, pool.Length)];
        }
    }
}
