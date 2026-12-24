# AI Prompt Log — Night Shift: Espresso & Anomalies

Team Triple T · Game Studio final · Unity 6000.4

This log records how AI tools were used while building the game. One entry per
working session or feature. Every piece of AI-assisted code was read, run in the
editor and tested in Play mode by the team member who committed it before it went
into the repository. Scripts that were written with AI assistance carry a one-line
`// AI-assisted` header pointing to this file.

**Tools used**

| Tool | Used for |
|---|---|
| Claude Code (Anthropic), connected to the Unity Editor through the Unity-MCP plugin | C# gameplay/UI code, editor scene-builder scripts, Play-mode testing, screenshots, build |
| Gemini / Antigravity | Early scaffolding of the NightShift scripts and scene (Dec 2026, weeks 1–2) |
| Ollama + `llama3.2:3b` (runtime, inside the game) | Patron dialogue answers when the player presses ASK. See README section 4b |
| ElevenLabs | Midnight café ambience loop (audio asset, see README credits) |
| Claude Code + ffmpeg | Picking the shots and cutting the 45 s trailer from our own gameplay recording |

**Not used for:** 3D models made in Blender, hand-recorded sound effects, the
README design text and the gameplay recording itself (the trailer was cut from it with AI help, see the last entry).

---

## Entries

Format: date · member · prompt (summarised in our own words) · result · what we changed or checked.

### 2026-12-15 · Ömer (Cerezzass) · First 3D café scene
- **Prompt:** build a first-person café scene in Unity with brewing stations, patrons that walk to the counter, an ID-card anomaly check, a shift loop with reputation/breach counters, an audio manager with named slots and a HUD.
- **Result:** the `NightShift` folder (Core, Brewing, Patrons, Player, UI, Audio) and the `NightShiftSceneBuilder` editor script that assembles the scene.
- **Checked/changed:** played every station by hand, re-tuned patience and drink timings, replaced placeholder materials with our palette. *(Entry reconstructed from commit `34af8ff`.)*

### 2026-12-16 · Ömer (Cerezzass) · Tutorial, Blender models, typewriter UI
- **Prompt:** add a tutorial shift, wire the Blender café models, swinging door, passing traffic and a ticking wall clock; switch UI to the typewriter font.
- **Result:** tutorial flow in `NightShiftGameManager`, `CafeDoorController`, `PassingTrafficController`, `CafeWallClock`.
- **Checked/changed:** models are our own Blender exports; door timing and traffic density were tuned by hand. *(Reconstructed from commit `aae2589`.)*

### 2026-12-22 · Merve (scrltrn) · Physical tells for Mimic patrons
- **Prompt:** when an anomaly patron arrives, sometimes (not always) give the body a visible defect: missing eye, third eye, very tall, shrunken, ashen skin, backwards face, wide eyes, tilted head.
- **Result:** `PhysicalTell` enum in `PatronData.cs`, `ApplyPhysicalTell` in `PatronController.cs`, 40 % bonus-tell chance in `IDCardGenerator.cs`.
- **Checked/changed:** eyes were invisible at first (buried inside the FBX head); we measured the face surface and moved them out. Verified each tell with Play-mode screenshots.

### 2026-12-22 · Merve (scrltrn) · Simpler ID checks, real patron photo on the ID
- **Prompt:** the clipboard is too confusing. Keep only rules the player can see (CR- prefix, expiry before 12/2026, seal, photo and accessory match, duplicate visitor), tidy the ID card UI, and render the actual patron's face as the ID photo.
- **Result:** `PatronPortraitRenderer.cs` (offscreen camera on a hidden layer), redesigned ID card in `NightShiftSceneBuilder`, simplified `IDCardGenerator`.
- **Checked/changed:** URP directional light ignored the layer mask, so the AI's first version lit nothing; we switched to point lights. Rule strip text was rewritten by us.

### 2026-12-22 · Azal (cinnominbon) · Longer patience and ASK questions
- **Prompt:** raise patron patience, add an ASK button with a few small-talk questions; a Mimic should sometimes answer strangely so the player can catch it.
- **Result:** `PatronInterrogation.cs` (5 questions, human and mimic answer pools), `QuestionPatienceCostSeconds`, ASK button on the ID card.
- **Checked/changed:** base patience set to 95 s after playtesting; the scene value had overridden the code default, fixed by hand. Questions and canned answers were rewritten in our own voice.

### 2026-12-22 · Azal (cinnominbon) · Local LLM patron answers (Ollama)
- **Prompt:** replace canned answers with a local model. Build a system prompt per patron (human vs. Mimic whose mask slips), call Ollama's `/api/chat`, keep a fallback when the model is missing or slow.
- **Result:** `OllamaPatronBrain.cs`: probe + warm-up on shift start, 20 s timeout, `num_predict 60`, cleans the reply (strips quotes/speaker tags, caps length), disables itself after two failures and falls back to the canned pool.
- **Checked/changed:** first version timed out because the warm-up overlapped the first question; we made `IsAvailable` true only after warm-up. Model choice (`llama3.2:3b`, ~2 GB, fully on a RTX 3060 Ti) is ours. README section 4b documents setup. Licence: Llama 3.2 Community License; runs locally, so a play costs nothing.

### 2026-12-22 · Ömer (Cerezzass) · Title font everywhere, look around with the card open, ASK counter
- **Prompt:** use the main-menu title font on all UI, let the player drag-look while the ID card is open, show how many questions are left.
- **Result:** `MakeTmp` defaults to the typewriter font, `UpdateOverlayLook` in `HybridFPSController.cs` (yaw ±70°, pitch ±40°), ASK button label with remaining count.
- **Checked/changed:** look limits and the spring-back were tuned by feel in Play mode.

### 2026-12-22 · Ömer (Cerezzass) · Jumpscare, uncanny feedback, Mimic debrief
- **Prompt:** flicker the lights and play a sound when a Mimic answers strangely; on losing, make the last patron lunge at the camera with a loud sting before the end screen; list every Mimic and what happened to it on the end screen.
- **Result:** `DeathScareThenEnd` coroutine (blackout, lunge from 2.6 m to 0.95 m in 0.22 s, point light pulse, glitch flash), `PlayJumpscare`/`PlayUncannyTell` in `AudioManager.cs`, `MimicLog` + `endMimicLogText` debrief.
- **Checked/changed:** four iterations on framing (head out of frame, overexposed light, too close). Final distances and light values are ours. Jumpscare clip is procedural, no third-party audio.

### 2026-12-22 · Ömer (Cerezzass) · Windows build
- **Prompt:** build a Windows player so we can record the gameplay video.
- **Result:** `Builds/Windows/NightShift.exe` (not committed, see `.gitignore`), fullscreen-window, product name "Night Shift".
- **Checked/changed:** played the build start to finish before recording.

### 2026-12-22 · Ömer (Cerezzass) · Trailer cut
- **Prompt:** analyse our 8:48 gameplay recording and cut a 45-second trailer that shows the title, the core loop and one AI moment, using only readable, important shots.
- **Result:** contact sheets and audio-peak analysis to find the shots, then an ffmpeg cut list: main menu, brewing, first ID check, "Reject Mimic" menu board, Viktor's ID card and his uncanny LLM answer, the ASK dialogue, glitch flash, jumpscare, title card in the game's typewriter font. Output `NightShift_Trailer.mp4`, 1920×1080, 45 s.
- **Checked/changed:** the recording is ours and was not altered; we reviewed every cut on a contact sheet and confirmed the jumpscare frame landed inside the clip. No AI-generated footage or audio.

### 2026-12-25 · Ömer (Cerezzass) · Sound final: recordings, ElevenLabs, mixer, 3D audio
- **Prompt:** turn the DGD725 brief into a sound plan; convert our phone recordings (Azal: footsteps, coins, kettle; Merve: door bell, cup slide, wooden tap) into 48 kHz 16-bit WAVs normalized to -1 dB with the course file naming; generate the remaining 18 sounds with ElevenLabs Sound Effects from our prompts; route every AudioSource to Music/SFX/Ambience mixer groups; make world sounds 3D mono at their object; add random clip variation; update the README sound list and credits.
- **Result:** `Docs/SOUND_PLAN.md`; 30 WAVs in `Assets/Audio/` (6 own recordings, 1 Freesound, 18 ElevenLabs, plus variations); `AudioManager.cs` mixer routing, 3D one-shot pool and anchored brewing loops; `SoundBankSO` mixer + variation arrays; editor menu *Night Shift → Wire Sound Bank From Assets-Audio*; README sections 7 and 8 rewritten with source per sound.
- **Checked/changed:** we listened to every clip in Unity; two ElevenLabs clips came out near-silent and were regenerated with new prompts; the old Freesound files that are no longer used were removed from the repo. Trim points, volumes and 3D distances were tuned by hand in the editor.

---

Total entries: 12. Members: Omer Yigit Satil (Cerezzass), Merve Meva Tansal (scrltrn), Azal Tayyab (cinnominbon).
