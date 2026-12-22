// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class EspressoMachinePart : MonoBehaviour, IInteractable
    {
        public EspressoMachineStation Station;
        public EspressoPartType PartType;

        public string GetPromptText(HybridFPSController player)
        {
            return Station != null ? Station.GetPartPrompt(PartType, player) : string.Empty;
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (Station != null) Station.OnPartDown(PartType, player);
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime)
        {
            if (Station != null) Station.OnPartHold(PartType, player, deltaTime);
        }

        public void OnInteractUp(HybridFPSController player)
        {
            if (Station != null) Station.OnPartUp(PartType, player);
        }
    }
}
