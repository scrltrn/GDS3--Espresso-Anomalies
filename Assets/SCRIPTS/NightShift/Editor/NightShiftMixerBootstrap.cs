// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Creates Assets/Audio/NightShiftMixer.mixer (Master -> Music, SFX, Ambience) if it does not exist,
    /// then runs the sound-bank wirer once per editor session. Uses the editor's internal
    /// AudioMixerController through reflection, because Unity has no public API to create a mixer.
    /// </summary>
    [InitializeOnLoad]
    public static class NightShiftMixerBootstrap
    {
        private const string MixerPath = "Assets/Audio/NightShiftMixer.mixer";
        private const string SessionKey = "NightShift.MixerBootstrap.Done";

        static NightShiftMixerBootstrap()
        {
            if (SessionState.GetBool(SessionKey, false)) return;
            EditorApplication.delayCall += Run;
        }

        [MenuItem("Night Shift/Create Mixer + Wire Sound Bank")]
        public static void Run()
        {
            SessionState.SetBool(SessionKey, true);
            try
            {
                EnsureMixer();
                NightShiftSoundBankWirer.Wire();
            }
            catch (Exception e)
            {
                Debug.LogError("[MixerBootstrap] " + e);
            }
        }

        private static void EnsureMixer()
        {
            if (AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) != null) return;

            Type ctrlType = Type.GetType("UnityEditor.Audio.AudioMixerController, UnityEditor");
            if (ctrlType == null) throw new Exception("AudioMixerController type not found");

            var create = ctrlType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            object ctrl = create.Invoke(null, new object[] { MixerPath });
            if (ctrl == null) throw new Exception("CreateMixerControllerAtPath returned null");

            var masterProp = ctrlType.GetProperty("masterGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object master = masterProp.GetValue(ctrl);

            var createGroup = ctrlType.GetMethod("CreateNewGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var addChild   = ctrlType.GetMethod("AddChildToParent", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            foreach (string name in new[] { "Music", "SFX", "Ambience" })
            {
                object g = createGroup.Invoke(ctrl, new object[] { name, true });
                addChild.Invoke(ctrl, new[] { g, master });
            }

            EditorUtility.SetDirty((UnityEngine.Object)ctrl);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(MixerPath);
            Debug.Log("[MixerBootstrap] Created " + MixerPath + " with Music / SFX / Ambience groups.");
        }
    }
}
