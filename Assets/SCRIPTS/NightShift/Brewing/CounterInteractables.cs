using NightShift.Audio;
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
                return "Serving Spot (Waiting for Patron...)";

            if (player != null && player.HeldCup.IsValid)
                return $"[E / Click / Space] Serve {BrewedCup.GetDisplayName(player.HeldCup.Type)} ({player.HeldCup.Quality})";

            return $"Patron Wants: {BrewedCup.GetDisplayName(gm.CurrentPatronOrder)}";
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

    public class DumpSinkInteractable : MonoBehaviour, IInteractable
    {
        public EspressoMachineStation EspressoStation;
        public MidnightDripStation DripStation;

        public string GetPromptText(HybridFPSController player)
        {
            if (player != null && player.HeldCup.IsValid)
                return $"[E / Click] Dump {BrewedCup.GetDisplayName(player.HeldCup.Type)} into Sink";
            return "[E / Click] Rinse & Reset Coffee Trays";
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

    public class SecurityAlarmButtonInteractable : MonoBehaviour, IInteractable
    {
        public string GetPromptText(HybridFPSController player)
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || !gm.HasWaitingPatron)
                return "Security Alarm (No Patron at Counter)";
            return "[E / Click / R] SOUND ALARM & REJECT PATRON";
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
                return "ID Clipboard (Empty — Waiting for Patron)";
            return "[E / Click] Inspect Patron ID Card";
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

    public class ManagementBoardInteractable : MonoBehaviour, IInteractable
    {
        public string GetPromptText(HybridFPSController player)
        {
            return "[E / Click] Read Management Notes & ID Verification Rules";
        }

        public void OnInteractDown(HybridFPSController player)
        {
            if (NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.OpenManagementNotes();
            }
        }

        public void OnInteractHold(HybridFPSController player, float deltaTime) { }
        public void OnInteractUp(HybridFPSController player) { }
    }
}
