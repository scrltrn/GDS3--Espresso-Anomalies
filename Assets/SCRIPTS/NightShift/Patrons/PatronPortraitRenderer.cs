// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Core;
using UnityEngine;

namespace NightShift.Patrons
{
    /// <summary>
    /// Renders the ID-card photo: a head-and-shoulders shot of the look the card CLAIMS
    /// (Archetype + ExpectedAccessory, no physical tells), so a lying photo can be compared
    /// against the actual patron at the counter. The dummy lives on its own layer far below
    /// the café with its own light, so nothing of the scene bleeds in.
    /// </summary>
    public static class PatronPortraitRenderer
    {
        public const int PortraitLayer = 30;
        private static readonly Vector3 DummyOrigin = new Vector3(0f, -60f, 0f);

        private static RenderTexture _rt;

        public static Texture Render(ActivePatronEncounter encounter, GameObject bodyPrefab, int size = 256)
        {
            if (encounter == null || encounter.Archetype == null) return null;

            if (_rt == null || _rt.width != size)
            {
                if (_rt != null) _rt.Release();
                _rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { name = "PatronPortraitRT" };
            }

            // Photo subject = what the card claims, never the Mimic's actual body
            var photoEncounter = new ActivePatronEncounter
            {
                Archetype = encounter.Archetype,
                ActualAppearance = encounter.Archetype,
                Actual3DAccessory = encounter.Archetype.ExpectedAccessory,
                PhysicalTell = PhysicalTell.None,
                IdCard = encounter.IdCard,
                OrderedDrink = encounter.OrderedDrink
            };

            var dummyGo = new GameObject("PortraitDummy");
            dummyGo.transform.position = DummyOrigin;
            var dummy = dummyGo.AddComponent<PatronController>();
            dummy.Initialize(photoEncounter, DummyOrigin, DummyOrigin, 60f, bodyPrefab);
            dummy.enabled = false;            // no walking, no blinking: it is a photo
            dummyGo.transform.position = DummyOrigin;
            dummyGo.transform.rotation = Quaternion.identity; // face +Z
            SetLayerRecursive(dummyGo.transform, PortraitLayer);

            Transform headRoot = null;
            foreach (Transform t in dummyGo.GetComponentsInChildren<Transform>())
            {
                if (t.name == "HeadRoot") { headRoot = t; break; }
            }
            Vector3 focus = headRoot != null ? headRoot.position + new Vector3(0f, -0.10f, 0f) : DummyOrigin + Vector3.up * 1.44f;

            // Point lights honour the layer mask in URP (a directional light would become the scene's main light)
            var lightGo = new GameObject("PortraitKeyLight");
            lightGo.transform.position = focus + new Vector3(-0.55f, 0.45f, 0.95f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 5f;
            light.color = CafePalette.NotePaperWarm;
            light.intensity = 2.4f;
            light.cullingMask = 1 << PortraitLayer;
            light.shadows = LightShadows.None;

            var fillGo = new GameObject("PortraitFillLight");
            fillGo.transform.position = focus + new Vector3(0.7f, 0.1f, 0.8f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 5f;
            fill.color = CafePalette.RainMoonLight;
            fill.intensity = 0.9f;
            fill.cullingMask = 1 << PortraitLayer;
            fill.shadows = LightShadows.None;
            bool fogWas = RenderSettings.fog;
            RenderSettings.fog = false;

            var camGo = new GameObject("PortraitCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.transform.position = focus + new Vector3(0f, 0.02f, 1.05f);
            cam.transform.LookAt(focus);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 6f;
            cam.cullingMask = 1 << PortraitLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = CafePalette.IdCardHeader;
            cam.allowHDR = false;
            cam.targetTexture = _rt;
            cam.Render();
            cam.targetTexture = null;
            RenderSettings.fog = fogWas;

            // Freeze into a plain Texture2D so the RT can be reused for the next patron
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false) { name = "PatronPortrait" };
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = prev;

            Object.Destroy(camGo);
            Object.Destroy(lightGo);
            Object.Destroy(fillGo);
            Object.Destroy(dummyGo);
            return tex;
        }

        private static void SetLayerRecursive(Transform t, int layer)
        {
            t.gameObject.layer = layer;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursive(t.GetChild(i), layer);
        }
    }
}
