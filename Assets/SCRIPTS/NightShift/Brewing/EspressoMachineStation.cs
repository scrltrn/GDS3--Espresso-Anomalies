// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Audio;
using NightShift.Core;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public enum EspressoMachineState
    {
        Empty = 0,
        Grinding = 1,
        GroundNeedTamp = 2,
        TampedReadyToBrew = 3,
        Extracting = 4,
        EspressoReady = 5,
        SteamingMilk = 6,
        CappuccinoReady = 7
    }

    public enum EspressoPartType
    {
        GrinderAndTamper = 0,
        BrewGroupAndCup = 1,
        MilkSteamWand = 2
    }

    public class EspressoMachineStation : MonoBehaviour
    {
        public const float ShotSweetMin = 0.62f;
        public const float ShotSweetMax = 0.88f;
        public const float SteamSweetMin = 0.58f;
        public const float SteamSweetMax = 0.84f;

        [Header("Timing")]
        [SerializeField] private float grindDuration = 1.35f;
        [SerializeField] private float extractionFullDuration = 3.2f;
        [SerializeField] private float steamFullDuration = 2.6f;

        [Header("3D Visuals")]
        [SerializeField] private GameObject portafilterGroundsVisual;
        [SerializeField] private Transform tamperVisual;
        [SerializeField] private GameObject pourStreamVisual;
        [SerializeField] private GameObject trayCupVisual;
        [SerializeField] private MeshRenderer trayLiquidRenderer;
        [SerializeField] private GameObject trayFoamVisual;
        [SerializeField] private GameObject steamCloudVisual;
        [SerializeField] private MeshRenderer statusLedRenderer;

        private EspressoMachineState _state = EspressoMachineState.Empty;
        private float _grindProgress;
        private float _shotProgress;
        private float _steamProgress;
        private DrinkQuality _shotQuality = DrinkQuality.Good;
        private DrinkQuality _finalQuality = DrinkQuality.Good;
        private Vector3 _tamperRestPos;

        public EspressoMachineState State => _state;
        public float GrindProgress => _grindProgress;
        public float ShotProgress => _shotProgress;
        public float SteamProgress => _steamProgress;

        public void ConfigureVisuals(
            GameObject grounds,
            Transform tamper,
            GameObject stream,
            GameObject trayCup,
            MeshRenderer trayLiquid,
            GameObject trayFoam,
            GameObject steamCloud,
            MeshRenderer statusLed)
        {
            portafilterGroundsVisual = grounds;
            tamperVisual = tamper;
            if (tamperVisual != null) _tamperRestPos = tamperVisual.localPosition;
            pourStreamVisual = stream;
            trayCupVisual = trayCup;
            trayLiquidRenderer = trayLiquid;
            trayFoamVisual = trayFoam;
            steamCloudVisual = steamCloud;
            statusLedRenderer = statusLed;
            RefreshVisuals();
        }

        private void Awake()
        {
            if (tamperVisual != null) _tamperRestPos = tamperVisual.localPosition;
            RefreshVisuals();
        }

        public void ResetStation()
        {
            _state = EspressoMachineState.Empty;
            _grindProgress = 0f;
            _shotProgress = 0f;
            _steamProgress = 0f;
            _shotQuality = DrinkQuality.Good;
            _finalQuality = DrinkQuality.Good;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetGrinderLoop(false);
                AudioManager.Instance.SetExtractionLoop(false, 0f);
                AudioManager.Instance.SetSteamLoop(false, 0f);
            }
            RefreshVisuals();
        }

        private void Update()
        {
            if (NightShiftGameManager.Instance == null || NightShiftGameManager.Instance.State != GameState.Playing)
            {
                return;
            }

            if (_state == EspressoMachineState.Extracting)
            {
                _shotProgress += Time.deltaTime / Mathf.Max(0.5f, extractionFullDuration);
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.SetExtractionLoop(true, _shotProgress, transform);
                }

                // Visual sputter pulse on stream near burning
                if (pourStreamVisual != null)
                {
                    float w = _shotProgress > ShotSweetMax ? (0.018f + Mathf.PingPong(Time.time * 0.25f, 0.02f)) : 0.024f;
                    pourStreamVisual.transform.localScale = new Vector3(w, 0.14f, w);
                }

                if (_shotProgress >= 1.0f)
                {
                    FinishExtraction();
                }
                RefreshLed();
            }

            if (tamperVisual != null)
            {
                tamperVisual.localPosition = Vector3.Lerp(tamperVisual.localPosition, _tamperRestPos, Time.deltaTime * 12f);
            }
        }

        public string GetPartPrompt(EspressoPartType part, HybridFPSController player)
        {
            switch (part)
            {
                case EspressoPartType.GrinderAndTamper:
                    if (_state == EspressoMachineState.Empty || _state == EspressoMachineState.Grinding)
                        return $"[Hold E] Grind {Mathf.RoundToInt(_grindProgress * 100f)}%";
                    if (_state == EspressoMachineState.GroundNeedTamp)
                        return "[E] Tamp";
                    return "Grinder Ready";

                case EspressoPartType.BrewGroupAndCup:
                    if (_state == EspressoMachineState.Empty || _state == EspressoMachineState.Grinding)
                        return "Grind Beans First";
                    if (_state == EspressoMachineState.GroundNeedTamp)
                        return "Tamp First";
                    if (_state == EspressoMachineState.TampedReadyToBrew)
                        return "[E] Start Shot";
                    if (_state == EspressoMachineState.Extracting)
                        return $"[E] Stop Shot ({Mathf.RoundToInt(_shotProgress * 100f)}%)";
                    if (_state == EspressoMachineState.EspressoReady)
                        return player.HeldCup.IsValid
                            ? "Hands Full"
                            : "[E] Take Espresso";
                    if (_state == EspressoMachineState.CappuccinoReady)
                        return player.HeldCup.IsValid
                            ? "Hands Full"
                            : "[E] Take Cappuccino";
                    return "Brew Group";

                case EspressoPartType.MilkSteamWand:
                    if (_state == EspressoMachineState.EspressoReady || _state == EspressoMachineState.SteamingMilk)
                    {
                        int tempC = Mathf.RoundToInt(Mathf.Lerp(20f, 95f, _steamProgress));
                        return $"[Hold E] Steam {tempC}°C";
                    }
                    if (_state == EspressoMachineState.CappuccinoReady)
                        return "Take Cup from Tray";
                    return "Pull Shot First";
            }
            return string.Empty;
        }

        public void OnPartDown(EspressoPartType part, HybridFPSController player)
        {
            switch (part)
            {
                case EspressoPartType.GrinderAndTamper:
                    if (_state == EspressoMachineState.Empty)
                    {
                        _state = EspressoMachineState.Grinding;
                        RefreshVisuals();
                    }
                    else if (_state == EspressoMachineState.GroundNeedTamp)
                    {
                        _state = EspressoMachineState.TampedReadyToBrew;
                        if (tamperVisual != null)
                        {
                            tamperVisual.localPosition = _tamperRestPos + new Vector3(0f, -0.055f, 0f);
                        }
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayTamp(transform.position);
                        RefreshVisuals();
                    }
                    break;

                case EspressoPartType.BrewGroupAndCup:
                    if (_state == EspressoMachineState.TampedReadyToBrew)
                    {
                        _shotProgress = 0f;
                        _state = EspressoMachineState.Extracting;
                        if (AudioManager.Instance != null) AudioManager.Instance.SetExtractionLoop(true, 0f, transform);
                        RefreshVisuals();
                    }
                    else if (_state == EspressoMachineState.Extracting)
                    {
                        FinishExtraction();
                    }
                    else if (_state == EspressoMachineState.EspressoReady)
                    {
                        TryGiveTrayDrink(player, DrinkType.Espresso);
                    }
                    else if (_state == EspressoMachineState.CappuccinoReady)
                    {
                        TryGiveTrayDrink(player, DrinkType.Cappuccino);
                    }
                    break;

                case EspressoPartType.MilkSteamWand:
                    if (_state == EspressoMachineState.EspressoReady)
                    {
                        _steamProgress = 0f;
                        _state = EspressoMachineState.SteamingMilk;
                        RefreshVisuals();
                    }
                    break;
            }
        }

        public void OnPartHold(EspressoPartType part, HybridFPSController player, float deltaTime)
        {
            if (part == EspressoPartType.GrinderAndTamper &&
                (_state == EspressoMachineState.Empty || _state == EspressoMachineState.Grinding))
            {
                _state = EspressoMachineState.Grinding;
                _grindProgress = Mathf.Clamp01(_grindProgress + deltaTime / Mathf.Max(0.3f, grindDuration));
                if (AudioManager.Instance != null) AudioManager.Instance.SetGrinderLoop(true, transform);

                if (_grindProgress >= 1f)
                {
                    _state = EspressoMachineState.GroundNeedTamp;
                    if (AudioManager.Instance != null) AudioManager.Instance.SetGrinderLoop(false);
                }
                RefreshVisuals();
            }
            else if (part == EspressoPartType.MilkSteamWand && _state == EspressoMachineState.SteamingMilk)
            {
                _steamProgress = Mathf.Clamp01(_steamProgress + deltaTime / Mathf.Max(0.5f, steamFullDuration));
                if (AudioManager.Instance != null) AudioManager.Instance.SetSteamLoop(true, _steamProgress, transform);

                if (_steamProgress >= 1f)
                {
                    FinishSteaming();
                }
                RefreshLed();
            }
        }

        public void OnPartUp(EspressoPartType part, HybridFPSController player)
        {
            if (part == EspressoPartType.GrinderAndTamper && _state == EspressoMachineState.Grinding)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.SetGrinderLoop(false);
            }
            else if (part == EspressoPartType.MilkSteamWand && _state == EspressoMachineState.SteamingMilk)
            {
                if (_steamProgress > 0.12f)
                {
                    FinishSteaming();
                }
                else
                {
                    _state = EspressoMachineState.EspressoReady;
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSteamLoop(false, 0f);
                    RefreshVisuals();
                }
            }
        }

        private void FinishExtraction()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetExtractionLoop(false, 0f);
            _shotQuality = EvaluateTiming(_shotProgress, ShotSweetMin, ShotSweetMax, 0.42f, 0.95f);
            _finalQuality = _shotQuality;
            _state = EspressoMachineState.EspressoReady;
            RefreshVisuals();
        }

        private void FinishSteaming()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSteamLoop(false, 0f);
            DrinkQuality milkQ = EvaluateTiming(_steamProgress, SteamSweetMin, SteamSweetMax, 0.40f, 0.94f);
            int avg = ((int)_shotQuality + (int)milkQ) / 2;
            if (_shotQuality == DrinkQuality.Perfect && milkQ == DrinkQuality.Perfect) avg = (int)DrinkQuality.Perfect;
            _finalQuality = (DrinkQuality)Mathf.Clamp(avg, 0, 2);
            _state = EspressoMachineState.CappuccinoReady;
            RefreshVisuals();
        }

        private void TryGiveTrayDrink(HybridFPSController player, DrinkType type)
        {
            if (player == null || player.HeldCup.IsValid) return;
            var cup = new BrewedCup { Type = type, Quality = _finalQuality };
            if (player.GiveCup(cup))
            {
                ResetStation();
            }
        }

        public bool TryGetActiveGauge(out string label, out float progress, out float sweetMin, out float sweetMax)
        {
            if (_state == EspressoMachineState.Grinding)
            {
                label = "GRIND";
                progress = _grindProgress;
                sweetMin = 0.98f;
                sweetMax = 1.0f;
                return true;
            }
            if (_state == EspressoMachineState.Extracting)
            {
                label = _shotProgress > ShotSweetMax ? "SHOT — BURNING!" : "SHOT";
                progress = _shotProgress;
                sweetMin = ShotSweetMin;
                sweetMax = ShotSweetMax;
                return true;
            }
            if (_state == EspressoMachineState.SteamingMilk)
            {
                int tempC = Mathf.RoundToInt(Mathf.Lerp(20f, 95f, _steamProgress));
                label = $"STEAM {tempC}°C";
                progress = _steamProgress;
                sweetMin = SteamSweetMin;
                sweetMax = SteamSweetMax;
                return true;
            }

            label = string.Empty;
            progress = 0f;
            sweetMin = 0f;
            sweetMax = 1f;
            return false;
        }

        public static DrinkQuality EvaluateTiming(float val, float sweetMin, float sweetMax, float okMin, float okMax)
        {
            if (val >= sweetMin && val <= sweetMax) return DrinkQuality.Perfect;
            if (val >= okMin && val <= okMax) return DrinkQuality.Good;
            return DrinkQuality.Bad;
        }

        private void RefreshVisuals()
        {
            if (portafilterGroundsVisual != null)
            {
                portafilterGroundsVisual.SetActive(_state >= EspressoMachineState.Grinding && _grindProgress > 0.1f);
            }
            if (pourStreamVisual != null)
            {
                pourStreamVisual.SetActive(_state == EspressoMachineState.Extracting);
            }
            if (trayCupVisual != null)
            {
                trayCupVisual.SetActive(_state >= EspressoMachineState.TampedReadyToBrew);
            }
            if (trayLiquidRenderer != null)
            {
                bool hasLiquid = _state >= EspressoMachineState.Extracting;
                trayLiquidRenderer.gameObject.SetActive(hasLiquid);
                if (hasLiquid)
                {
                    Color c = _state == EspressoMachineState.CappuccinoReady ? CafePalette.SteamedMilk : CafePalette.CremaGold;
                    if (_finalQuality == DrinkQuality.Bad && _state >= EspressoMachineState.EspressoReady)
                    {
                        c = CafePalette.MidnightDripBrew;
                    }
                    trayLiquidRenderer.sharedMaterial = CafePalette.GetToonMaterial(c);
                }
            }
            if (trayFoamVisual != null)
            {
                trayFoamVisual.SetActive(_state == EspressoMachineState.CappuccinoReady);
            }
            if (steamCloudVisual != null)
            {
                steamCloudVisual.SetActive(_state == EspressoMachineState.SteamingMilk);
            }
            RefreshLed();
        }

        private void RefreshLed()
        {
            if (statusLedRenderer == null) return;
            Color led = CafePalette.AccentAmber;
            if (_state == EspressoMachineState.Extracting)
            {
                led = (_shotProgress >= ShotSweetMin && _shotProgress <= ShotSweetMax)
                    ? CafePalette.ValidMint
                    : (_shotProgress > ShotSweetMax ? CafePalette.AlertCrimson : CafePalette.AccentAmber);
            }
            else if (_state == EspressoMachineState.SteamingMilk)
            {
                led = (_steamProgress >= SteamSweetMin && _steamProgress <= SteamSweetMax)
                    ? CafePalette.ValidMint
                    : (_steamProgress > SteamSweetMax ? CafePalette.AlertCrimson : CafePalette.AccentAmber);
            }
            else if (_state == EspressoMachineState.EspressoReady || _state == EspressoMachineState.CappuccinoReady)
            {
                led = CafePalette.ValidMint;
            }
            statusLedRenderer.sharedMaterial = CafePalette.GetToonMaterial(led, 1.4f, led);
        }
    }
}
