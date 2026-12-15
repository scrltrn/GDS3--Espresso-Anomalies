using NightShift.Audio;
using NightShift.Core;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class MidnightDripStation : MonoBehaviour, IInteractable
    {
        public const float DripSweetMin = 0.70f;
        public const float DripSweetMax = 0.90f;

        [SerializeField] private float pourDuration = 1.9f;
        [SerializeField] private GameObject pourStreamVisual;
        [SerializeField] private GameObject mugVisual;
        [SerializeField] private Transform liquidFillTransform;
        [SerializeField] private MeshRenderer indicatorLed;

        private bool _isPouring;
        private bool _cupReady;
        private float _fillProgress;
        private DrinkQuality _cupQuality = DrinkQuality.Good;

        public bool IsPouring => _isPouring;
        public float FillProgress => _fillProgress;

        public void ConfigureVisuals(GameObject stream, GameObject mug, Transform liquidFill, MeshRenderer led)
        {
            pourStreamVisual = stream;
            mugVisual = mug;
            liquidFillTransform = liquidFill;
            indicatorLed = led;
            RefreshVisuals();
        }

        public void ResetStation()
        {
            _isPouring = false;
            _cupReady = false;
            _fillProgress = 0f;
            _cupQuality = DrinkQuality.Good;
            RefreshVisuals();
        }

        public string GetPromptText(HybridFPSController player)
        {
            if (_cupReady)
            {
                return player.HeldCup.IsValid
                    ? "Hands Full (Serve or Dump Current Cup)"
                    : $"[E / Click] Pick Up Black Midnight Drip ({_cupQuality})";
            }
            if (_isPouring)
            {
                return $"[Release E / Click] Stop Pouring ({Mathf.RoundToInt(_fillProgress * 100f)}% — Sweet Spot 70-90%)";
            }
            return "[Hold E / Click] Pour Black Midnight Drip";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (_cupReady)
            {
                if (!player.HeldCup.IsValid && player.GiveCup(new BrewedCup { Type = DrinkType.BlackMidnightDrip, Quality = _cupQuality }))
                {
                    ResetStation();
                }
                return;
            }

            _isPouring = true;
            _fillProgress = 0f;
            if (AudioManager.Instance != null) AudioManager.Instance.SetExtractionLoop(true, 0.35f);
            RefreshVisuals();
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime)
        {
            if (!_isPouring) return;

            _fillProgress = Mathf.Clamp01(_fillProgress + deltaTime / Mathf.Max(0.5f, pourDuration));
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetExtractionLoop(true, _fillProgress > DripSweetMax ? 0.94f : 0.45f);
            }

            if (_fillProgress >= 1f)
            {
                FinishPour(player);
            }
            else
            {
                RefreshVisuals();
            }
        }

        public void OnInteractUp(HybridFPSController player)
        {
            if (!_isPouring) return;
            if (_fillProgress < 0.12f)
            {
                _isPouring = false;
                _fillProgress = 0f;
                if (AudioManager.Instance != null) AudioManager.Instance.SetExtractionLoop(false, 0f);
                RefreshVisuals();
                return;
            }
            FinishPour(player);
        }

        private void FinishPour(HybridFPSController player)
        {
            _isPouring = false;
            if (AudioManager.Instance != null) AudioManager.Instance.SetExtractionLoop(false, 0f);
            _cupQuality = EspressoMachineStation.EvaluateTiming(_fillProgress, DripSweetMin, DripSweetMax, 0.48f, 0.96f);

            // Auto-hand to player if hands are free for smooth flow
            if (player != null && !player.HeldCup.IsValid)
            {
                player.GiveCup(new BrewedCup { Type = DrinkType.BlackMidnightDrip, Quality = _cupQuality });
                ResetStation();
                return;
            }

            _cupReady = true;
            RefreshVisuals();
        }

        public bool TryGetActiveGauge(out string label, out float progress, out float sweetMin, out float sweetMax)
        {
            if (_isPouring)
            {
                label = _fillProgress > DripSweetMax ? "MIDNIGHT DRIP — OVERFLOWING!" : "POURING BLACK MIDNIGHT DRIP";
                progress = _fillProgress;
                sweetMin = DripSweetMin;
                sweetMax = DripSweetMax;
                return true;
            }
            label = string.Empty;
            progress = 0f;
            sweetMin = 0f;
            sweetMax = 1f;
            return false;
        }

        private void RefreshVisuals()
        {
            if (pourStreamVisual != null) pourStreamVisual.SetActive(_isPouring);
            if (mugVisual != null) mugVisual.SetActive(_isPouring || _cupReady);
            if (liquidFillTransform != null)
            {
                liquidFillTransform.gameObject.SetActive(_fillProgress > 0.05f);
                float h = Mathf.Lerp(0.01f, 0.085f, _fillProgress);
                liquidFillTransform.localScale = new Vector3(0.075f, h, 0.075f);
            }
            if (indicatorLed != null)
            {
                Color c = CafePalette.AccentAmber;
                if (_isPouring)
                {
                    c = (_fillProgress >= DripSweetMin && _fillProgress <= DripSweetMax)
                        ? CafePalette.ValidMint
                        : (_fillProgress > DripSweetMax ? CafePalette.AlertCrimson : CafePalette.AccentAmber);
                }
                else if (_cupReady)
                {
                    c = CafePalette.ValidMint;
                }
                indicatorLed.sharedMaterial = CafePalette.GetToonMaterial(c, 1.3f, c);
            }
        }
    }
}
