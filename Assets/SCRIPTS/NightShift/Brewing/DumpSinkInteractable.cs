// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Audio;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class DumpSinkInteractable : MonoBehaviour, IInteractable
    {
        public EspressoMachineStation EspressoStation;
        public MidnightDripStation DripStation;

        public string GetPromptText(HybridFPSController player)
        {
            if (player != null && player.HeldCup.IsValid)
                return "[E] Dump Cup";
            return "[E] Reset Trays";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (player != null && player.HeldCup.IsValid)
            {
                player.ClearHeldCup();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayRepLoss();
                return;
            }

            if (EspressoStation != null) EspressoStation.ResetStation();
            if (DripStation != null) DripStation.ResetStation();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime) { }
        public void OnInteractUp(HybridFPSController player) { }
    }
}
