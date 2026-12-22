// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using UnityEngine;

namespace NightShift.Patrons
{
    /// <summary>
    /// Small-talk questions the barista can ask a waiting patron. Humans always answer like people.
    /// Mimics answer like people MOST of the time, but sometimes the mask slips: the answer is
    /// off, too literal, or simply not something a person would say. A strange answer is a hint,
    /// never proof on its own, so the player still has to look at the card and the body.
    /// </summary>
    public static class PatronInterrogation
    {
        public const int MaxQuestionsPerPatron = 2;
        /// <summary>Chance that a Mimic gives itself away on any one answer.</summary>
        public const float MimicStrangeAnswerChance = 0.55f;

        private struct QuestionSet
        {
            public string Question;
            public string[] HumanAnswers;
            public string[] MimicAnswers;
        }

        private static readonly QuestionSet[] Questions =
        {
            new QuestionSet
            {
                Question = "Rough night out there?",
                HumanAnswers = new[]
                {
                    "Soaked through. The tram was late again.",
                    "Rain hasn't stopped since six. My shoes are done for.",
                    "Could be worse. At least your lights were on.",
                    "Terrible. I nearly turned back twice."
                },
                MimicAnswers = new[]
                {
                    "Night. Yes. It is the dark part.",
                    "The water falls on everyone the same. I am fine inside.",
                    "I do not get wet.",
                    "Out there is quiet now. They are all inside."
                }
            },
            new QuestionSet
            {
                Question = "Where are you coming from tonight?",
                HumanAnswers = new[]
                {
                    "Work. Double shift, don't ask.",
                    "My sister's place across the canal.",
                    "The late train. Just want to sit for a minute.",
                    "Nowhere special. Couldn't sleep."
                },
                MimicAnswers = new[]
                {
                    "From the place with the walls. You know it.",
                    "Below. Then the street. Then here.",
                    "I was already here. I came back.",
                    "From the other one who looks like this."
                }
            },
            new QuestionSet
            {
                Question = "How do you usually take your coffee?",
                HumanAnswers = new[]
                {
                    "Black. Strong enough to stand a spoon in.",
                    "Little bit of milk, no sugar.",
                    "Honestly? Whatever's hot and fast.",
                    "Two sugars. I know, I know."
                },
                MimicAnswers = new[]
                {
                    "Warm. Like you.",
                    "Into the mouth, I think. Yes.",
                    "I do not take it. I hold it so you see me holding it.",
                    "The same way the last one took it."
                }
            },
            new QuestionSet
            {
                Question = "Been to the Crossroads before?",
                HumanAnswers = new[]
                {
                    "Every week. Best drip in the district.",
                    "Once or twice. The clock's still broken, I see.",
                    "First time, actually. Friend recommended it.",
                    "Years ago. Place hasn't changed a bit."
                },
                MimicAnswers = new[]
                {
                    "Many times. With many faces.",
                    "Yes. No. Which answer lets me in?",
                    "I remember the door. The door remembers me.",
                    "Before? There is only now and the counter."
                }
            },
            new QuestionSet
            {
                Question = "What time do you make it?",
                HumanAnswers = new[]
                {
                    "Past eight, I think. Your clock's right there.",
                    "Late enough that I shouldn't be drinking coffee.",
                    "No idea, phone died hours ago.",
                    "Twenty past something. Does it matter?"
                },
                MimicAnswers = new[]
                {
                    "Time is a line. I am at both ends of it.",
                    "The same time as yesterday, when I was here.",
                    "Twelve. Twelve. Twenty twenty six.",
                    "Your clock is wrong. All of them are."
                }
            }
        };

        public static int QuestionCount => Questions.Length;

        /// <summary>
        /// Picks a question not yet asked (by index mask) and the patron's answer.
        /// Returns false when every question has been used.
        /// </summary>
        public static bool Ask(ActivePatronEncounter encounter, ref int askedMask, out string question, out string answer, out bool wasStrange)
        {
            question = string.Empty;
            answer = string.Empty;
            wasStrange = false;

            int available = 0;
            for (int i = 0; i < Questions.Length; i++) if ((askedMask & (1 << i)) == 0) available++;
            if (available == 0) return false;

            int pick = Random.Range(0, available);
            int index = -1;
            for (int i = 0; i < Questions.Length; i++)
            {
                if ((askedMask & (1 << i)) != 0) continue;
                if (pick-- == 0) { index = i; break; }
            }
            askedMask |= 1 << index;

            QuestionSet set = Questions[index];
            question = set.Question;
            wasStrange = encounter != null && encounter.IsMimic && Random.value < MimicStrangeAnswerChance;
            string[] pool = wasStrange ? set.MimicAnswers : set.HumanAnswers;
            answer = pool[Random.Range(0, pool.Length)];
            return true;
        }
    }
}
