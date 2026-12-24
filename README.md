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
| **Sound final gameplay video** (2–3 min, final audio mix, mixer routing and 3D sounds) | https://drive.google.com/file/d/1drmixVdMzsyI1NmwiKqoTWQfm7z8z6qp/view |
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

**Size:** one café, one shift, first person behind the counter. One shift is 8 minutes (06:00 to 06:00 in game time), and a full session is 5–10 minutes. It has three drinks (Espresso, Cappuccino, Black Midnight Drip) and four human patron types plus their mimic versions.

**Not in the game:** leaving the counter, extra levels, branching storylines, voice acting, mid-shift saving, multiplayer, mobile or console versions.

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

All 30 files live in `Assets/Audio/` as WAV, 48 kHz, 16-bit, normalized to about -1 dB. World sounds are mono and play as 3D from their object; music, ambience beds and UI are 2D. Every AudioSource is routed to the **Music**, **SFX** or **Ambience** group of `Assets/Audio/NightShiftMixer.mixer`. Wiring: menu *Night Shift → Wire Sound Bank From Assets-Audio* fills `Assets/Data/NightShiftSoundBank.asset` by file name. Cue logic: `Assets/SCRIPTS/NightShift/Audio/AudioManager.cs`.

EL = AI-generated with ElevenLabs Sound Effects (prompt in the Source column). Trigger types used: game state, key press, UI click, movement, continuous (pitch driven by a value), distance (3D).

| # | Sound | File | Category | Trigger | 2D/3D · Mixer | Where / When | Source | Status |
|---|-------|------|----------|---------|---------------|--------------|--------|--------|
| 1 | Rain on window | `amb_rain_window_loop_01.wav` | Ambience | Game state | 2D stereo loop · Ambience | Whole shift | EL: "steady rain against a window at night, heard from inside a quiet cafe, seamless loop, no thunder" | Implemented |
| 2 | Café room tone (fridge hum) | `amb_cafe_roomtone_loop_01.wav` | Ambience | Game state | 2D stereo loop · Ambience | Whole shift | EL: "quiet cafe room tone at night, refrigerator hum, faint electrical buzz, seamless loop" | Implemented |
| 3 | Neon sign buzz | `amb_neon_buzz_loop_01.wav` | Ambience | Game state (fades in from 18:00, flicker-modulated) | 3D mono at the sign · Ambience | From 18:00 | EL: "old neon sign electrical buzz with occasional stutter and flicker, close, seamless loop" | Implemented |
| 4 | Low night drone | `amb_night_drone_loop_01.wav` | Ambience | Game state (fades in after 00:00) | 2D stereo loop · Ambience | After 00:00 | EL: "low eerie drone, slow, dark, no melody, seamless loop" | Implemented |
| 5 | Lo-fi background track | `mus_lofi_cafe_loop_01.wav` | Music | Game state | 2D stereo loop · Music | Title and shift, ducked on pause | EL: "warm lo-fi hip hop beat loop, vinyl crackle, soft electric piano chords, 80 bpm, seamless loop, no vocals" | Implemented |
| 6 | Door bell | `sfx_doorbell_ring_01.wav` | SFX | Game state (patron enters) | 3D mono at the door · SFX | A patron steps in | **Own recording: Merve Meva Tansal** | Implemented |
| 7 | Patron footsteps (3 variations) | `fol_footstep_wood_01..03.wav` | Foley | Movement | 3D mono at the patron · SFX | Walking in and out; random clip + pitch 0.92–1.08 | **Own recording: Azal Tayyab** | Implemented |
| 8 | Station switch tap | `ui_station_switch_01.wav` | UI | Key press (A/D, click) | 2D · SFX | Focus moves between stations | **Own recording: Merve Meva Tansal** (wooden object set on a table) | Implemented |
| 9 | Coffee grinder | `fol_grinder_run_loop_01.wav` | Foley | Key press (hold E) | 3D mono at the machine · SFX | While grinding | EL: "electric coffee grinder running, crushing beans, steady motor, seamless loop, close" | Implemented |
| 10 | Tamp | `fol_tamper_press_01.wav` | Foley | Key press | 3D mono at the machine · SFX | Tamping step | EL: "espresso tamper pressing coffee grounds into a metal portafilter, single firm press with a small twist" | Implemented |
| 11 | Espresso extraction | `sfx_espresso_pour_loop_01.wav` | SFX | Continuous (pitch and volume follow shot progress, sputters near burning) | 3D mono at the machine · SFX | From start to stop of the shot, also the drip station | Internet: [Freesound, samplecat "coffee in cup"](https://freesound.org/people/samplecat/sounds/11578/) CC0 | Implemented |
| 12 | Milk steam wand | `sfx_steam_wand_loop_01.wav` | SFX | Continuous (pitch 0.80–1.52 follows milk temperature) | 3D mono at the machine · SFX | While steaming | **Own recording: Azal Tayyab** (kettle) | Implemented |
| 13 | Cup slides on counter | `fol_cup_slide_counter_01.wav` | Foley | Key press (Space, serve) | 3D mono at the serving mat · SFX | Drink served | **Own recording: Merve Meva Tansal** | Implemented |
| 14 | Coins and tip (3 variations) | `sfx_coins_tip_01..03.wav` | SFX | Game state (human served) | 2D · SFX | Payment; perfect tip plays higher pitch | **Own recording: Azal Tayyab** | Implemented |
| 15 | ID card and clipboard | `fol_clipboard_paper_01.wav` | Foley | Key press (ID opens) | 2D · SFX | ID close-up opens | EL: "picking up a clipboard and flipping a paper card, metal clip click, close, dry" | Implemented |
| 16 | Impatient finger tapping | `fol_finger_tap_loop_01.wav` | Foley | Game state (patience < 25 %, interval shrinks with urgency) | 3D mono at the patron · SFX | Patron waiting too long | EL: "impatient fingers drumming on a wooden table, four fingers rolling, seamless loop" | Implemented |
| 17 | Security alarm | `sfx_alarm_security_01.wav` | SFX | Key press (R) | 2D · SFX | Patron rejected | EL: "short security alarm burst, electronic siren, two beeps, dry" | Implemented |
| 18 | Mimic reveal stinger | `sfx_mimic_reveal_01.wav` | SFX | Game state (rejected patron was a Mimic) | 2D · SFX | Correct catch | EL: "short distorted glitch stinger, wet and unnatural, 1 second" | Implemented |
| 19 | Mimic attack glitch | `sfx_mimic_attack_01.wav` | SFX | Game state (a Mimic was served) | 2D · SFX | Breach | EL: "violent digital glitch attack with deep sub impact, 2 seconds" | Implemented |
| 20 | Rep loss / wrong drink | `ui_rep_loss_thud_01.wav` | UI | Game state | 2D · SFX | Wrong drink, human rejected, patience out | **Own recording: Merve Meva Tansal** (same take as #8, pitched down) | Implemented |
| 21 | Management note pinned | `ui_note_pin_01.wav` | UI | Game state (story beat) | 2D · SFX | New note on the board | EL: "paper note rustle then a push pin pressed into a cork board, close" | Implemented |
| 22 | Button click | `ui_button_click_01.wav` | UI | UI click | 2D · SFX | Menus, pause, ID buttons | EL: "a single mechanical keyboard key press, crisp click, close mic" | Implemented |
| 23 | Shift pass / fail jingle | `mus_shift_pass_01.wav`, `mus_shift_fail_01.wav` | Music | Game state (shift end) | 2D stereo · SFX | End screen | EL: pass "short warm electric piano resolve, three ascending notes"; fail "short detuned minor piano sting, dark and hollow" | Implemented |
| 24 | Uncanny answer tell | `sfx_uncanny_tell_01.wav` | SFX | Game state (a Mimic's AI answer slips) | 2D · SFX | With the light flicker | EL: "a short reversed whispering voice swelling up with a sharp electrical crackle, eerie" | Implemented |
| 25 | Jumpscare sting | `sfx_jumpscare_sting_01.wav` | SFX | Game state (shift lost) | 2D, own source, ignores SFX slider · SFX | The last patron lunges at the camera | EL: "horror jumpscare sting, screaming distorted brass and sub bass impact, 1.5 seconds" | Implemented |

**Gameplay video with the final mix:** https://drive.google.com/file/d/1drmixVdMzsyI1NmwiKqoTWQfm7z8z6qp/view (too large for the repository, hosted on Google Drive, anyone with the link).

**Own recordings (minimum 4 for 3 people): 6.** Azal Tayyab: steam wand (kettle), footsteps, coins. Merve Meva Tansal: door bell, cup slide, wooden tap. Recorded on phones, converted and trimmed by Omer Yigit Satil with ffmpeg.

**Variation:** footsteps and coins pick a random clip each time; every one-shot also gets a small random pitch. **Silence and dynamics:** music and ambience duck to 45 % on pause and cut to zero in the second before the jumpscare; the night drone only fades in after midnight; the neon buzz follows the flicker.

## 8. Credits & Licences

| Asset | Author / tool | Link | Licence |
|-------|---------------|------|---------|
| Door bell, cup slide, wooden tap | Own recordings, Merve Meva Tansal | — | Team |
| Steam wand (kettle), footsteps, coins | Own recordings, Azal Tayyab | — | Team |
| Rain, room tone, neon buzz, night drone, lo-fi loop, grinder, tamp, clipboard, finger tapping, alarm, mimic stinger, mimic attack, note pin, button click, pass/fail jingles, uncanny tell, jumpscare sting | AI-generated with ElevenLabs Sound Effects (prompts in section 7) | [elevenlabs.io](https://elevenlabs.io) | ElevenLabs terms; credit "elevenlabs.io" |
| coffee in cup (espresso pour) | samplecat (Freesound) | [freesound.org](https://freesound.org/people/samplecat/sounds/11578/) | CC0 1.0 |
| Patron dialogue (text) | Generated at runtime on the player's PC with Ollama + Llama 3.2 3B, plus a team-written fallback pool | [ollama.com](https://ollama.com) | Llama 3.2 Community License; Ollama MIT |
| Fonts: Special Elite, Courier Prime | Google Fonts | [fonts.google.com](https://fonts.google.com) | SIL Open Font License |
| Café models, patron body | Blender, Team Triple T | — | Team |

Earlier Freesound downloads that are no longer used in the game (hoshisato rain, EvanBoyerman footsteps, CapsLok register, shall555 door bell, KVV_Audio call bell, connorgrail kettle) were removed from the repository in the final audio pass.

