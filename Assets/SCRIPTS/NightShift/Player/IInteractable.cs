// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
namespace NightShift.Player
{
    public interface IInteractable
    {
        string GetPromptText(HybridFPSController player);
        void OnInteractDown(HybridFPSController player);
        void OnInteractHold(HybridFPSController player, float deltaTime);
        void OnInteractUp(HybridFPSController player);
    }
}
