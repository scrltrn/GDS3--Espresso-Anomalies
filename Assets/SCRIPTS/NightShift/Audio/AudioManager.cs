// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace NightShift.Audio
{
    /// <summary>
    /// Manages all 25 GDD audio cues, layered time-of-night ambience, pitch-driven milk steaming,
    /// extraction sputtering cues, and synthesized PCM fallbacks when a SoundBankSO slot is empty.
    /// Routing: every AudioSource goes to the Music, SFX or Ambience group of the SoundBank's mixer.
    /// Spatial: world sounds (footsteps, door bell, brewing loops, cup slide, finger tapping, neon) play
    /// as 3D mono at their object; music, ambience beds and UI stay 2D.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private SoundBankSO soundBank;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.7f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

        private AudioMixerGroup _grpMusic, _grpSfx, _grpAmbience;
        private readonly List<AudioSource> _spatialPool = new List<AudioSource>();
        private const int SpatialPoolSize = 8;
        private const float SpatialMinDistance = 0.7f;
        private const float SpatialMaxDistance = 14f;

        private AudioSource _musicSource;
        private AudioSource _rainSource;
        private AudioSource _roomToneSource;
        private AudioSource _neonBuzzSource;
        private AudioSource _nightDroneSource;

        private AudioSource _grinderSource;
        private AudioSource _extractionSource;
        private AudioSource _steamSource;
        private AudioSource _oneShotSource;

        // Synthesized fallback clips so zero slots ever play silence
        private AudioClip _fbRain, _fbRoom, _fbNeon, _fbDrone, _fbLofi;
        private AudioClip _fbBell, _fbStep, _fbSwitch, _fbGrinder, _fbTamp;
        private AudioClip _fbExtract, _fbSteam, _fbCupSlide, _fbCoins, _fbClipboard;
        private AudioClip _fbFingerTap, _fbAlarm, _fbMimicReveal, _fbMimicAttack;
        private AudioClip _fbRepLoss, _fbNote, _fbClick, _fbPass, _fbFail;
        private AudioClip _fbUncanny, _fbScare;
        private AudioSource _scareSource;
        private bool _scareSilence;

        /// <summary>Mutes music and ambience instantly (the silence before a scare). Cleared by the next shift start.</summary>
        public void SetScareSilence(bool on) => _scareSilence = on;

        /// <summary>#24 Short, quiet wrongness cue when a Mimic's answer slips: a detuned tone under a crackle.</summary>
        public void PlayUncannyTell() => PlayOneShot(soundBank?.UncannyTell, _fbUncanny, 0.62f, Random.Range(0.94f, 1.0f));

        /// <summary>#25 The jumpscare hit. Plays on its own source at full volume (ignores the SFX slider on purpose).</summary>
        public void PlayJumpscare()
        {
            AudioClip clip = Pick(soundBank?.JumpscareSting, _fbScare);
            if (clip == null) return;
            if (_scareSource == null)
            {
                _scareSource = CreateLoopSource("SFX_Scare", false);
                _scareSource.spatialBlend = 0f;
                _scareSource.outputAudioMixerGroup = _grpSfx;
            }
            _scareSource.volume = 1f;
            _scareSource.pitch = 1f;
            _scareSource.PlayOneShot(clip, 1f);
        }

        private float _droneTargetBlend;
        private float _neonTargetBlend;
        private bool _isPausedDuck;
        private bool _usingUnifiedAmbience;

        public float MusicVolume => musicVolume;
        public float SfxVolume => sfxVolume;
        public SoundBankSO SoundBank => soundBank;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveMixerGroups();
            BuildSources();
            GenerateFallbackClips();
            StartAmbienceAndMusic();
        }

        public void AssignSoundBank(SoundBankSO bank)
        {
            soundBank = bank;
        }

        // ─── Mixer routing ───────────────────────────────────────────────────────

        private void ResolveMixerGroups()
        {
            AudioMixer mixer = soundBank != null ? soundBank.Mixer : null;
            if (mixer == null) mixer = Resources.Load<AudioMixer>("NightShiftMixer");
            if (mixer == null)
            {
                Debug.LogWarning("[AudioManager] No AudioMixer assigned on the SoundBank; sources play unrouted.");
                return;
            }
            _grpMusic    = FirstGroup(mixer, "Music");
            _grpSfx      = FirstGroup(mixer, "SFX");
            _grpAmbience = FirstGroup(mixer, "Ambience");
        }

        private static AudioMixerGroup FirstGroup(AudioMixer mixer, string name)
        {
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            if (groups == null || groups.Length == 0)
            {
                Debug.LogWarning($"[AudioManager] Mixer group '{name}' not found.");
                return null;
            }
            return groups[0];
        }

        private void BuildSources()
        {
            _musicSource      = CreateLoopSource("Music_LoFi", true, _grpMusic);
            _rainSource       = CreateLoopSource("Ambience_Rain", true, _grpAmbience);
            _roomToneSource   = CreateLoopSource("Ambience_RoomTone", true, _grpAmbience);
            _neonBuzzSource   = CreateLoopSource("Ambience_NeonBuzz", true, _grpAmbience);
            _nightDroneSource = CreateLoopSource("Ambience_NightDrone", true, _grpAmbience);

            // Brewing loops are world sounds: 3D mono, re-parented to the station that uses them.
            _grinderSource    = CreateLoopSource("Loop_Grinder", true, _grpSfx);
            _extractionSource = CreateLoopSource("Loop_Extraction", true, _grpSfx);
            _steamSource      = CreateLoopSource("Loop_SteamWand", true, _grpSfx);
            MakeSpatial(_grinderSource);
            MakeSpatial(_extractionSource);
            MakeSpatial(_steamSource);

            _oneShotSource    = CreateLoopSource("SFX_OneShots_2D", false, _grpSfx);

            for (int i = 0; i < SpatialPoolSize; i++)
            {
                var src = CreateLoopSource($"SFX_3D_{i}", false, _grpSfx);
                MakeSpatial(src);
                _spatialPool.Add(src);
            }
        }

        private AudioSource CreateLoopSource(string childName, bool loop) => CreateLoopSource(childName, loop, _grpSfx);

        private AudioSource CreateLoopSource(string childName, bool loop, AudioMixerGroup group)
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = group;
            return src;
        }

        private static void MakeSpatial(AudioSource src)
        {
            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = SpatialMinDistance;
            src.maxDistance = SpatialMaxDistance;
            src.dopplerLevel = 0f;
            src.spread = 20f;
        }

        /// <summary>Parents a brewing loop source to the station that drives it so it plays from the machine.</summary>
        private static void Anchor(AudioSource src, Transform anchor)
        {
            if (src == null || anchor == null || src.transform.parent == anchor) return;
            src.transform.SetParent(anchor, false);
            src.transform.localPosition = Vector3.zero;
        }

        /// <summary>#3 Neon buzz plays from the sign itself (3D). Called by CafeAtmosphereController.</summary>
        public void AttachNeonBuzz(Transform neonSign)
        {
            if (_neonBuzzSource == null || neonSign == null) return;
            Anchor(_neonBuzzSource, neonSign);
            MakeSpatial(_neonBuzzSource);
            _neonBuzzSource.minDistance = 1.2f;
            _neonBuzzSource.maxDistance = 9f;
        }

        private AudioSource GetSpatialSource()
        {
            foreach (var s in _spatialPool) if (!s.isPlaying) return s;
            return _spatialPool.Count > 0 ? _spatialPool[Random.Range(0, _spatialPool.Count)] : null;
        }

        private void PlayOneShotAt(AudioClip custom, AudioClip fallback, float volumeScale, float pitch, Vector3 worldPos)
        {
            AudioClip clip = Pick(custom, fallback);
            if (clip == null) return;
            AudioSource src = GetSpatialSource();
            if (src == null) { PlayOneShot(custom, fallback, volumeScale, pitch); return; }
            src.transform.position = worldPos;
            src.pitch = pitch;
            src.volume = sfxVolume;
            src.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        private static AudioClip PickVariation(AudioClip[] variations, AudioClip single)
        {
            if (variations != null && variations.Length > 0)
            {
                AudioClip c = variations[Random.Range(0, variations.Length)];
                if (c != null) return c;
            }
            return single;
        }

        private void StartAmbienceAndMusic()
        {
            _usingUnifiedAmbience = soundBank != null && soundBank.UnifiedCafeAmbience != null;

            _musicSource.clip      = Pick(soundBank != null ? soundBank.LofiBackgroundTrack : null, _fbLofi);
            _grinderSource.clip    = Pick(soundBank != null ? soundBank.CoffeeGrinder : null, _fbGrinder);
            _extractionSource.clip = Pick(soundBank != null ? soundBank.EspressoExtraction : null, _fbExtract);
            _steamSource.clip      = Pick(soundBank != null ? soundBank.MilkSteamWand : null, _fbSteam);

            _musicSource.Play();

            if (_usingUnifiedAmbience)
            {
                _rainSource.clip = soundBank.UnifiedCafeAmbience;
                _rainSource.Play();

                if (soundBank.LowNightDrone != null)
                {
                    _nightDroneSource.clip = soundBank.LowNightDrone;
                    _nightDroneSource.Play();
                }
            }
            else
            {
                _rainSource.clip       = Pick(soundBank != null ? soundBank.RainOnWindow : null, _fbRain);
                _roomToneSource.clip   = Pick(soundBank != null ? soundBank.CafeRoomTone : null, _fbRoom);
                _neonBuzzSource.clip   = Pick(soundBank != null ? soundBank.NeonSignBuzz : null, _fbNeon);
                _nightDroneSource.clip = Pick(soundBank != null ? soundBank.LowNightDrone : null, _fbDrone);

                _rainSource.Play();
                _roomToneSource.Play();
                _neonBuzzSource.Play();
                _nightDroneSource.Play();
            }

            ApplyVolumes();
        }

        private void Update()
        {
            ApplyVolumes();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            ApplyVolumes();
        }

        public void SetPausedDuck(bool paused)
        {
            _isPausedDuck = paused;
            ApplyVolumes();
        }

        /// <summary>
        /// Updates ambient layers across the shift (progress 0.0 = 18:00, 0.5 = 00:00, 1.0 = 06:00).
        /// </summary>
        public void UpdateTimeOfNightAmbience(float normalizedShiftProgress, float neonFlickerFactor)
        {
            // Neon buzz active from 18:00 onward, modulated by neon flicker
            _neonTargetBlend = Mathf.Clamp01(0.25f + normalizedShiftProgress * 0.55f) * Mathf.Lerp(0.4f, 1.0f, neonFlickerFactor);

            // Low night drone creeps in after 00:00 (normalized >= 0.5)
            _droneTargetBlend = normalizedShiftProgress >= 0.5f
                ? Mathf.Clamp01((normalizedShiftProgress - 0.5f) * 2.2f)
                : 0f;
        }

        private void ApplyVolumes()
        {
            float duck = _scareSilence ? 0f : (_isPausedDuck ? 0.45f : 1.0f);

            if (_musicSource != null) _musicSource.volume = musicVolume * 0.36f * duck;

            if (_usingUnifiedAmbience)
            {
                if (_rainSource != null) _rainSource.volume = sfxVolume * 0.62f * duck;
                if (_roomToneSource != null) _roomToneSource.volume = 0f;
                if (_neonBuzzSource != null) _neonBuzzSource.volume = 0f;
                bool hasRealDrone = soundBank != null && soundBank.LowNightDrone != null;
                if (_nightDroneSource != null) _nightDroneSource.volume = hasRealDrone ? musicVolume * 0.42f * _droneTargetBlend * duck : 0f;
            }
            else
            {
                if (_rainSource != null) _rainSource.volume = sfxVolume * 0.26f * duck;
                if (_roomToneSource != null) _roomToneSource.volume = sfxVolume * 0.18f * duck;
                if (_neonBuzzSource != null) _neonBuzzSource.volume = sfxVolume * 0.14f * _neonTargetBlend * duck;
                if (_nightDroneSource != null) _nightDroneSource.volume = musicVolume * 0.42f * _droneTargetBlend * duck;
            }

            if (_oneShotSource != null) _oneShotSource.volume = sfxVolume;
        }

        // ─── Continuous Brewing Loops (#9, #11, #12) ─────────────────────────────

        public void SetGrinderLoop(bool active, Transform anchor = null)
        {
            if (_grinderSource == null) return;
            Anchor(_grinderSource, anchor);
            _grinderSource.volume = sfxVolume * 0.55f;
            if (active && !_grinderSource.isPlaying) _grinderSource.Play();
            else if (!active && _grinderSource.isPlaying) _grinderSource.Stop();
        }

        /// <summary>
        /// #11 Espresso extraction: pump (0..0.2), smooth pour (0.2..0.88), sputtering near burning (>0.88).
        /// </summary>
        public void SetExtractionLoop(bool active, float extractionProgress, Transform anchor = null)
        {
            if (_extractionSource == null) return;
            Anchor(_extractionSource, anchor);
            if (!active)
            {
                if (_extractionSource.isPlaying) _extractionSource.Stop();
                return;
            }

            if (!_extractionSource.isPlaying) _extractionSource.Play();

            if (extractionProgress < 0.22f)
            {
                _extractionSource.pitch = 0.82f;
                _extractionSource.volume = sfxVolume * 0.52f;
            }
            else if (extractionProgress <= 0.88f)
            {
                _extractionSource.pitch = Mathf.Lerp(0.95f, 1.12f, (extractionProgress - 0.22f) / 0.66f);
                _extractionSource.volume = sfxVolume * 0.58f;
            }
            else
            {
                // Sputtering warning before burning
                float sputter = Mathf.PerlinNoise(Time.time * 26f, 1.7f);
                _extractionSource.pitch = 1.28f + sputter * 0.35f;
                _extractionSource.volume = sfxVolume * (0.42f + sputter * 0.35f);
            }
        }

        /// <summary>
        /// #12 Milk steam wand: pitch rises smoothly as milk heats (0 = cold 20C, ~0.68 = sweet spot 65C, 1 = scalding 95C).
        /// </summary>
        public void SetSteamLoop(bool active, float normalizedTemp, Transform anchor = null)
        {
            if (_steamSource == null) return;
            Anchor(_steamSource, anchor);
            if (!active)
            {
                if (_steamSource.isPlaying) _steamSource.Stop();
                return;
            }

            if (!_steamSource.isPlaying) _steamSource.Play();
            _steamSource.pitch = Mathf.Lerp(0.80f, 1.52f, Mathf.Clamp01(normalizedTemp));
            _steamSource.volume = sfxVolume * 0.50f;
        }

        public void StopAllBrewingLoops()
        {
            SetGrinderLoop(false);
            SetExtractionLoop(false, 0f);
            SetSteamLoop(false, 0f);
        }

        // ─── One-Shot Triggers (#6 - #8, #10, #13 - #23) ─────────────────────────

        // 2D versions (UI / no known position)
        public void PlayDoorBell()       => PlayOneShot(soundBank?.DoorBell, _fbBell, 0.78f, 1f);
        public void PlayFootstep()       => PlayOneShot(PickVariation(soundBank?.PatronFootstepVariations, soundBank?.PatronFootsteps), _fbStep, 0.58f, Random.Range(0.92f, 1.08f));
        public void PlayStationSwitch()  => PlayOneShot(soundBank?.StationSwitch, _fbSwitch, 0.45f, Random.Range(0.96f, 1.04f));
        public void PlayTamp()           => PlayOneShot(soundBank?.Tamp, _fbTamp, 0.70f, Random.Range(0.95f, 1.05f));
        public void PlayCupSlide()       => PlayOneShot(soundBank?.CupSlidesOnCounter, _fbCupSlide, 0.65f, 1f);
        public void PlayFingerTap()      => PlayOneShot(soundBank?.ImpatientFingerTapping, _fbFingerTap, 0.48f, Random.Range(0.95f, 1.12f));

        // 3D versions: world sounds play from where they happen (door, patron, machine, counter)
        public void PlayDoorBell(Vector3 at)   => PlayOneShotAt(soundBank?.DoorBell, _fbBell, 0.85f, 1f, at);
        public void PlayFootstep(Vector3 at)   => PlayOneShotAt(PickVariation(soundBank?.PatronFootstepVariations, soundBank?.PatronFootsteps), _fbStep, 0.70f, Random.Range(0.92f, 1.08f), at);
        public void PlayTamp(Vector3 at)       => PlayOneShotAt(soundBank?.Tamp, _fbTamp, 0.75f, Random.Range(0.95f, 1.05f), at);
        public void PlayCupSlide(Vector3 at)   => PlayOneShotAt(soundBank?.CupSlidesOnCounter, _fbCupSlide, 0.70f, Random.Range(0.97f, 1.03f), at);
        public void PlayFingerTap(Vector3 at)  => PlayOneShotAt(soundBank?.ImpatientFingerTapping, _fbFingerTap, 0.55f, Random.Range(0.95f, 1.12f), at);

        public void PlayCoinsAndTip(bool perfectTip)
        {
            AudioClip clip = PickVariation(soundBank?.CoinVariations, soundBank?.CoinsAndTip);
            PlayOneShot(clip, _fbCoins, 0.80f, perfectTip ? 1.14f : Random.Range(0.97f, 1.03f));
        }

        public void PlayIdClipboard()    => PlayOneShot(soundBank?.IdCardAndClipboard, _fbClipboard, 0.62f, Random.Range(0.96f, 1.05f));
        public void PlaySecurityAlarm()  => PlayOneShot(soundBank?.SecurityAlarm, _fbAlarm, 0.85f, 1f);
        public void PlayMimicReveal()    => PlayOneShot(soundBank?.MimicRevealStinger, _fbMimicReveal, 0.92f, 1f);
        public void PlayMimicAttack()    => PlayOneShot(soundBank?.MimicAttackGlitch, _fbMimicAttack, 1.0f, 1f);
        public void PlayRepLoss()        => PlayOneShot(soundBank?.WrongDrinkOrRepLoss, _fbRepLoss, 0.78f, 0.95f);
        public void PlayManagementNote() => PlayOneShot(soundBank?.ManagementNote, _fbNote, 0.72f, 1f);
        public void PlayButtonClick()    => PlayOneShot(soundBank?.ButtonClick, _fbClick, 0.50f, Random.Range(0.97f, 1.03f));

        public void PlayShiftEndJingle(bool passed)
        {
            StopAllBrewingLoops();
            if (passed) PlayOneShot(soundBank?.ShiftPassJingle, _fbPass, 0.88f, 1f);
            else PlayOneShot(soundBank?.ShiftFailJingle, _fbFail, 0.88f, 1f);
        }

        private void PlayOneShot(AudioClip custom, AudioClip fallback, float volumeScale, float pitch)
        {
            AudioClip clip = Pick(custom, fallback);
            if (clip == null || _oneShotSource == null) return;
            _oneShotSource.pitch = pitch;
            _oneShotSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale * sfxVolume));
        }

        private static AudioClip Pick(AudioClip custom, AudioClip fallback)
        {
            return custom != null ? custom : fallback;
        }

        // ─── Procedural PCM Synthesizer (5 ms fade envelopes, zero clicks) ───────

        private void GenerateFallbackClips()
        {
            const int sr = 22050;
            var rng = new System.Random(1806);

            _fbRain = MakeClip("FB_Rain", sr, 4.0f, (t, i, n) =>
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float mod = 0.82f + 0.18f * Mathf.Sin(t * Mathf.PI * 0.5f);
                return white * 0.18f * mod;
            }, lowPassAlpha: 0.14f);

            _fbRoom = MakeClip("FB_RoomTone", sr, 3.0f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.16f +
                Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.08f);

            _fbNeon = MakeClip("FB_NeonBuzz", sr, 2.5f, (t, i, n) =>
            {
                float stutter = Mathf.Sin(t * 19f) > -0.55f ? 1f : 0.15f;
                float saw = (t * 100f % 1f) * 2f - 1f;
                return saw * 0.14f * stutter;
            }, lowPassAlpha: 0.25f);

            _fbDrone = MakeClip("FB_NightDrone", sr, 4.0f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.24f +
                Mathf.Sin(2f * Mathf.PI * 55.5f * t) * 0.20f +
                Mathf.Sin(2f * Mathf.PI * 82.4f * t) * 0.12f);

            // Warm 8-second lo-fi chord progression (Fmaj7 -> Em7 -> Dm7 -> Cmaj7)
            float[][] chords =
            {
                new[] { 174.61f, 220.00f, 261.63f, 329.63f },
                new[] { 164.81f, 196.00f, 246.94f, 293.66f },
                new[] { 146.83f, 174.61f, 220.00f, 261.63f },
                new[] { 130.81f, 164.81f, 196.00f, 246.94f }
            };
            _fbLofi = MakeClip("FB_LoFi", sr, 8.0f, (t, i, n) =>
            {
                int cIdx = Mathf.Clamp((int)(t / 2.0f), 0, 3);
                float localT = t % 2.0f;
                float env = Mathf.Exp(-localT * 0.85f) * Mathf.Clamp01(localT * 25f);
                float sum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * chords[cIdx][k] * t) * 0.11f;
                }
                return sum * env;
            });

            _fbBell = MakeClip("FB_DoorBell", sr, 0.75f, (t, i, n) =>
            {
                float f = t < 0.16f ? 1046.5f : 783.99f;
                float lt = t < 0.16f ? t : t - 0.16f;
                return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-lt * 6.5f) * 0.45f;
            });

            _fbStep = MakeClip("FB_Footstep", sr, 0.09f, (t, i, n) =>
                ((float)(rng.NextDouble() * 2.0 - 1.0) * 0.3f + Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.35f) * Mathf.Exp(-t * 36f),
                lowPassAlpha: 0.30f);

            _fbSwitch = MakeClip("FB_StationSwitch", sr, 0.07f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(420f, 220f, t / 0.07f) * t) * Mathf.Exp(-t * 42f) * 0.4f);

            _fbGrinder = MakeClip("FB_Grinder", sr, 0.8f, (t, i, n) =>
            {
                float nse = (float)(rng.NextDouble() * 2.0 - 1.0);
                float motor = Mathf.Sin(2f * Mathf.PI * 135f * t);
                return (nse * 0.28f + motor * 0.22f) * (0.8f + 0.2f * Mathf.Sin(t * 55f));
            }, lowPassAlpha: 0.35f);

            _fbTamp = MakeClip("FB_Tamp", sr, 0.16f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(170f, 65f, t / 0.16f) * t) * Mathf.Exp(-t * 22f) * 0.65f);

            _fbExtract = MakeClip("FB_Extraction", sr, 1.2f, (t, i, n) =>
            {
                float pump = Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.20f;
                float pour = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.22f;
                return pump + pour;
            }, lowPassAlpha: 0.24f);

            _fbSteam = MakeClip("FB_Steam", sr, 1.0f, (t, i, n) =>
                (float)(rng.NextDouble() * 2.0 - 1.0) * 0.28f, lowPassAlpha: 0.48f);

            _fbCupSlide = MakeClip("FB_CupSlide", sr, 0.24f, (t, i, n) =>
                ((float)(rng.NextDouble() * 2.0 - 1.0) * 0.22f + Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.10f) * Mathf.Exp(-t * 9f),
                lowPassAlpha: 0.22f);

            _fbCoins = MakeClip("FB_Coins", sr, 0.38f, (t, i, n) =>
            {
                float c1 = Mathf.Sin(2f * Mathf.PI * 1760f * t) * Mathf.Exp(-t * 16f);
                float c2 = t > 0.09f ? Mathf.Sin(2f * Mathf.PI * 2349f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 14f) : 0f;
                return (c1 + c2) * 0.36f;
            });

            _fbClipboard = MakeClip("FB_Clipboard", sr, 0.14f, (t, i, n) =>
                (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 20f) * 0.32f, lowPassAlpha: 0.42f);

            _fbFingerTap = MakeClip("FB_FingerTap", sr, 0.055f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * 540f * t) * Mathf.Exp(-t * 55f) * 0.42f);

            _fbAlarm = MakeClip("FB_Alarm", sr, 0.65f, (t, i, n) =>
            {
                float freq = ((int)(t * 8f) % 2 == 0) ? 680f : 510f;
                return Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * freq * t) * 1.8f, -0.5f, 0.5f);
            });

            _fbMimicReveal = MakeClip("FB_MimicReveal", sr, 0.95f, (t, i, n) =>
            {
                float f = 240f + Mathf.Sin(t * 62f) * 190f;
                float glitch = Mathf.Sin(2f * Mathf.PI * f * t) * ((int)(t * 28f) % 3 == 0 ? -1f : 1f);
                return glitch * Mathf.Exp(-t * 2.4f) * 0.52f;
            });

            _fbMimicAttack = MakeClip("FB_MimicAttack", sr, 1.5f, (t, i, n) =>
            {
                float sub = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, t / 1.5f) * t) * 0.55f;
                float harsh = ((float)(rng.NextDouble() * 2.0 - 1.0)) * (((int)(t * 36f) % 2 == 0) ? 0.55f : 0.1f);
                return Mathf.Clamp((sub + harsh) * Mathf.Exp(-t * 1.5f), -0.85f, 0.85f);
            });

            _fbRepLoss = MakeClip("FB_RepLoss", sr, 0.28f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(190f, 95f, t / 0.28f) * t) * Mathf.Exp(-t * 9f) * 0.55f);

            _fbNote = MakeClip("FB_Note", sr, 0.18f, (t, i, n) =>
                ((float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f + Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.2f) * Mathf.Exp(-t * 16f),
                lowPassAlpha: 0.5f);

            _fbClick = MakeClip("FB_Click", sr, 0.03f, (t, i, n) =>
                Mathf.Sin(2f * Mathf.PI * 980f * t) * Mathf.Exp(-t * 90f) * 0.35f);

            float[] winNotes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            _fbPass = MakeClip("FB_ShiftPass", sr, 0.95f, (t, i, n) =>
            {
                int idx = Mathf.Clamp((int)(t / 0.20f), 0, 3);
                float lt = t - idx * 0.20f;
                return Mathf.Sin(2f * Mathf.PI * winNotes[idx] * t) * Mathf.Exp(-lt * 5.0f) * 0.42f;
            });

            // Uncanny tell: a slightly detuned pair of tones sliding apart under a soft crackle, 0.55 s
            _fbUncanny = MakeClip("FB_Uncanny", sr, 0.55f, (t, i, n) =>
            {
                float a = Mathf.Sin(2f * Mathf.PI * 196f * t);
                float b = Mathf.Sin(2f * Mathf.PI * (196f + 9f + t * 40f) * t);
                float crackle = ((float)(rng.NextDouble() * 2.0 - 1.0)) * (((int)(t * 90f) % 7 == 0) ? 0.35f : 0.04f);
                float env = Mathf.Min(1f, t * 25f) * Mathf.Exp(-t * 4.5f);
                return ((a + b) * 0.22f + crackle) * env;
            }, lowPassAlpha: 0.35f);

            // Jumpscare: 25 ms of nothing, then a full-band burst + 42 Hz sub + rising screech, a second hit at 0.22 s, 1.6 s tail
            _fbScare = MakeClip("FB_Jumpscare", sr, 1.6f, (t, i, n) =>
            {
                if (t < 0.025f) return 0f;
                float lt = t - 0.025f;
                float hit = Mathf.Exp(-lt * 6f) + (lt > 0.22f ? Mathf.Exp(-(lt - 0.22f) * 7f) * 0.8f : 0f);
                float noise = ((float)(rng.NextDouble() * 2.0 - 1.0)) * 0.9f * hit;
                float sub = Mathf.Sin(2f * Mathf.PI * 42f * lt) * 0.85f * Mathf.Exp(-lt * 1.6f);
                float screechF = Mathf.Lerp(700f, 2400f, Mathf.Clamp01(lt * 2.5f));
                float screech = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * screechF * lt) * 3f, -1f, 1f) * 0.55f * Mathf.Exp(-lt * 2.2f);
                float growl = Mathf.Sin(2f * Mathf.PI * 95f * lt + Mathf.Sin(lt * 60f) * 3f) * 0.4f * Mathf.Exp(-lt * 1.2f);
                return Mathf.Clamp(noise + sub + screech + growl, -0.95f, 0.95f);
            });

            float[] loseNotes = { 392.0f, 349.23f, 311.13f, 261.63f };
            _fbFail = MakeClip("FB_ShiftFail", sr, 1.1f, (t, i, n) =>
            {
                int idx = Mathf.Clamp((int)(t / 0.24f), 0, 3);
                float lt = t - idx * 0.24f;
                return Mathf.Sin(2f * Mathf.PI * loseNotes[idx] * t) * Mathf.Exp(-lt * 4.2f) * 0.42f;
            });
        }

        private delegate float SampleFn(float timeSec, int index, int totalSamples);

        private static AudioClip MakeClip(string clipName, int sampleRate, float durationSec, SampleFn fn, float lowPassAlpha = 1f)
        {
            int count = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[count];
            int fadeSamples = Mathf.Min(count / 4, Mathf.Max(16, Mathf.RoundToInt(sampleRate * 0.005f)));
            float prev = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / sampleRate;
                float raw = fn(t, i, count);
                if (lowPassAlpha < 0.999f)
                {
                    prev += lowPassAlpha * (raw - prev);
                    raw = prev;
                }

                float env = 1f;
                if (i < fadeSamples) env = (float)i / fadeSamples;
                else if (i > count - fadeSamples) env = (float)(count - i) / fadeSamples;

                data[i] = Mathf.Clamp(raw * env, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
