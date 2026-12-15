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
