# Night Shift — Sound Plan (DGD725 final, due Fri 25 Dec 2026 10:00)

Team Triple T · 3 people → **at least 4 own recordings** (more = bonus). Everything else: ElevenLabs Sound Effects (allowed; tool + prompt go in the README sound list).

## How to pick

1. Each person picks 1–3 sounds from the **📱 easy to record** rows below and writes their name in the "Who" column.
2. Record with a phone in a quiet room, 20 cm from the object, 3–5 takes each. Send the raw file (m4a/wav, any format) to Ömer.
3. Ömer converts to WAV 48 kHz 16-bit mono, trims silence, normalizes to −1 dB, renames to the file name below, and wires it in Unity.
4. Unpicked rows are generated in ElevenLabs with the prompt below.

File naming rule (from the brief): `category_object_action_01.wav`, lower case, no spaces, no Turkish characters.

## The list

| # | Sound | Category | Trigger type | 2D/3D | File name | 📱 Record? | Who | ElevenLabs prompt (if not recorded) |
|---|---|---|---|---|---|---|---|---|
| 1 | Rain on window | Ambience | Game state (whole shift) | 2D stereo loop | `amb_rain_window_loop_01.wav` | no (needs real rain) | ElevenLabs | "steady rain against a window at night, heard from inside a quiet café, seamless loop, no thunder" |
| 2 | Café room tone (fridge hum) | Ambience | Game state (whole shift) | 2D stereo loop | `amb_cafe_roomtone_loop_01.wav` | 📱 yes: stand next to a fridge, 20 s, don't move | | "quiet café room tone, refrigerator hum, faint electrical buzz, seamless loop" |
| 3 | Neon sign buzz | Ambience | Game state (from 18:00) | 3D mono at the sign | `amb_neon_buzz_loop_01.wav` | no | ElevenLabs | "old neon sign electrical buzz with occasional stutter and flicker, seamless loop" |
| 4 | Low night drone | Ambience | Game state (from 00:00) | 2D stereo loop | `amb_night_drone_loop_01.wav` | no | ElevenLabs (have v1) | "low eerie drone, slow, dark, no melody, seamless loop" |
| 5 | Lo-fi background track | Music | Game state (menu + shift) | 2D stereo loop | `mus_lofi_cafe_loop_01.wav` | no | ElevenLabs music / Pixabay CC0 | "warm lo-fi hip hop loop, vinyl crackle, soft electric piano, 80 bpm, seamless loop, no vocals" |
| 6 | Door bell | SFX | Game state (patron enters) | 3D mono at the door | `sfx_doorbell_ring_01.wav` | 📱 yes: any small bell, keychain or a glass tapped with a spoon | | "small brass shop door bell jingle, single ring, dry" |
| 7 | Patron footsteps ×3 variations | Foley | Movement | 3D mono at patron | `fol_footstep_wood_01..03.wav` | 📱 yes: walk on wooden/hard floor in shoes, record 6 steps | | "single footstep on a wooden café floor, leather shoe, close" |
| 8 | Station switch tap | UI | Key press (A/D) | 2D | `ui_station_switch_01.wav` | 📱 yes: knuckle tap on a wooden table | | "soft wooden knock, single, short, dry" |
| 9 | Coffee grinder | Foley | Key press (hold E) | 3D mono at machine | `fol_grinder_run_loop_01.wav` | 📱 yes if anyone has an electric grinder or blender | | "electric coffee grinder running, crushing beans, seamless loop" |
| 10 | Tamp | Foley | Key press | 3D mono at machine | `fol_tamper_press_01.wav` | 📱 yes: press a mug firmly down on a towel-covered table, twist | | "espresso tamper pressing coffee grounds into a portafilter, single press with twist" |
| 11 | Espresso extraction | SFX | Key press (continuous, pitch changes) | 3D mono at machine | `sfx_espresso_pour_loop_01.wav` | 📱 maybe: espresso machine or a kettle pouring thin stream | | "espresso machine pump and shot pouring into a cup, hiss, seamless loop" |
| 12 | Milk steam wand | SFX | Key press (continuous, pitch = temp) | 3D mono at machine | `sfx_steam_wand_loop_01.wav` | ✅ DONE: Azal's kettle recording | Azal | — |
| 13 | Cup slides on counter | Foley | Key press (Space, serve) | 3D mono at counter | `fol_cup_slide_counter_01.wav` | 📱 yes: slide a ceramic mug 30 cm across a table | | "ceramic cup sliding across a stone counter and stopping, short" |
| 14 | Coins and tip | SFX | Game state (human served) | 2D | `sfx_coins_tip_01.wav` | 📱 yes: drop 3–4 coins into a mug or on a table | | "a few coins dropped on a wooden counter, bright, short" |
| 15 | ID card / clipboard | Foley | Key press (ID opens) | 2D | `fol_clipboard_paper_01.wav` | 📱 yes: pick up a notebook with a card, flip a page, click a clip | | "picking up a clipboard and flipping a paper card, close, dry" |
| 16 | Impatient finger tapping | Foley | Game state (patience < 25 %) | 3D mono at patron | `fol_finger_tap_loop_01.wav` | 📱 yes: tap 4 fingers on a table, 3 s | | "impatient fingers drumming on a wooden table, loop" |
| 17 | Security alarm | SFX | Key press (R) | 2D | `sfx_alarm_security_01.wav` | no | ElevenLabs | "short security alarm burst, electronic siren, 2 seconds" |
| 18 | Mimic reveal stinger | SFX | Game state (mimic rejected) | 2D | `sfx_mimic_reveal_01.wav` | no | ElevenLabs (have v1) | "short distorted glitch stinger, wet and unnatural, 1 second" |
| 19 | Mimic attack glitch | SFX | Game state (mimic served) | 2D | `sfx_mimic_attack_01.wav` | no | ElevenLabs (have v1) | "violent digital glitch attack with deep impact, 2 seconds" |
| 20 | Rep loss / wrong drink | UI | Game state | 2D | `ui_rep_loss_thud_01.wav` | 📱 yes: dull thud, mug set down hard on a folded towel | | "dull ceramic thud, low, short, no ring" |
| 21 | Management note pinned | UI | Game state (story note) | 2D | `ui_note_pin_01.wav` | 📱 yes: paper rustle + push a pin into cork/cardboard | | "paper note pinned to a cork board, rustle then pin tap" |
| 22 | Button click | UI | UI click | 2D | `ui_button_click_01.wav` | 📱 yes: pen click or keyboard key | | "soft UI click, short, warm" |
| 23 | Shift pass / fail jingle | Music | Game state (shift end) | 2D | `mus_shift_pass_01.wav` / `mus_shift_fail_01.wav` | no | ElevenLabs | pass: "short warm electric piano resolve, 3 notes, 2 seconds" · fail: "short detuned minor piano sting, dark, 2 seconds" |
| 24 | Uncanny answer tell (new) | SFX | Game state (AI answer slips) | 2D | `sfx_uncanny_tell_01.wav` | no | ElevenLabs | "subtle reversed whisper with a faint electrical tick, 1 second, unsettling" |
| 25 | Jumpscare sting (new) | SFX | Game state (shift lost) | 2D | `sfx_jumpscare_sting_01.wav` | no | ElevenLabs | "horror jumpscare sting, screaming distorted brass and sub impact, 1.5 seconds" |

## Best picks for own recordings (easy, sound good, count as foley)

Aim for **5–6** so we are above the minimum of 4:

- **#6 Door bell** — the most heard sound in the game; any bell/keys/glass works.
- **#13 Cup slide** and **#20 dull thud** — same mug, two takes.
- **#15 Clipboard** and **#21 Note pin** — same notebook, two takes.
- **#14 Coins** — 30 seconds of work.
- **#7 Footsteps** — walk on a hard floor, we cut 3 variations out of one take (gives us the random-clip variation requirement too).
- **#2 Fridge room tone** — only if someone's kitchen is quiet.

## Already in the project

| File | What | Source |
|---|---|---|
| `Assets/Audio/Kettle_SteamWand.wav` | #12 steam wand | Own recording, Azal Tayyab |
| `Assets/Audio/CafeNightAmbience_Unified.mp3` | combined #1–#4 (5 s, too short, will be replaced by separate loops) | ElevenLabs |
| 6 Freesound WAVs in the repo root | door bell, call bell, coffee cup, register, kettle beep, footstep | Freesound (CC0 / CC-BY, links in README §8) — will be moved into Assets/Audio and renamed, usable as backup for any row nobody records |

## Who does what

| Person | Task |
|---|---|
| Merve | pick + record 2 sounds, send raw files; licence lines in README §8 |
| Azal | pick + record 2 sounds (kettle already counts), ElevenLabs generation for the "no" rows |
| Ömer | convert/trim/normalize all files, Audio Mixer routing, 3D sources, SoundBank wiring, README sound list, gameplay video |
