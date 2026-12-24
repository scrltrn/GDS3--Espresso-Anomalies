// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Audio;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Drives the Title backdrop camera orbit, exterior rain particle motion,
    /// dynamic midnight lighting/fog shift, and 18:00+ flickering neon sign.
    /// </summary>
    public class CafeAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Camera titleBackdropCamera;
        [SerializeField] private Transform titleOrbitPivot;
        [SerializeField] private Light neonPointLight;
        [SerializeField] private Light streetLampLight;
        [SerializeField] private Light flickeringPendantLight;
        [SerializeField] private Light lightningLight;
        [SerializeField] private MeshRenderer[] neonTubeRenderers;
        [SerializeField] private Transform[] rainStreaks;
        [SerializeField] private Transform[] steamWisps;

        private float _baseNeonIntensity = 3.2f;
        private float _uncannyTimer;

        /// <summary>0 = normal, 1 = every managed light off. Driven by the game manager during the death scare.</summary>
        public float BlackoutLevel { get; set; }

        /// <summary>Lights stutter for a moment: the café reacting to a Mimic's slipped answer.</summary>
        public void TriggerUncannyFlicker(float seconds = 0.9f) => _uncannyTimer = Mathf.Max(_uncannyTimer, seconds);
        private float _basePendantIntensity = 8.5f;
        private float _nextLightningTime = 14f;
        private float _lightningFlash;

        public Camera TitleBackdropCamera => titleBackdropCamera;

        public void Configure(
            Camera backdropCam,
            Transform orbitPivot,
            Light neonLight,
            MeshRenderer[] neonRenderers,
            Transform[] streaks,
            Light streetLamp = null,
            Transform[] wisps = null,
            Light flickerPendant = null,
            Light stormLightning = null)
        {
            titleBackdropCamera = backdropCam;
            titleOrbitPivot = orbitPivot;
            neonPointLight = neonLight;
            if (neonPointLight != null) _baseNeonIntensity = neonPointLight.intensity;
            neonTubeRenderers = neonRenderers;
            rainStreaks = streaks;
            streetLampLight = streetLamp;
            steamWisps = wisps;
            flickeringPendantLight = flickerPendant;
            if (flickeringPendantLight != null) _basePendantIntensity = flickeringPendantLight.intensity;
            lightningLight = stormLightning;
        }

        public void SetTitleCameraActive(bool active, Camera gameplayCamera)
        {
            if (titleBackdropCamera != null)
            {
                titleBackdropCamera.gameObject.SetActive(active);
            }
            if (gameplayCamera != null)
            {
                gameplayCamera.gameObject.SetActive(!active);
            }
        }

        private void Start()
        {
            // #3 Neon buzz is a world sound: hang the ambience source on the sign so it plays in 3D from there.
            if (neonPointLight != null && NightShift.Audio.AudioManager.Instance != null)
                NightShift.Audio.AudioManager.Instance.AttachNeonBuzz(neonPointLight.transform);
        }

        private void Update()
        {
            // Subtle sway on Title backdrop camera (game-shell floor)
            if (titleBackdropCamera != null && titleBackdropCamera.gameObject.activeSelf && titleOrbitPivot != null)
            {
                float angle = Mathf.Sin(Time.unscaledTime * 0.28f) * 11f;
                titleOrbitPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            }

            float dt = Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime;

            // Animate rain streaks outside window
            if (rainStreaks != null)
            {
                for (int i = 0; i < rainStreaks.Length; i++)
                {
                    Transform r = rainStreaks[i];
                    if (r == null) continue;
                    Vector3 p = r.localPosition;
                    p.y -= (4.2f + (i % 4) * 0.7f) * dt;
                    if (p.y < -0.2f)
                    {
                        p.y = 3.2f + (i % 3) * 0.25f;
                    }
                    r.localPosition = p;
                }
            }

            // Gentle rising steam wisps above coffee machines
            if (steamWisps != null)
            {
                for (int i = 0; i < steamWisps.Length; i++)
                {
                    Transform w = steamWisps[i];
                    if (w == null) continue;
                    float phase = Time.unscaledTime * 1.1f + i * 1.3f;
                    Vector3 lp = w.localPosition;
                    lp.y = 0.05f + ((phase * 0.14f) % 0.28f);
                    lp.x = Mathf.Sin(phase * 1.6f) * 0.025f;
                    w.localPosition = lp;
                    float s = Mathf.Lerp(0.06f, 0.12f, Mathf.PingPong(phase, 1f));
                    w.localScale = new Vector3(s, s * 0.7f, s);
                }
            }

            // Neon flicker & time-of-night horror mood modulation
            float shiftProgress = NightShiftGameManager.Instance != null
                ? NightShiftGameManager.Instance.NormalizedShiftProgress
                : 0.15f;

            float noise = Mathf.PerlinNoise(Time.unscaledTime * (4.2f + shiftProgress * 9.5f), 4.2f);
            float flicker = noise > 0.28f ? Mathf.Lerp(0.70f, 1.0f, noise) : 0.10f;

            // Uncanny stutter (Mimic slipped) and death blackout both scale every managed light
            float lightScale = 1f - Mathf.Clamp01(BlackoutLevel);
            if (_uncannyTimer > 0f)
            {
                _uncannyTimer -= Time.unscaledDeltaTime;
                float stutter = Mathf.PerlinNoise(Time.unscaledTime * 38f, 2.3f) < 0.45f ? 0.08f : 0.75f;
                lightScale *= stutter;
            }

            if (neonPointLight != null)
            {
                neonPointLight.intensity = _baseNeonIntensity * flicker * lightScale;
            }

            // Unsettling occasional overhead lamp buzz/dip
            if (flickeringPendantLight != null)
            {
                float lampNoise = Mathf.PerlinNoise(Time.unscaledTime * (2.6f + shiftProgress * 5.0f), 11.7f);
                float lampDip = lampNoise < (0.14f + shiftProgress * 0.08f) ? 0.28f : 1.0f;
                flickeringPendantLight.intensity = _basePendantIntensity * lampDip * lightScale;
            }

            // Distant storm lightning flash outside the rainy window
            if (lightningLight != null)
            {
                _nextLightningTime -= dt;
                if (_nextLightningTime <= 0f)
                {
                    _lightningFlash = 1.0f;
                    _nextLightningTime = Random.Range(14f, 28f);
                }
                if (_lightningFlash > 0f)
                {
                    _lightningFlash = Mathf.MoveTowards(_lightningFlash, 0f, dt * 4.5f);
                }
                lightningLight.intensity = _lightningFlash * 3.8f * lightScale;
            }

            if (streetLampLight != null)
            {
                float lampPulse = 0.90f + 0.10f * Mathf.Sin(Time.unscaledTime * 2.1f);
                streetLampLight.intensity = 2.6f * lampPulse * lightScale;
            }

            // Claustrophobic nocturnal fog deepens toward 00:00 and 06:00
            RenderSettings.fogDensity = Mathf.Lerp(0.032f, 0.052f, shiftProgress);

            if (neonTubeRenderers != null)
            {
                Material mat = CafePalette.GetToonMaterial(CafePalette.NeonCoral, 0.55f + flicker * 2.0f, CafePalette.NeonCoral);
                for (int i = 0; i < neonTubeRenderers.Length; i++)
                {
                    if (neonTubeRenderers[i] != null) neonTubeRenderers[i].sharedMaterial = mat;
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.UpdateTimeOfNightAmbience(shiftProgress, flicker);
            }
        }
    }
}
