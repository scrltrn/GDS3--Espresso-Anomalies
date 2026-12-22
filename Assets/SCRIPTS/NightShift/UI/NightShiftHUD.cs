// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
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
        [SerializeField] private Button startTutorialButton;
        [SerializeField] private Button quitGameButton;

        [Header("Tutorial Guide Panel")]
        [SerializeField] private GameObject tutorialPanelRoot;
        [SerializeField] private TMP_Text tutorialTitleText;
        [SerializeField] private TMP_Text tutorialBodyText;
        [SerializeField] private Button tutorialActionButton;
        [SerializeField] private TMP_Text tutorialActionLabel;
        [SerializeField] private Image centerReticleImage;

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
        [SerializeField] private RawImage idPortraitImage;
        [SerializeField] private TMP_Text idLabelsText;
        [SerializeField] private TMP_Text idValuesText;
        [SerializeField] private TMP_Text idSealStampText;
        [SerializeField] private TMP_Text idSeenText;
        private TMP_Text _idAskLabel;
        private PatronController _portraitOwner;
        private Texture _portraitTexture;
        [SerializeField] private Button idServeButton;
        [SerializeField] private Button idAskButton;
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
        [SerializeField] private TMP_Text endMimicLogText;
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
            RawImage portrait, TMP_Text idLabels, TMP_Text idValues, TMP_Text idSeal, TMP_Text idSeen,
            Button idServe, Button idAsk, Button idReject, Button idClose,
            TMP_Text notesBody, Button notesClose,
            Slider music, Slider sfx, Button resume, Button pRestart, Button pTitle,
            TMP_Text endTitle, TMP_Text endReason, TMP_Text endStats, TMP_Text endMimicLog, Button eRestart, Button eTitle)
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
            idPortraitImage = portrait;
            idLabelsText = idLabels;
            idValuesText = idValues;
            idSealStampText = idSeal;
            idSeenText = idSeen;
            idServeButton = idServe;
            idAskButton = idAsk;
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
            endMimicLogText = endMimicLog;
            endRestartButton = eRestart;
            endTitleButton = eTitle;
        }

        public void BindTutorialAndReticle(
            Button tutorialBtn,
            GameObject tutRoot,
            TMP_Text tutTitle,
            TMP_Text tutBody,
            Button tutActionBtn,
            TMP_Text tutActionLbl,
            Image reticle,
            Button quitBtn = null)
        {
            startTutorialButton = tutorialBtn;
            tutorialPanelRoot = tutRoot;
            tutorialTitleText = tutTitle;
            tutorialBodyText = tutBody;
            tutorialActionButton = tutActionBtn;
            tutorialActionLabel = tutActionLbl;
            centerReticleImage = reticle;
            quitGameButton = quitBtn;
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
            if (startTutorialButton != null)
                startTutorialButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.StartTutorial(); });
            if (quitGameButton != null)
                quitGameButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.QuitGame(); });
            if (tutorialActionButton != null)
                tutorialActionButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.SkipTutorial(); });

            if (idServeButton != null)
                idServeButton.onClick.AddListener(() => { ClickSfx(); NightShiftGameManager.Instance?.HandleSpaceAction(NightShiftGameManager.Instance.Player); });
            if (idAskButton != null)
                idAskButton.onClick.AddListener(() => { NightShiftGameManager.Instance?.HandleAskAction(); });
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

            if (gm.State == GameState.Dying)
            {
                // Only the red flash lives during the death scare; everything else is dark
                if (glitchFlashOverlay != null)
                {
                    Color gc = CafePalette.AlertCrimson;
                    gc.a = gm.GlitchFlashAlpha * 0.55f;
                    glitchFlashOverlay.color = gc;
                }
                return;
            }

            if (gm.State != GameState.Playing) return;

            UpdateTopStatus(gm);
            UpdatePatronAndPrompt(gm);
            UpdateBrewingGauge(gm);
            UpdateOverlays(gm);
            UpdateTutorialPanel(gm);
        }

        private void UpdateTutorialPanel(NightShiftGameManager gm)
        {
            if (tutorialPanelRoot == null) return;
            bool active = gm.GetTutorialBannerInfo(out string title, out string body);
            if (tutorialPanelRoot.activeSelf != active)
            {
                tutorialPanelRoot.SetActive(active);
            }
            if (!active) return;

            if (tutorialTitleText != null) tutorialTitleText.text = title;
            if (tutorialBodyText != null) tutorialBodyText.text = body;
            if (tutorialActionLabel != null)
            {
                tutorialActionLabel.text = gm.CurrentTutorialStep == TutorialStep.Completed
                    ? "START SHIFT"
                    : "SKIP";
            }
        }

        private void UpdateTopStatus(NightShiftGameManager gm)
        {
            if (clockText != null)
            {
                clockText.text = gm.IsTutorialMode
                    ? "TUTORIAL"
                    : gm.GetFormattedClockString();
                clockText.color = gm.IsTutorialMode
                    ? CafePalette.ValidMint
                    : (gm.NormalizedShiftProgress >= 0.5f ? CafePalette.NeonCoral : CafePalette.AccentAmber);
            }

            if (coinsText != null)
            {
                coinsText.text = $"{gm.Coins} / {gm.TargetCoins}c";
                coinsText.color = gm.Coins >= gm.TargetCoins ? CafePalette.ValidMint : CafePalette.UiTextCream;
            }

            if (reputationText != null)
            {
                int rep = Mathf.Clamp(gm.Reputation, 0, gm.StartingReputation);
                reputationText.text = $"REP {rep}/{gm.StartingReputation}";
                reputationText.color = rep <= 1 ? CafePalette.AlertCrimson : CafePalette.UiTextMuted;
            }

            if (mimicBreachText != null)
            {
                mimicBreachText.text = $"BREACH {gm.MimicsBreached}/{gm.MaxMimicBreaches}";
                mimicBreachText.color = gm.MimicsBreached > 0 ? CafePalette.AlertCrimson : CafePalette.UiTextMuted;
            }

            if (heldCupText != null && gm.Player != null)
            {
                BrewedCup cup = gm.Player.HeldCup;
                GameObject pillObj = heldCupText.transform.parent != null ? heldCupText.transform.parent.gameObject : null;
                if (pillObj != null && pillObj.activeSelf != cup.IsValid)
                {
                    pillObj.SetActive(cup.IsValid);
                }
                if (cup.IsValid)
                {
                    heldCupText.text = $"{BrewedCup.GetDisplayName(cup.Type).ToUpperInvariant()} [{cup.Quality}]";
                    heldCupText.color = cup.Quality == DrinkQuality.Perfect
                        ? CafePalette.ValidMint
                        : (cup.Quality == DrinkQuality.Good ? CafePalette.AccentAmber : CafePalette.WarningOrange);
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
                    ? $"  •  {BrewedCup.GetDisplayName(gm.CurrentPatronOrder).ToUpperInvariant()}"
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
                bool hasHover = gm.Player.HoveredInteractable != null;
                GameObject pillObj = promptText.transform.parent != null ? promptText.transform.parent.gameObject : null;
                if (pillObj != null && pillObj.activeSelf != hasHover)
                {
                    pillObj.SetActive(hasHover);
                }
                promptText.text = hasHover
                    ? gm.Player.HoveredInteractable.GetPromptText(gm.Player)
                    : string.Empty;

                if (centerReticleImage != null)
                {
                    centerReticleImage.color = hasHover ? CafePalette.ValidMint : CafePalette.AccentAmber;
                    centerReticleImage.rectTransform.localScale = hasHover ? Vector3.one * 1.45f : Vector3.one;
                }
            }

            if (stationModeText != null && gm.Player != null)
            {
                bool focused = gm.Player.IsStationFocused && gm.Player.ActiveStation != null;
                GameObject stripObj = stationModeText.transform.parent != null ? stationModeText.transform.parent.gameObject : null;
                if (stripObj != null && stripObj.activeSelf != focused)
                {
                    stripObj.SetActive(focused);
                }
                if (focused)
                {
                    stationModeText.text = "FOCUS  •  [A/D] Switch  •  [RMB] Exit";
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

                    // Real photo: rendered once per patron from the look the card CLAIMS
                    if (_portraitOwner != gm.ActivePatron)
                    {
                        if (_portraitTexture != null) Destroy(_portraitTexture);
                        _portraitTexture = PatronPortraitRenderer.Render(gm.ActivePatron.Encounter, gm.PatronBodyPrefab);
                        _portraitOwner = gm.ActivePatron;
                    }
                    if (idPortraitImage != null) idPortraitImage.texture = _portraitTexture;

                    if (idAskButton != null)
                    {
                        if (_idAskLabel == null) _idAskLabel = idAskButton.GetComponentInChildren<TMP_Text>();
                        int left = gm.QuestionsRemaining;
                        if (_idAskLabel != null) _idAskLabel.text = left > 0 ? $"ASK [Q]  {left} left" : "ASK [Q]  none";
                        idAskButton.interactable = left > 0;
                    }

                    if (idLabelsText != null)
                    {
                        idLabelsText.text = "NAME\nID NO\nBORN\nEXP\nLOOK";
                    }
                    if (idValuesText != null)
                    {
                        idValuesText.text =
                            $"{c.FullName}\n" +
                            $"{c.IdNumber}\n" +
                            $"{c.BirthYear}\n" +
                            $"{c.ExpiryText}\n" +
                            $"{c.ListedFeature}";
                    }
                    if (idSealStampText != null)
                    {
                        idSealStampText.text = $"[ {c.SealText} ]";
                    }
                    if (idSeenText != null)
                    {
                        string guestbook = gm.VisitedHumansTonight.Count > 0
                            ? string.Join("  •  ", gm.VisitedHumansTonight)
                            : "nobody yet";
                        idSeenText.text = $"SEEN TONIGHT:  {guestbook}";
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
                    sb.AppendLine("GUESTBOOK TONIGHT (NO REPEAT VISITORS!):");
                    sb.AppendLine(gm.VisitedHumansTonight.Count > 0
                        ? string.Join(", ", gm.VisitedHumansTonight)
                        : "(No one served yet)");
                    sb.AppendLine();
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
                endTitleText.text = gm.ShiftWon ? "06:00 SURVIVED" : "SHIFT FAILED";
                endTitleText.color = gm.ShiftWon ? CafePalette.ValidMint : CafePalette.AlertCrimson;
            }
            if (endReasonText != null)
            {
                endReasonText.text = gm.EndReason;
            }
            if (endStatsText != null)
            {
                endStatsText.text =
                    $"COINS:  {gm.Coins} / {gm.TargetCoins}      REP:  {gm.Reputation} / {gm.StartingReputation}\n" +
                    $"SERVED: {gm.HumansServed}  (Perfect: {gm.PerfectDrinksServed})      MIMICS: {gm.MimicsCaught} caught  |  {gm.MimicsBreached}/{gm.MaxMimicBreaches} breach";
            }
            if (endMimicLogText != null)
            {
                var sb = new StringBuilder();
                if (gm.MimicLog.Count == 0)
                {
                    sb.Append("No Mimic reached the counter tonight.");
                }
                else
                {
                    for (int i = 0; i < gm.MimicLog.Count && i < 6; i++)
                    {
                        string line = gm.MimicLog[i];
                        bool caught = line.Contains("CAUGHT");
                        sb.Append(caught ? "<color=#4BB884>" : "<color=#DF3B3B>").Append(line).Append("</color>\n");
                    }
                    if (gm.MimicLog.Count > 6) sb.Append($"...and {gm.MimicLog.Count - 6} more.");
                }
                endMimicLogText.text = sb.ToString();
            }
        }
    }
}
