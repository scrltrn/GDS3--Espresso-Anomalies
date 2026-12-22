// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Core;
using NightShift.Player;
using UnityEngine;

namespace NightShift.Brewing
{
    public class IdClipboardInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject cardPaperVisual;

        public void SetCardVisible(bool visible)
        {
            if (cardPaperVisual != null) cardPaperVisual.SetActive(visible);
        }

        public string GetPromptText(HybridFPSController player)
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || !gm.HasWaitingPatron)
                return "ID Clipboard";
            return "[E] Inspect ID";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (NightShiftGameManager.Instance != null && NightShiftGameManager.Instance.HasWaitingPatron)
            {
                NightShiftGameManager.Instance.OpenIdInspection();
            }
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime) { }
        public void OnInteractUp(HybridFPSController player) { }
    }
}
