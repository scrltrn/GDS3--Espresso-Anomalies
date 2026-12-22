// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Core;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class SecurityAlarmButtonInteractable : MonoBehaviour, IInteractable
    {
        public string GetPromptText(HybridFPSController player)
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || !gm.HasWaitingPatron)
                return "Alarm";
            return "[E] Sound Alarm [R]";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.HandleRejectAction();
            }
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime) { }
        public void OnInteractUp(HybridFPSController player) { }
    }
}
