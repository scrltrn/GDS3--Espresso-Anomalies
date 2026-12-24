// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using UnityEngine;

namespace NightShift.Audio
{
    [CreateAssetMenu(fileName = "NightShiftSoundBank", menuName = "Night Shift/Sound Bank (23 GDD Sounds)")]
    public class SoundBankSO : ScriptableObject
    {
        [Header("Mixer")]
        [Tooltip("Audio Mixer with Music, SFX and Ambience groups under Master. Every AudioSource is routed to one of them.")]
        public UnityEngine.Audio.AudioMixer Mixer;

        [Header("Variations (random clip per play)")]
        [Tooltip("#7 Patron footstep variations. If set, a random clip is picked each step (own recording: Azal).")]
        public AudioClip[] PatronFootstepVariations;

        [Tooltip("#14 Coin variations. If set, a random clip is picked each time coins are paid.")]
        public AudioClip[] CoinVariations;

        [Header("Extra cues (#24 - #25)")]
        [Tooltip("#24 Uncanny answer tell - a Mimic's answer slips")]
        public AudioClip UncannyTell;

        [Tooltip("#25 Jumpscare sting - shift lost")]
        public AudioClip JumpscareSting;

        [Header("Ambience & Music (#1 - #5)")]
        [Tooltip("Combined seamless loop (#1 Rain + #2 Fridge/Room + #3 Neon Buzz + #4 Midnight Undertone). Overrides individual procedural ambience fallbacks when assigned.")]
        public AudioClip UnifiedCafeAmbience;

        [Tooltip("#1 Rain on window - Whole shift loop")]
        public AudioClip RainOnWindow;

        [Tooltip("#2 Café room tone (fridge hum) - Whole shift loop")]
        public AudioClip CafeRoomTone;

        [Tooltip("#3 Neon sign buzz and flicker - From 18:00")]
        public AudioClip NeonSignBuzz;

        [Tooltip("#4 Low night drone - From 00:00 (ElevenLabs: low eerie drone, slow, dark, no melody, seamless loop)")]
        public AudioClip LowNightDrone;

        [Tooltip("#5 Lo-fi background track - Title menu and shift")]
        public AudioClip LofiBackgroundTrack;

        [Header("Patron & Navigation (#6 - #8, #15 - #16)")]
        [Tooltip("#6 Door bell - Customer enters")]
        public AudioClip DoorBell;

        [Tooltip("#7 Patron footsteps (tile) - Walking in and out")]
        public AudioClip PatronFootsteps;

        [Tooltip("#8 Station switch - A/D or station focus tap")]
        public AudioClip StationSwitch;

        [Tooltip("#15 ID card and clipboard - ID close-up opens")]
        public AudioClip IdCardAndClipboard;

        [Tooltip("#16 Impatient finger tapping - Patience below 25%")]
        public AudioClip ImpatientFingerTapping;

        [Header("Coffee Brewing Foley & SFX (#9 - #13)")]
        [Tooltip("#9 Coffee grinder - While E / Click is held")]
        public AudioClip CoffeeGrinder;

        [Tooltip("#10 Tamp - Tamping step")]
        public AudioClip Tamp;

        [Tooltip("#11 Espresso extraction - Pump, pour, and late sputter")]
        public AudioClip EspressoExtraction;

        [Tooltip("#12 Milk steam wand - Pitch driven by milk temperature")]
        public AudioClip MilkSteamWand;

        [Tooltip("#13 Cup slides on counter - Space, drink served")]
        public AudioClip CupSlidesOnCounter;

        [Header("Decisions, Mimics & Economy (#14, #17 - #20)")]
        [Tooltip("#14 Coins and tip - Human accepts a drink")]
        public AudioClip CoinsAndTip;

        [Tooltip("#17 Security alarm - R, customer rejected")]
        public AudioClip SecurityAlarm;

        [Tooltip("#18 Mimic reveal stinger - ElevenLabs: short distorted glitch stinger, wet and unnatural, 1 second")]
        public AudioClip MimicRevealStinger;

        [Tooltip("#19 Mimic attack glitch - ElevenLabs: violent digital glitch attack with deep impact, 2 seconds")]
        public AudioClip MimicAttackGlitch;

        [Tooltip("#20 Wrong drink / reputation loss - Dull cup thud")]
        public AudioClip WrongDrinkOrRepLoss;

        [Header("UI & Shift Milestones (#21 - #23)")]
        [Tooltip("#21 Management note - New note pinned")]
        public AudioClip ManagementNote;

        [Tooltip("#22 Button click - Menus and pause screen")]
        public AudioClip ButtonClick;

        [Tooltip("#23a Shift pass jingle - Shift-end win summary")]
        public AudioClip ShiftPassJingle;

        [Tooltip("#23b Shift fail jingle - Shift-end loss summary")]
        public AudioClip ShiftFailJingle;
    }
}
