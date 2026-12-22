// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Core;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class ServingMatInteractable : MonoBehaviour, IInteractable
    {
        public string GetPromptText(HybridFPSController player)
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || !gm.HasWaitingPatron)
                return string.Empty;

            if (player != null && player.HeldCup.IsValid)
                return $"[E] Serve {BrewedCup.GetDisplayName(player.HeldCup.Type)}";

            return $"Order: {BrewedCup.GetDisplayName(gm.CurrentPatronOrder)}";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.HandleSpaceAction(player);
            }
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime) { }
        public void OnInteractUp(HybridFPSController player) { }
    }
}
