using NightShift.Audio;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Drives the Title backdrop camera orbit, exterior rain particle motion, and 18:00+ flickering neon sign.
    /// </summary>
    public class CafeAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Camera titleBackdropCamera;
        [SerializeField] private Transform titleOrbitPivot;
        [SerializeField] private Light neonPointLight;
        [SerializeField] private MeshRenderer[] neonTubeRenderers;
        [SerializeField] private Transform[] rainStreaks;

        private float _baseNeonIntensity = 2.4f;

        public Camera TitleBackdropCamera => titleBackdropCamera;

        public void Configure(Camera backdropCam, Transform orbitPivot, Light neonLight, MeshRenderer[] neonRenderers, Transform[] streaks)
        {
            titleBackdropCamera = backdropCam;
            titleOrbitPivot = orbitPivot;
            neonPointLight = neonLight;
            if (neonPointLight != null) _baseNeonIntensity = neonPointLight.intensity;
            neonTubeRenderers = neonRenderers;
            rainStreaks = streaks;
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

        private void Update()
        {
            // Subtle sway on Title backdrop camera (game-shell floor)
            if (titleBackdropCamera != null && titleBackdropCamera.gameObject.activeSelf && titleOrbitPivot != null)
            {
                float angle = Mathf.Sin(Time.unscaledTime * 0.28f) * 11f;
                titleOrbitPivot.localRotation = Quaternion.Euler(0f, angle, 0f);
            }

            // Animate rain streaks outside window
            if (rainStreaks != null)
            {
                float dt = Time.deltaTime > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
                for (int i = 0; i < rainStreaks.Length; i++)
                {
                    Transform r = rainStreaks[i];
                    if (r == null) continue;
                    Vector3 p = r.localPosition;
                    p.y -= (3.8f + (i % 4) * 0.65f) * dt;
                    if (p.y < -0.2f)
                    {
                        p.y = 3.1f + (i % 3) * 0.25f;
                    }
                    r.localPosition = p;
                }
            }

            // Neon flicker & time-of-night audio modulation
            float shiftProgress = NightShiftGameManager.Instance != null
                ? NightShiftGameManager.Instance.NormalizedShiftProgress
                : 0.15f;

            float noise = Mathf.PerlinNoise(Time.unscaledTime * (3.5f + shiftProgress * 7.5f), 4.2f);
            float flicker = noise > 0.26f ? Mathf.Lerp(0.75f, 1.0f, noise) : 0.18f;

            if (neonPointLight != null)
            {
                neonPointLight.intensity = _baseNeonIntensity * flicker;
            }

            if (neonTubeRenderers != null)
            {
                Material mat = CafePalette.GetToonMaterial(CafePalette.NeonCoral, 0.5f + flicker * 1.9f, CafePalette.NeonCoral);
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
