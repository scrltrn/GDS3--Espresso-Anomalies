# GDS3--Espresso-Anomalies

# Night Shift: Espresso & Anomalies

A cozy-horror night shift where you brew coffee, check IDs and try not to serve anything that isn’t human.

## Team: Triple T

| Name | Student No | GitHub | Role |
|------|------------|--------|------|
| Azal Tayyab | 2404040002 | cinnominbon | Lighting, UI, AI glitch SFX |
| Omer Yigit Satil | 240404034 | Cerezzass | Game design, C# systems, Unity audio integration |
| Merve Meva Tansal | 240404018 | scrltrn | Sound design & recording, narrative, licences |

---

## 0. Download & play

| Item | Where |
|---|---|
| Windows build (`NightShift_Windows.zip`, 40 MB) | Uzem submission |
| Trailer (45 s, 1080p) | Uzem submission |
| Full gameplay video (8:48, 1080p) | https://drive.google.com/file/d/1GDkjAMHj9DT85Z40J3zSOAyWlYDweK91/view |
| Source | this repository, branch `main` |

Unzip the build and run `NightShift.exe`. Windows 10/11, 64-bit, no install. For live AI patron answers start Ollama first (section 4b); without it the game uses hand-written lines. Headphones recommended: the jumpscare is loud by design.

## 1. Concept

You are the night barista at a 24-hour café that sits on a dimensional crossroads. Patrons walk in, order a drink and show their ID, but some of them are mimics wearing a human shape. Check each face and ID card, brew good coffee for the humans and reject the mimics before they are served. To win, reach 06:00 with at least 250 coins and some reputation left, without letting three mimics through.

## 2. Genre & Mood

**Genre:** cozy horror, time management, observation puzzle (2D pixel art, PC).

**Mood:** warm and relaxed on the surface, with a growing feeling that something is wrong. The player should feel safe inside from the rain, then slowly stop trusting the people at the counter.

## 3. Core Loop

Customer enters → read the order → check ID and face → **brew and serve** or **reject** → coins and reputation update → next customer, until 06:00.

## 4. Controls

| Key | Action |
|-----|--------|
| A / D or mouse click | Switch between coffee machine, serving spot and ID clipboard |
| E or left click | Inspect the ID / use machine parts (hold E to grind) |
| Space | Accept the order / serve the finished drink |
| R | Reject the customer and sound the alarm |
| Q | Ask the customer a question (2 per customer, costs a little patience) |
| Esc | Pause |

## 4b. Local AI patrons (optional, Ollama)

Patrons answer your questions ([Q]) with a small language model running **locally** through [Ollama](https://ollama.com). The game decides whether a Mimic slips on a given answer; the model only writes the words in character (a tired human, or something wearing a human face). Nothing is sent to the internet.

If Ollama is not installed or not running, the game silently falls back to hand-written answer lines, so this is optional.

Setup (Windows, tested with an RTX 3060 Ti; answers take about 0.4 s once the model is loaded):

1. Install Ollama from https://ollama.com/download (or in PowerShell: `irm https://ollama.com/install.ps1 | iex`).
2. Download the model: `ollama pull llama3.2:3b` (about 2 GB).
3. Start the game. The first shift warms the model up in the background; until then answers come from the hand-written pool.

Endpoint, model name and the on/off switch live on the `NightShiftGameManager` component (`OllamaEndpoint`, `OllamaModel`, `UseLocalLlm`). Code: `Assets/SCRIPTS/NightShift/Patrons/OllamaPatronBrain.cs`.

## 4c. AI use while building the game

See [Docs/AI_PROMPT_LOG.md](Docs/AI_PROMPT_LOG.md) for which tools were used, by whom, for what, and what the team changed or checked. Every script written with AI assistance starts with a `// AI-assisted` header line that points to that log. Models, recordings, the README text, trailer and video were made without AI.

## 5. Scope

**Size:** one level on one fixed screen. One shift is 8 minutes (06:00 to 06:00 in game time), and a full session is 5–10 minutes. It has three drinks (Espresso, Cappuccino, Black Midnight Drip) and four human patron types plus their mimic versions.

**Not in the game:** free movement or camera scrolling, extra levels, branching storylines, voice acting, mid-shift saving, multiplayer, mobile or console versions.

## 6. Audio Vision

### What does the world sound like?

Inside is close and warm: soft lo-fi music, the hum of a fridge, ceramic, metal and steam. Outside is cold: steady rain against the window. As the night goes on the comfort wears thin. The neon sign starts to buzz and stutter at 18:00, and a low drone creeps in under the music after 00:00. Everyday sounds are real and tactile, and synthetic, glitched sound is kept **only for things that are wrong**.

### The 3 most important sounds

1. **Espresso extraction.** Timing decides drink quality, so the sound changes as the shot runs: a pump, then a smooth pour, then sputtering when it is close to burning.
2. **Door bell.** It tells the player a new customer has arrived, even while they are looking at a close-up panel.
3. **Mimic attack glitch.** It is the harshest sound in the game and breaks the cozy mix, so a breach feels like a real mistake.

### How does sound help the player play?

By listening, the player can tell:

- that someone new has walked in (door bell)
- when to stop the espresso shot (change in the pour) and the milk (steam pitch rises as it heats)
- that the waiting customer is losing patience (finger tapping that speeds up)
- whether a decision was right (coins, mimic reveal or attack)
- roughly how late it is (neon buzz after 18:00, drone after 00:00)

Sound **never reveals a mimic before the player decides**. Spotting them stays an observation puzzle, and every important cue also has something visual for players with the sound off.

## 7. Sound List

| # | Sound | Category | Trigger | Where / When | Source | Why | Status |
|---|-------|----------|---------|--------------|--------|-----|--------|
| 1 | Rain on window | Ambience | Game state | Whole shift (2D loop) | Internet – [Freesound, hoshisato](https://freesound.org/people/hoshisato/sounds/825226/) | Separates the cold outside from the warm café | Planned |
| 2 | Café room tone (fridge hum) | Ambience | Game state | Whole shift (2D loop) | Own recording | Makes the room feel real | Planned |
| 3 | Neon sign buzz and flicker | Ambience | Game state | From 18:00 | Internet – Freesound CC0, link TBD | First sign that something is off | Planned |
| 4 | Low night drone | Ambience | Game state | From 00:00 | AI – ElevenLabs, prompt: “low eerie drone, slow, dark, no melody, seamless loop” | Raises tension late in the shift | Planned |
| 5 | Lo-fi background track | Music | Game state | Title menu and shift | Internet – royalty-free track, link TBD | Sets the cozy mood | Planned |
| 6 | Door bell | SFX | Game state | A customer enters | Own recording (small bell) | Announces a new customer | Planned |
| 7 | Patron footsteps (tile) | Foley | Movement (animation event) | Walking in and out | Own recording | Gives patrons weight and presence | Planned |
| 8 | Station switch | UI | Key press | A / D or click on a station | Own recording (soft wooden tap) | Confirms where the focus is | Planned |
| 9 | Coffee grinder | Foley | Key press | While E is held | Own recording | Feedback for the grind hold | Planned |
| 10 | Tamp | Foley | UI click | Tamping step | Own recording | Confirms the step was not skipped | Planned |
| 11 | Espresso extraction | SFX | Key press | From start to stop of the shot | Own recording | Helps the player time the shot | Planned |
| 12 | Milk steam wand | SFX | Key press | While steaming | Own recording, pitch driven by milk temperature in Unity | Helps the player stop in the right range | Planned |
| 13 | Cup slides on counter | Foley | Key press | Space, drink served | Own recording | Confirms the serve | Planned |
| 14 | Coins and tip | SFX | Game state | Human accepts a drink | Own recording; extra coins for a perfect tip | Reward and quality feedback | Planned |
| 15 | ID card and clipboard | Foley | Key press | ID close-up opens | Own recording | Makes the check feel physical | Planned |
| 16 | Impatient finger tapping | Foley | Game state | Patience below 25% | Own recording | Warns the player while they look elsewhere | Planned |
| 17 | Security alarm | SFX | Key press | R, customer rejected | Internet – Freesound CC0, link TBD | Makes rejecting feel serious | Planned |
| 18 | Mimic reveal stinger | SFX | Game state | A rejected customer was a mimic | AI – ElevenLabs, prompt: “short distorted glitch stinger, wet and unnatural, 1 second” | Confirms a correct catch | Planned |
| 19 | Mimic attack glitch | SFX | Game state | A mimic was served | AI – ElevenLabs, prompt: “violent digital glitch attack with deep impact, 2 seconds” | Makes a breach unmistakable | Planned |
| 20 | Wrong drink / reputation loss | UI | Game state | Wrong drink, human rejected or patience runs out | Own recording (dull cup thud) | Tells the player they lost reputation | Planned |
| 21 | Management note | UI | Game state | A new note is pinned (story beats) | Own recording (paper and pin) | Draws attention to story and rules | Planned |
| 22 | Button click | UI | UI click | Menus and pause screen | Own recording | Basic menu feedback | Planned |
| 23 | Shift pass / fail jingle | Music | Game state | Shift-end summary | Internet – royalty-free, link TBD | Closes the session | Planned |

## 8. Credits & Licences

| Asset | Author / tool | Link | Licence |
|-------|---------------|------|---------|

| The sound of rain pouring on a balcony | hoshisato (Freesound) | [freesound.org](https://freesound.org/people/hoshisato/sounds/825226/) | CC0 1.0 |
| Neon buzz, security alarm | TBD (Freesound) | TBD | CC0 only |
| Lo-fi track, pass / fail jingle | TBD | TBD | TBD (royalty-free) |
| Night drone, mimic stinger, attack glitch | AI-generated with ElevenLabs Sound Effects | [elevenlabs.io](https://elevenlabs.io) | Free plan: non-commercial use, credit “elevenlabs.io” |

| coffee in cup | samplecat (Freesound) | [freesound.org](https://freesound.org/people/samplecat/sounds/11578/) |http://creativecommons.org/publicdomain/zero/1.0/ |
|Walk Footstep with Clothing Foley 6 (Hard Floor/Wooden)| EvanBoyerman (Freesound) | [freesound.org](https://freesound.org/people/EvanBoyerman/sounds/754787/) |https://creativecommons.org/licenses/by/4.0/|
| Case Register Fake | CapsLok (Freesound) | [freesound.org](https://freesound.org/people/CapsLok/sounds/184438/) |http://creativecommons.org/publicdomain/zero/1.0/ |
| sh_shop_door_bell_openclose | shall555 (Freesound) | [freesound.org](https://freesound.org/people/shall555/sounds/72197/) |https://creativecommons.org/licenses/by/4.0/ |
|BELLMisc_Call Bell Ring Multiple 01_KVV AUDIO| KVV_Audio (Freesound) | [freesound.org](https://freesound.org/people/KVV_Audio/sounds/803259/) |https://creativecommons.org/licenses/by/4.0/ |
|Kettle_Set and Beep| connorgrail (Freesound) | [freesound.org](https://freesound.org/people/connorgrail/sounds/578417/) |http://creativecommons.org/publicdomain/zero/1.0/ |

Foley, kettle boiling sound- Azal Tayyab

| Patron dialogue (text) | Generated at runtime on the player's PC with Ollama + Llama 3.2 3B, plus a team-written fallback pool | [ollama.com](https://ollama.com) | Llama 3.2 Community License; Ollama MIT |



