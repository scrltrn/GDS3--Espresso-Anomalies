// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System.Collections.Generic;
using NightShift.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace NightShift.EditorTools
{
    /// <summary>
    /// One-click wiring of Assets/Audio clips into the NightShiftSoundBank asset, by file name,
    /// plus the NightShiftMixer. Re-run any time a clip is replaced: nothing else in the scene changes.
    /// </summary>
    public static class NightShiftSoundBankWirer
    {
        private const string BankPath  = "Assets/Data/NightShiftSoundBank.asset";
        private const string AudioDir  = "Assets/Audio";
        private const string MixerName = "NightShiftMixer";

        // SoundBank field -> clip file name (without extension)
        private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
        {
            { nameof(SoundBankSO.RainOnWindow),           "amb_rain_window_loop_01" },
            { nameof(SoundBankSO.CafeRoomTone),           "amb_cafe_roomtone_loop_01" },
            { nameof(SoundBankSO.NeonSignBuzz),           "amb_neon_buzz_loop_01" },
            { nameof(SoundBankSO.LowNightDrone),          "amb_night_drone_loop_01" },
            { nameof(SoundBankSO.LofiBackgroundTrack),    "mus_lofi_cafe_loop_01" },
            { nameof(SoundBankSO.DoorBell),               "sfx_doorbell_ring_01" },
            { nameof(SoundBankSO.PatronFootsteps),        "fol_footstep_wood_01" },
            { nameof(SoundBankSO.StationSwitch),          "ui_station_switch_01" },
            { nameof(SoundBankSO.CoffeeGrinder),          "fol_grinder_run_loop_01" },
            { nameof(SoundBankSO.Tamp),                   "fol_tamper_press_01" },
            { nameof(SoundBankSO.EspressoExtraction),     "sfx_espresso_pour_loop_01" },
            { nameof(SoundBankSO.MilkSteamWand),          "sfx_steam_wand_loop_01" },
            { nameof(SoundBankSO.CupSlidesOnCounter),     "fol_cup_slide_counter_01" },
            { nameof(SoundBankSO.CoinsAndTip),            "sfx_coins_tip_01" },
            { nameof(SoundBankSO.IdCardAndClipboard),     "fol_clipboard_paper_01" },
            { nameof(SoundBankSO.ImpatientFingerTapping), "fol_finger_tap_loop_01" },
            { nameof(SoundBankSO.SecurityAlarm),          "sfx_alarm_security_01" },
            { nameof(SoundBankSO.MimicRevealStinger),     "sfx_mimic_reveal_01" },
            { nameof(SoundBankSO.MimicAttackGlitch),      "sfx_mimic_attack_01" },
            { nameof(SoundBankSO.WrongDrinkOrRepLoss),    "ui_rep_loss_thud_01" },
            { nameof(SoundBankSO.ManagementNote),         "ui_note_pin_01" },
            { nameof(SoundBankSO.ButtonClick),            "ui_button_click_01" },
            { nameof(SoundBankSO.ShiftPassJingle),        "mus_shift_pass_01" },
            { nameof(SoundBankSO.ShiftFailJingle),        "mus_shift_fail_01" },
            { nameof(SoundBankSO.UncannyTell),            "sfx_uncanny_tell_01" },
            { nameof(SoundBankSO.JumpscareSting),         "sfx_jumpscare_sting_01" },
        };

        private static readonly string[] FootstepVariations = { "fol_footstep_wood_01", "fol_footstep_wood_02", "fol_footstep_wood_03" };
        private static readonly string[] CoinVariations     = { "sfx_coins_tip_01", "sfx_coins_tip_02", "sfx_coins_tip_03" };

        [MenuItem("Night Shift/Wire Sound Bank From Assets-Audio")]
        public static void Wire()
        {
            var bank = AssetDatabase.LoadAssetAtPath<SoundBankSO>(BankPath);
            if (bank == null) { Debug.LogError($"[SoundBankWirer] Sound bank not found at {BankPath}"); return; }

            var so = new SerializedObject(bank);
            int ok = 0; var missing = new List<string>();

            foreach (var kv in Map)
            {
                AudioClip clip = LoadClip(kv.Value);
                var prop = so.FindProperty(kv.Key);
                if (prop == null) { missing.Add($"field {kv.Key}"); continue; }
                prop.objectReferenceValue = clip;
                if (clip != null) ok++; else missing.Add(kv.Value);
            }

            SetArray(so, nameof(SoundBankSO.PatronFootstepVariations), FootstepVariations, missing);
            SetArray(so, nameof(SoundBankSO.CoinVariations), CoinVariations, missing);

            // Separate loops replace the old 5 s combined ambience
            var unified = so.FindProperty(nameof(SoundBankSO.UnifiedCafeAmbience));
            if (unified != null) unified.objectReferenceValue = null;

            var mixerProp = so.FindProperty(nameof(SoundBankSO.Mixer));
            AudioMixer mixer = FindMixer();
            if (mixerProp != null) mixerProp.objectReferenceValue = mixer;
            if (mixer == null) missing.Add($"{MixerName}.mixer (create it: Assets/Audio > Create > Audio Mixer, groups Music / SFX / Ambience)");

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SoundBankWirer] Wired {ok}/{Map.Count} clips" + (mixer != null ? ", mixer OK" : ", mixer MISSING") +
                      (missing.Count > 0 ? "\nMissing: " + string.Join(", ", missing) : ""));
        }

        private static void SetArray(SerializedObject so, string field, string[] names, List<string> missing)
        {
            var prop = so.FindProperty(field);
            if (prop == null) { missing.Add($"field {field}"); return; }
            prop.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                AudioClip c = LoadClip(names[i]);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = c;
                if (c == null) missing.Add(names[i]);
            }
        }

        private static AudioClip LoadClip(string name)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{name}.wav")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{name}.mp3")
                ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioDir}/{name}.ogg");
        }

        private static AudioMixer FindMixer()
        {
            foreach (string guid in AssetDatabase.FindAssets($"{MixerName} t:AudioMixer"))
            {
                var m = AssetDatabase.LoadAssetAtPath<AudioMixer>(AssetDatabase.GUIDToAssetPath(guid));
                if (m != null) return m;
            }
            return null;
        }

        /// <summary>Marks every world clip mono + sets sensible import settings (3D sounds mono, beds stereo, short SFX decompressed).</summary>
        [MenuItem("Night Shift/Apply Audio Import Settings")]
        public static void ApplyImportSettings()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isBed  = file.StartsWith("amb_") || file.StartsWith("mus_");
                bool isLoop = file.Contains("_loop_");

                imp.forceToMono = !isBed;          // world + UI sounds mono, beds stereo
                imp.loadInBackground = isBed;
                var s = imp.defaultSampleSettings;
                s.loadType = isBed ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = isBed ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                s.quality = 0.8f;
                imp.defaultSampleSettings = s;
                imp.SaveAndReimport();
                n++;
                if (isLoop) { /* loop flag is set on the AudioSource, not the clip */ }
            }
            Debug.Log($"[SoundBankWirer] Import settings applied to {n} clips.");
        }
    }
}
