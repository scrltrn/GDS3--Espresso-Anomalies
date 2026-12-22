// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using NightShift.Brewing;
using UnityEngine;
using UnityEngine.Networking;

namespace NightShift.Patrons
{
    /// <summary>
    /// Lets a patron answer the barista's questions with a local LLM (Ollama, http://localhost:11434).
    /// The game decides WHETHER a Mimic slips (PatronInterrogation's coin flip); the model only writes
    /// the words, in character. If Ollama is not running, every call reports failure fast and the
    /// caller falls back to the hand-written answer pools, so the game never depends on it.
    /// </summary>
    public static class OllamaPatronBrain
    {
        public const float RequestTimeoutSeconds = 20f;
        /// <summary>After this many failed answers in a row the game stops asking the model until the next shift.</summary>
        public const int MaxConsecutiveFailures = 2;

        /// <summary>True only after the server answered AND the model is loaded (warm-up done). Reset by <see cref="Probe"/>.</summary>
        public static bool IsAvailable { get; private set; }
        public static string LastError { get; private set; } = string.Empty;
        private static int _consecutiveFailures;

        private static void NoteFailure(string error)
        {
            LastError = error;
            _consecutiveFailures++;
            if (_consecutiveFailures >= MaxConsecutiveFailures) IsAvailable = false;
        }

        // ─── Wire format (JsonUtility-friendly) ───────────────────────────────
        [Serializable] private class ChatMessage { public string role; public string content; }
        [Serializable] private class ChatOptions { public float temperature = 0.9f; public int num_predict = 60; public float repeat_penalty = 1.15f; }
        [Serializable] private class ChatRequest
        {
            public string model;
            public List<ChatMessage> messages;
            public bool stream = false;
            public string keep_alive = "15m";
            public ChatOptions options = new ChatOptions();
        }
        [Serializable] private class ChatResponse { public ChatMessage message; public bool done; public string error; }

        /// <summary>
        /// Checks whether Ollama answers at all (cheap GET) and, if so, loads the model into memory with a
        /// one-token request so the first real question does not pay the 20-70s cold start. Sets <see cref="IsAvailable"/>.
        /// </summary>
        public static IEnumerator Probe(string endpoint, string model = null)
        {
            IsAvailable = false;
            _consecutiveFailures = 0;
            bool serverUp;
            using (var req = UnityWebRequest.Get(Trim(endpoint) + "/api/tags"))
            {
                req.timeout = 3;
                yield return req.SendWebRequest();
                serverUp = req.result == UnityWebRequest.Result.Success;
                LastError = serverUp ? string.Empty : req.error;
            }
            if (!serverUp) yield break;
            if (string.IsNullOrEmpty(model)) { IsAvailable = true; yield break; }

            var warm = new ChatRequest
            {
                model = model,
                messages = new List<ChatMessage> { new ChatMessage { role = "user", content = "hi" } },
                options = new ChatOptions { num_predict = 1 }
            };
            using (var req = new UnityWebRequest(Trim(endpoint) + "/api/chat", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(warm)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = 120;
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    LastError = req.error;
                    yield break;
                }
                var resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text);
                if (resp != null && !string.IsNullOrEmpty(resp.error))
                {
                    // Server is up but the model is not pulled: stay on canned lines
                    LastError = resp.error;
                    yield break;
                }
                IsAvailable = true;   // model is loaded; answers will now take well under a second
            }
        }

        /// <summary>
        /// Asks the model for the patron's answer. <paramref name="onDone"/> receives the answer, or null on any failure.
        /// </summary>
        public static IEnumerator Ask(string endpoint, string model, ActivePatronEncounter enc, string question, bool strange, Action<string> onDone)
        {
            var body = new ChatRequest
            {
                model = model,
                messages = new List<ChatMessage>
                {
                    new ChatMessage { role = "system", content = BuildSystemPrompt(enc, strange) },
                    new ChatMessage { role = "user", content = $"The barista asks you: \"{question}\"" }
                }
            };
            string json = JsonUtility.ToJson(body);

            using (var req = new UnityWebRequest(Trim(endpoint) + "/api/chat", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.timeout = Mathf.CeilToInt(RequestTimeoutSeconds);
                yield return req.SendWebRequest();

                if (req.result != UnityWebRequest.Result.Success)
                {
                    NoteFailure(req.error);
                    onDone?.Invoke(null);
                    yield break;
                }

                string answer = null;
                try
                {
                    var resp = JsonUtility.FromJson<ChatResponse>(req.downloadHandler.text);
                    if (resp != null && string.IsNullOrEmpty(resp.error) && resp.message != null)
                    {
                        answer = Clean(resp.message.content);
                    }
                    else if (resp != null && !string.IsNullOrEmpty(resp.error))
                    {
                        NoteFailure(resp.error);   // e.g. model not pulled
                    }
                }
                catch (Exception e)
                {
                    NoteFailure(e.Message);
                }
                if (string.IsNullOrWhiteSpace(answer)) onDone?.Invoke(null);
                else { _consecutiveFailures = 0; onDone?.Invoke(answer); }
            }
        }

        private static string BuildSystemPrompt(ActivePatronEncounter enc, bool strange)
        {
            PatronArchetype a = enc.Archetype;
            string drink = BrewedCup.GetDisplayName(enc.OrderedDrink);
            string accessory = IDCardGenerator.AccessoryToLabel(enc.Actual3DAccessory);

            var sb = new StringBuilder();
            sb.Append("You are a customer at the Crossroads 24h café, a small rainy-night coffee shop. It is December 2026, late evening, raining hard outside. ");
            sb.Append($"You are {a.FullName}, wearing a {a.OutfitLabel} and {accessory}, and you just ordered a {drink}. ");
            sb.Append("The barista behind the counter is making small talk while checking your ID. ");

            if (!strange)
            {
                sb.Append("You are an ordinary, slightly tired person. Answer the barista's question like a real customer would: ");
                sb.Append("casual, specific, a little weary, maybe dryly funny. ");
            }
            else
            {
                sb.Append("Secretly you are a Mimic: something that is not human, wearing a borrowed human shape. ");
                sb.Append("You are trying to pass as a normal customer, but on this answer the mask slips. ");
                sb.Append("Answer in a way a person never would: too literal, quietly wrong, or unsettling. ");
                sb.Append("Good flavours: you do not get wet; you have been here before with other faces; time is a line and you stand at both ends; ");
                sb.Append("you hold the cup so people see you holding it; the door remembers you; you came from the place with the walls. ");
                sb.Append("Never say the words mimic, monster, alien or AI. Never admit anything directly. Stay calm and polite. ");
            }

            sb.Append("Rules: reply with ONE sentence, at most 18 words, plain spoken English. ");
            sb.Append("No quotation marks, no emojis, no stage directions, no narration, no name prefix. Just the spoken words.");
            return sb.ToString();
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = s.Trim();
            // Models love to wrap in quotes or add a speaker tag; strip both
            s = s.Trim('"', '“', '”', '*');
            int colon = s.IndexOf(':');
            if (colon > 0 && colon < 24 && !s.Substring(0, colon).Contains(" ")) s = s.Substring(colon + 1).Trim();
            // Keep only the first sentence group, hard cap length
            int cut = -1;
            for (int i = 0; i < s.Length; i++)
            {
                if ((s[i] == '.' || s[i] == '!' || s[i] == '?') && i >= 20) { cut = i + 1; break; }
            }
            if (cut > 0 && cut < s.Length) s = s.Substring(0, cut);
            if (s.Length > 140) s = s.Substring(0, 137).TrimEnd() + "...";
            return s;
        }

        private static string Trim(string endpoint) => (endpoint ?? "http://localhost:11434").TrimEnd('/');
    }
}
