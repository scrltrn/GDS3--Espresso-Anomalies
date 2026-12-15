using System.Text;
using NightShift.Audio;
using NightShift.Brewing;
using NightShift.Core;
using NightShift.Patrons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Palette-disciplined Game Shell & HUD (Title, Playing HUD, ID Card Close-up, Management Notes, Pause/Settings, Ended Summary).
    /// </summary>
    public class NightShiftHUD : MonoBehaviour
    {
        [Header("Screens")]
        [SerializeField] private GameObject titleScreen;
        [SerializeField] private GameObject gameplayHud;
        [SerializeField] private GameObject idOverlayPanel;
        [SerializeField] private GameObject notesOverlayPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject endPanel;

        [Header("Title Elements")]
        [SerializeField] private TMP_Text titlePromptText;
        [SerializeField] private Button startShiftButton;

        [Header("Top Bar HUD")]
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private TMP_Text reputationText;
        [SerializeField] private TMP_Text mimicBreachText;
        [SerializeField] private TMP_Text heldCupText;

        [Header("Patron & Interaction HUD")]
        [SerializeField] private GameObject patronBannerRoot;
        [SerializeField] private TMP_Text dialogueSpeakerText;
        [SerializeField] private TMP_Text dialogueLineText;
        [SerializeField] private Image patienceFillImage;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text stationModeText;
        [SerializeField] private GameObject feedbackToastRoot;
        [SerializeField] private TMP_Text feedbackToastText;
        [SerializeField] private Image glitchFlashOverlay;
        [SerializeField] private Image transitionFadeOverlay;

        [Header("Brewing Gauge")]
        [SerializeField] private GameObject gaugeRoot;
        [SerializeField] private TMP_Text gaugeLabelText;
        [SerializeField] private Image gaugeFillImage;
        [SerializeField] private RectTransform gaugeSweetSpotRect;

        [Header("ID Card Inspection Overlay")]
        [SerializeField] private Image idPortraitSwatch;
        [SerializeField] private Image idOutfitSwatch;
        [SerializeField] private TMP_Text idFieldsText;
        [SerializeField] private TMP_Text idSealStampText;
        [SerializeField] private Button idServeButton;
        [SerializeField] private Button idRejectButton;
        [SerializeField] private Button idCloseButton;

        [Header("Management Notes Overlay")]
        [SerializeField] private TMP_Text notesBodyText;
        [SerializeField] private Button notesCloseButton;

        [Header("Pause & Settings")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseTitleButton;

        [Header("End Screen")]
        [SerializeField] private TMP_Text endTitleText;
        [SerializeField] private TMP_Text endReasonText;
        [SerializeField] private TMP_Text endStatsText;
        [SerializeField] private Button endRestartButton;
        [SerializeField] private Button endTitleButton;

        private float _fadeAlpha = 1f;

        public void BindAll(
            GameObject title, GameObject hud, GameObject idPanel, GameObject notesPanel, GameObject pause, GameObject end,
            TMP_Text titlePrompt, Button startBtn,
            TMP_Text clock, TMP_Text coins, TMP_Text rep, TMP_Text breaches, TMP_Text heldCup,
            GameObject patronBanner, TMP_Text speaker, TMP_Text line, Image patienceFill,
            TMP_Text prompt, TMP_Text stationMode, GameObject toastRoot, TMP_Text toastText,
            Image glitchOverlay, Image fadeOverlay,
            GameObject gauge, TMP_Text gaugeLabel, Image gaugeFill, RectTransform sweetRect,
            Image portraitSwatch, Image outfitSwatch, TMP_Text idFields, TMP_Text idSeal,
            Button idServe, Button idReject, Button idClose,
            TMP_Text notesBody, Button notesClose,
            Slider music, Slider sfx, Button resume, Button pRestart, Button pTitle,
            TMP_Text endTitle, TMP_Text endReason, TMP_Text endStats, Button eRestart, Button eTitle)
        {
            titleScreen = title;
            gameplayHud = hud;
            idOverlayPanel = idPanel;
            notesOverlayPanel = notesPanel;
            pausePanel = pause;
            endPanel = end;
            titlePromptText = titlePrompt;
            startShiftButton = startBtn;
            clockText = clock;
            coinsText = coins;
            reputationText = rep;
            mimicBreachText = breaches;
            heldCupText = heldCup;
            patronBannerRoot = patronBanner;
            dialogueSpeakerText = speaker;
            dialogueLineText = line;
            patienceFillImage = patienceFill;
            promptText = prompt;
            stationModeText = stationMode;
            feedbackToastRoot = toastRoot;
            feedbackToastText = toastText;
            glitchFlashOverlay = glitchOverlay;
            transitionFadeOverlay = fadeOverlay;
            gaugeRoot = gauge;
            gaugeLabelText = gaugeLabel;
            gaugeFillImage = gaugeFill;
            gaugeSweetSpotRect = sweetRect;
            idPortraitSwatch = portraitSwatch;
            idOutfitSwatch = outfitSwatch;
            idFieldsText = idFields;
            idSealStampText = idSeal;
            idServeButton = idServe;
            idRejectButton = idReject;
            idCloseButton = idClose;
            notesBodyText = notesBody;
            notesCloseButton = notesClose;
            musicSlider = music;
            sfxSlider = sfx;
            resumeButton = resume;
            pauseRestartButton = pRestart;
            pauseTitleButton = pTitle;
            endTitleText = endTitle;
            endReasonText = endReason;
            endStatsText = endStats;
            endRestartButton = eRestart;
            endTitleButton = eTitle;
        }

        private void Start()
        {
            WireButtons();
            if (NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.StateChanged += OnGameStateChanged;
                OnGameStateChanged(NightShiftGameManager.Instance.State);
            }
        }

        private void OnDestroy()
        {
            if (NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.StateChanged -= OnGameStateChanged;
            }
        }

        private void WireButtons()
        {
            if (startShiftButton != null)
                startShiftButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.StartShift(); });

            if (idServeButton != null)
                idServeButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.HandleSpaceAction(NightShiftGameManager.Instance.Player); });
            if (idRejectButton != null)
                idRejectButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.HandleRejectAction(); });
            if (idCloseButton != null)
                idCloseButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.CloseAllOverlays(); });

            if (notesCloseButton != null)
                notesCloseButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.CloseAllOverlays(); });

            if (resumeButton != null)
                resumeButton.onClick.AddListener(() => NightShiftGameManager.Instance?.ResumeShift());
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.StartShift(); });
            if (pauseTitleButton != null)
                pauseTitleButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.EnterTitleState(); });

            if (endRestartButton != null)
                endRestartButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.StartShift(); });
            if (endTitleButton != null)
                endTitleButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.EnterTitleState(); });

            if (musicSlider != null)
            {
                if (AudioManager.Instance != null) musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
                musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
            }
            if (sfxSlider != null)
            {
                if (AudioManager.Instance != null) sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
                sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetSfxVolume(v));
            }
        }

        private static void ClickSfx()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        }

        private void OnGameStateChanged(GameState state)
        {
            _fadeAlpha = 0.85f;

            if (titleScreen != null) titleScreen.SetActive(state == GameState.Title);
            if (gameplayHud != null) gameplayHud.SetActive(state == GameState.Playing);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (endPanel != null) endPanel.SetActive(state == GameState.Ended);

            if (state != GameState.Playing)
            {
                if (idOverlayPanel != null) idOverlayPanel.SetActive(false);
                if (notesOverlayPanel != null) notesOverlayPanel.SetActive(false);
            }

            if (state == GameState.Ended)
            {
                PopulateEndSummary();
            }
        }

        private void Update()
        {
            // Smooth 0.3s transition fade on unscaled time (game-shell floor)
            if (transitionFadeOverlay != null)
            {
                _fadeAlpha = Mathf.MoveTowards(_fadeAlpha, 0f, Time.unscaledDeltaTime * 3.2f);
                Color c = CafePalette.SkyTopNight;
                c.a = _fadeAlpha;
                transitionFadeOverlay.color = c;
                transitionFadeOverlay.raycastTarget = false;
            }

            var gm = NightShiftGameManager.Instance;
            if (gm == null) return;

            if (gm.State == GameState.Title && titlePromptText != null)
            {
                float a = Mathf.Lerp(0.5f, 1.0f, (Mathf.Sin(Time.unscaledTime * 3.8f) + 1f) * 0.5f);
                Color pc = CafePalette.UiTextCream;
                pc.a = a;
                titlePromptText.color = pc;
            }

            if (gm.State != GameState.Playing) return;

            UpdateTopStatus(gm);
            UpdatePatronAndPrompt(gm);
            UpdateBrewingGauge(gm);
            UpdateOverlays(gm);
        }

        private void UpdateTopStatus(NightShiftGameManager gm)
        {
            if (clockText != null)
            {
                clockText.text = $"TIME  {gm.GetFormattedClockString()} / 06:00";
                clockText.color = gm.NormalizedShiftProgress >= 0.5f ? CafePalette.NeonCoral : CafePalette.AccentAmber;
            }

            if (coinsText != null)
            {
                coinsText.text = $"COINS  {gm.Coins} / {gm.TargetCoins}";
                coinsText.color = gm.Coins >= gm.TargetCoins ? CafePalette.ValidMint : CafePalette.UiTextCream;
            }

            if (reputationText != null)
            {
                int rep = Mathf.Clamp(gm.Reputation, 0, gm.StartingReputation);
                string pips = new string('|', rep) + new string('.', Mathf.Max(0, gm.StartingReputation - rep));
                reputationText.text = $"REP  {rep}/{gm.StartingReputation} [{pips}]";
                reputationText.color = rep <= 1 ? CafePalette.AlertCrimson : CafePalette.AccentAmber;
            }

            if (mimicBreachText != null)
            {
                mimicBreachText.text = $"BREACHES  {gm.MimicsBreached} / {gm.MaxMimicBreaches}";
                mimicBreachText.color = gm.MimicsBreached > 0 ? CafePalette.AlertCrimson : CafePalette.UiTextMuted;
            }

            if (heldCupText != null && gm.Player != null)
            {
                BrewedCup cup = gm.Player.HeldCup;
                if (cup.IsValid)
                {
                    heldCupText.text = $"IN HAND: {BrewedCup.GetDisplayName(cup.Type).ToUpperInvariant()} [{cup.Quality}]";
                    heldCupText.color = cup.Quality == DrinkQuality.Perfect
                        ? CafePalette.ValidMint
                        : (cup.Quality == DrinkQuality.Good ? CafePalette.AccentAmber : CafePalette.WarningOrange);
                }
                else
                {
                    heldCupText.text = "IN HAND: EMPTY";
                    heldCupText.color = CafePalette.UiTextMuted;
                }
            }
        }

        private void UpdatePatronAndPrompt(NightShiftGameManager gm)
        {
            if (patronBannerRoot != null)
            {
                patronBannerRoot.SetActive(!string.IsNullOrEmpty(gm.CurrentDialogueText));
            }
            if (dialogueSpeakerText != null)
            {
                string orderInfo = gm.HasWaitingPatron
                    ? $"  •  ORDER: {BrewedCup.GetDisplayName(gm.CurrentPatronOrder).ToUpperInvariant()}"
                    : string.Empty;
                dialogueSpeakerText.text = $"{gm.CurrentDialogueSpeaker}{orderInfo}";
            }
            if (dialogueLineText != null)
            {
                dialogueLineText.text = gm.CurrentDialogueText;
            }

            if (patienceFillImage != null)
            {
                float pat = gm.ActivePatron != null ? gm.ActivePatron.PatienceNormalized : 1f;
                patienceFillImage.fillAmount = pat;
                patienceFillImage.color = pat <= 0.25f
                    ? CafePalette.AlertCrimson
                    : (pat <= 0.50f ? CafePalette.WarningOrange : CafePalette.ValidMint);
            }

            if (promptText != null && gm.Player != null)
            {
                string hover = gm.Player.HoveredInteractable != null
                    ? gm.Player.HoveredInteractable.GetPromptText(gm.Player)
                    : string.Empty;
                promptText.text = hover;
            }

            if (stationModeText != null && gm.Player != null)
            {
                if (gm.Player.IsStationFocused && gm.Player.ActiveStation != null)
                {
                    stationModeText.text =
                        $"FOCUS: {gm.Player.ActiveStation.StationName.ToUpperInvariant()}  |  [A/D] Switch Station  •  [S / Right-Click] Free Walk  •  [Space] Serve  •  [R] Reject";
                }
                else
                {
                    stationModeText.text =
                        "[WASD] Walk Counter  •  [1-4 / Tab] Station Focus  •  [E / Click] Use & Inspect  •  [Space] Serve  •  [R] Alarm Reject  •  [Esc] Pause";
                }
            }

            if (feedbackToastRoot != null && feedbackToastText != null)
            {
                string msg = gm.FeedbackBannerText;
                bool show = !string.IsNullOrEmpty(msg);
                feedbackToastRoot.SetActive(show);
                if (show)
                {
                    feedbackToastText.text = msg;
                    feedbackToastText.color = gm.FeedbackBannerColor;
                }
            }

            if (glitchFlashOverlay != null)
            {
                Color gc = CafePalette.AlertCrimson;
                gc.a = gm.GlitchFlashAlpha * 0.52f;
                glitchFlashOverlay.color = gc;
            }
        }

        private void UpdateBrewingGauge(NightShiftGameManager gm)
        {
            if (gaugeRoot == null) return;

            string label = string.Empty;
            float progress = 0f;
            float sweetMin = 0f;
            float sweetMax = 1f;
            bool active = false;

            if (gm.EspressoStation != null && gm.EspressoStation.TryGetActiveGauge(out label, out progress, out sweetMin, out sweetMax))
            {
                active = true;
            }
            else if (gm.DripStation != null && gm.DripStation.TryGetActiveGauge(out label, out progress, out sweetMin, out sweetMax))
            {
                active = true;
            }

            gaugeRoot.SetActive(active);
            if (!active) return;

            if (gaugeLabelText != null) gaugeLabelText.text = label;
            if (gaugeFillImage != null)
            {
                gaugeFillImage.fillAmount = Mathf.Clamp01(progress);
                bool inSweet = progress >= sweetMin && progress <= sweetMax;
                gaugeFillImage.color = inSweet
                    ? CafePalette.ValidMint
                    : (progress > sweetMax ? CafePalette.AlertCrimson : CafePalette.AccentAmber);
            }
            if (gaugeSweetSpotRect != null)
            {
                gaugeSweetSpotRect.anchorMin = new Vector2(Mathf.Clamp01(sweetMin), 0f);
                gaugeSweetSpotRect.anchorMax = new Vector2(Mathf.Clamp01(sweetMax), 1f);
                gaugeSweetSpotRect.offsetMin = Vector2.zero;
                gaugeSweetSpotRect.offsetMax = Vector2.zero;
            }
        }

        private void UpdateOverlays(NightShiftGameManager gm)
        {
            if (idOverlayPanel != null)
            {
                bool open = gm.IsIdOverlayOpen && gm.HasWaitingPatron;
                if (idOverlayPanel.activeSelf != open)
                {
                    idOverlayPanel.SetActive(open);
                }
                if (open)
                {
                    GeneratedIdCard c = gm.ActivePatron.Encounter.IdCard;
                    if (idPortraitSwatch != null) idPortraitSwatch.color = c.PortraitTone;
                    if (idOutfitSwatch != null) idOutfitSwatch.color = c.OutfitTone;
                    if (idFieldsText != null)
                    {
                        idFieldsText.text =
                            $"<b>NAME:</b>  {c.FullName}\n" +
                            $"<b>ID NO:</b>  {c.IdNumber}\n" +
                            $"<b>DOB / AGE:</b>  {c.BirthYear}  (Age: {c.ListedAge})\n" +
                            $"<b>EXPIRES:</b>  {c.ExpiryText}\n" +
                            $"<b>DISTRICT:</b>  {c.District}\n" +
                            $"<b>FEATURE:</b>  {c.ListedFeature}";
                    }
                    if (idSealStampText != null)
                    {
                        idSealStampText.text = $"[ {c.SealText} ]";
                    }
                }
            }

            if (notesOverlayPanel != null)
            {
                bool open = gm.IsNotesOverlayOpen;
                if (notesOverlayPanel.activeSelf != open)
                {
                    notesOverlayPanel.SetActive(open);
                }
                if (open && notesBodyText != null)
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < gm.PinnedNotes.Count; i++)
                    {
                        sb.AppendLine(gm.PinnedNotes[i].Replace("•", "-").Replace("→", "->"));
                        sb.AppendLine();
                    }
                    sb.AppendLine("BREW RECIPES:");
                    sb.AppendLine("- Espresso (25c): Hold Grind (100%) -> Click Tamp -> Start & Stop Shot in Green Zone (62-88%)");
                    sb.AppendLine("- Cappuccino (35c): Extract Espresso -> Hold Steam Wand until 64-83C Green Zone");
                    sb.AppendLine("- Black Midnight Drip (20c): Hold Pour on Drip Carafe until 70-90% Green Zone");
                    notesBodyText.text = sb.ToString();
                }
            }
        }

        private void PopulateEndSummary()
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null) return;

            if (endTitleText != null)
            {
                endTitleText.text = gm.ShiftWon ? "SHIFT PASSED — 06:00 SURVIVED" : "SHIFT FAILED";
                endTitleText.color = gm.ShiftWon ? CafePalette.ValidMint : CafePalette.AlertCrimson;
            }
            if (endReasonText != null)
            {
                endReasonText.text = gm.EndReason;
            }
            if (endStatsText != null)
            {
                endStatsText.text =
                    $"FINAL COINS:   {gm.Coins} / {gm.TargetCoins}\n" +
                    $"REPUTATION LEFT:   {gm.Reputation} / {gm.StartingReputation}\n" +
                    $"HUMANS SERVED:   {gm.HumansServed}  (Perfect Cups: {gm.PerfectDrinksServed})\n" +
                    $"MIMICS CAUGHT:   {gm.MimicsCaught}  (+{gm.MimicsCaught * gm.MimicCatchBounty} Bounty)\n" +
                    $"MIMIC BREACHES:   {gm.MimicsBreached} / {gm.MaxMimicBreaches}";
            }
        }
    }
}
