using System;
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Brewing;
using NightShift.Patrons;
using NightShift.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Core
{
    public enum GameState
    {
        Title = 0,
        Playing = 1,
        Paused = 2,
        Ended = 3
    }

    public enum TutorialStep
    {
        Inactive = 0,
        InspectId = 1,
        BrewGrind = 2,
        BrewTamp = 3,
        BrewShot = 4,
        ServeHuman = 5,
        InspectMimicId = 6,
        RejectMimic = 7,
        Completed = 8
    }

    public class NightShiftGameManager : MonoBehaviour
    {
        public static NightShiftGameManager Instance { get; private set; }

        [Header("Shift Rules & Balance")]
        public int TargetCoins = 250;
        public int StartingReputation = 5;
        public int MaxMimicBreaches = 3;
        public int MimicCatchBounty = 15;
        public float ShiftDurationSeconds = 480f; // 8 real minutes (18:00 -> 06:00)
        public float BasePatronPatienceSeconds = 95f;
        /// <summary>Patience each question costs: chatting is not free, but it is cheap.</summary>
        public float QuestionPatienceCostSeconds = 5f;

        [Header("Local LLM (Ollama) for patron answers")]
        [Tooltip("When Ollama is running, patrons answer questions with a local language model. Otherwise hand-written lines are used.")]
        public bool UseLocalLlm = true;
        public string OllamaEndpoint = "http://localhost:11434";
        public string OllamaModel = "llama3.2:3b";

        [Header("Scene References")]
        [SerializeField] private HybridFPSController playerController;
        [SerializeField] private CafeAtmosphereController atmosphere;
        [SerializeField] private EspressoMachineStation espressoStation;
        [SerializeField] private MidnightDripStation dripStation;
        [SerializeField] private IdClipboardInteractable idClipboard;
        [SerializeField] private Transform patronDoorSpawn;
        [SerializeField] private Transform patronCounterSpot;
        [SerializeField] private Transform baristaLookTarget;
        [SerializeField] private DialoguePoolSO dialoguePool;
        [SerializeField] private GameObject patronBodyPrefab;

        private GameState _state = GameState.Title;
        private float _elapsedShiftSeconds;
        private int _coins;
        private int _reputation;
        private int _mimicsBreached;
        private int _mimicsCaught;
        private int _humansServed;
        private int _perfectDrinksServed;
        private bool _shiftWon;
        private string _endReason = string.Empty;

        private PatronController _activePatron;
        private float _nextPatronTimer = 1.6f;
        private int _lastArchetypeIndex = -1;
        private bool _impatientLineShown;
        private bool _lookHintShown;
        private int _questionsAskedMask;
        private int _questionsAskedCount;
        public int QuestionsAskedCount => _questionsAskedCount;
        public int QuestionsRemaining => Mathf.Max(0, PatronInterrogation.MaxQuestionsPerPatron - _questionsAskedCount);

        private bool _idOverlayOpen;
        private bool _notesOverlayOpen;
        private bool _note22Pinned;
        private bool _note00Pinned;

        private string _currentDialogueSpeaker = string.Empty;
        private string _currentDialogueText = string.Empty;
        private string _feedbackBannerText = string.Empty;
        private Color _feedbackBannerColor = Color.white;
        private float _feedbackBannerTimer;
        private float _glitchFlashTimer;

        private Vector3 _playerInitialPos;
        private Quaternion _playerInitialRot;
        private readonly List<string> _pinnedNotes = new List<string>();
        private readonly List<string> _visitedHumansTonight = new List<string>();
        private readonly HashSet<string> _visitedHumanSet = new HashSet<string>();
        private bool _isTutorialMode;
        private TutorialStep _tutorialStep = TutorialStep.Inactive;
        private int _tutorialPatronIndex;

        public event Action<GameState> StateChanged;

        public GameState State => _state;
        public int Coins => _coins;
        public int Reputation => _reputation;
        public int MimicsBreached => _mimicsBreached;
        public int MimicsCaught => _mimicsCaught;
        public int HumansServed => _humansServed;
        public int PerfectDrinksServed => _perfectDrinksServed;
        public bool ShiftWon => _shiftWon;
        public string EndReason => _endReason;

        public float NormalizedShiftProgress => Mathf.Clamp01(_elapsedShiftSeconds / Mathf.Max(30f, ShiftDurationSeconds));
        public bool HasWaitingPatron => _activePatron != null && _activePatron.IsWaitingAtCounter;
        public GameObject PatronBodyPrefab => patronBodyPrefab;
        public PatronController ActivePatron => _activePatron;
        public DrinkType CurrentPatronOrder => HasWaitingPatron ? _activePatron.Encounter.OrderedDrink : DrinkType.None;
        public Transform BaristaLookTarget => baristaLookTarget;

        public bool IsIdOverlayOpen => _idOverlayOpen;
        public bool IsNotesOverlayOpen => _notesOverlayOpen;
        public bool IsOverlayOpen => _idOverlayOpen || _notesOverlayOpen;
        public bool IsTutorialMode => _isTutorialMode;
        public TutorialStep CurrentTutorialStep => _tutorialStep;

        public string CurrentDialogueSpeaker => _currentDialogueSpeaker;
        public string CurrentDialogueText => _currentDialogueText;
        public string FeedbackBannerText => _feedbackBannerTimer > 0f ? _feedbackBannerText : string.Empty;
        public Color FeedbackBannerColor => _feedbackBannerColor;
        public float GlitchFlashAlpha => Mathf.Clamp01(_glitchFlashTimer);
        public IReadOnlyList<string> PinnedNotes => _pinnedNotes;
        public IReadOnlyList<string> VisitedHumansTonight => _visitedHumansTonight;
        public bool HasVisitedHumanTonight(string fullName) => !string.IsNullOrEmpty(fullName) && _visitedHumanSet.Contains(fullName);
        public HybridFPSController Player => playerController;
        public EspressoMachineStation EspressoStation => espressoStation;
        public MidnightDripStation DripStation => dripStation;

        public void ConfigureReferences(
            HybridFPSController player,
            CafeAtmosphereController atmo,
            EspressoMachineStation espresso,
            MidnightDripStation drip,
            IdClipboardInteractable clipboard,
            Transform doorSpawn,
            Transform counterSpot,
            Transform lookTarget,
            DialoguePoolSO pool,
            GameObject patronMeshPrefab = null)
        {
            playerController = player;
            atmosphere = atmo;
            espressoStation = espresso;
            dripStation = drip;
            idClipboard = clipboard;
            patronDoorSpawn = doorSpawn;
            patronCounterSpot = counterSpot;
            baristaLookTarget = lookTarget;
            dialoguePool = pool;
            patronBodyPrefab = patronMeshPrefab;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (dialoguePool == null)
            {
                dialoguePool = ScriptableObject.CreateInstance<DialoguePoolSO>();
            }
            if (playerController != null)
            {
                _playerInitialPos = playerController.transform.position;
                _playerInitialRot = playerController.transform.rotation;
            }
        }

        private void Start()
        {
            EnterTitleState();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void EnterTitleState()
        {
            Time.timeScale = 1f;
            ClearActivePatron();
            CloseAllOverlays();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopAllBrewingLoops();
                AudioManager.Instance.SetPausedDuck(false);
            }

            if (atmosphere != null && playerController != null)
            {
                atmosphere.SetTitleCameraActive(true, playerController.PlayerCamera);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetState(GameState.Title);
        }

        public void StartTutorial()
        {
            StartShiftInternal(tutorialMode: true);
            if (UseLocalLlm) StartCoroutine(OllamaPatronBrain.Probe(OllamaEndpoint, OllamaModel));
        }

        public void SkipTutorial()
        {
            StartShiftInternal(tutorialMode: false);
        }

        public void StartShift()
        {
            StartShiftInternal(tutorialMode: false);
            if (UseLocalLlm) StartCoroutine(OllamaPatronBrain.Probe(OllamaEndpoint, OllamaModel));
        }

        private void StartShiftInternal(bool tutorialMode)
        {
            Time.timeScale = 1f;
            _isTutorialMode = tutorialMode;
            _tutorialStep = tutorialMode ? TutorialStep.InspectId : TutorialStep.Inactive;
            _tutorialPatronIndex = 0;

            _elapsedShiftSeconds = 0f;
            _coins = 0;
            _reputation = StartingReputation;
            _mimicsBreached = 0;
            _mimicsCaught = 0;
            _humansServed = 0;
            _perfectDrinksServed = 0;
            _shiftWon = false;
            _endReason = string.Empty;

            _note22Pinned = false;
            _note00Pinned = false;
            _lookHintShown = false;
            _visitedHumansTonight.Clear();
            _visitedHumanSet.Clear();
            _pinnedNotes.Clear();
            _pinnedNotes.Add(
                "18:00 SHIFT BRIEFING (DATE: 12 / 2026)\n" +
                "A valid human ID passes ALL of these. One miss = MIMIC, hit the alarm.\n" +
                "• ID NO starts with CR-\n" +
                "• EXP is 12/2026 or later\n" +
                "• Seal reads exactly: CROSSROADS OFFICIAL\n" +
                "• PHOTO matches the face at the counter (hair, skin)\n" +
                "• LOOK item on the card is actually worn\n" +
                "• Not on tonight's SEEN list (each human visits once)\n" +
                "• The BODY looks human: two eyes, normal height, normal skin, face forward\n" +
                "TIP: Press [Q] to ask them something (2 per patron). People answer like people.\n" +
                "     A Mimic sometimes doesn't. A strange answer is a hint, not proof: check the card.");

            ClearActivePatron();
            CloseAllOverlays();
            _currentDialogueSpeaker = string.Empty;
            _currentDialogueText = tutorialMode
                ? "Tutorial started. Wait a moment for your first patron..."
                : "Shift started (18:00). Wait for the door bell...";
            _nextPatronTimer = tutorialMode ? 0.5f : 1.5f;

            if (espressoStation != null) espressoStation.ResetStation();
            if (dripStation != null) dripStation.ResetStation();
            if (idClipboard != null) idClipboard.SetCardVisible(false);

            if (playerController != null)
            {
                playerController.ResetPlayerState(_playerInitialPos, _playerInitialRot);
                if (atmosphere != null)
                {
                    atmosphere.SetTitleCameraActive(false, playerController.PlayerCamera);
                }
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetPausedDuck(false);
                AudioManager.Instance.PlayManagementNote();
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            SetState(GameState.Playing);
            ShowFeedback(
                tutorialMode
                    ? "TUTORIAL"
                    : "SHIFT STARTED — 250c BY 06:00",
                CafePalette.AccentAmber,
                3.2f);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RestartShift()
        {
            Time.timeScale = 1f;
            Scene active = SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path))
            {
                SceneManager.LoadScene(active.buildIndex >= 0 ? active.name : active.path);
            }
            else
            {
                StartShift();
            }
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing)
            {
                if (IsOverlayOpen)
                {
                    CloseAllOverlays();
                    return;
                }

                Time.timeScale = 0f;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.StopAllBrewingLoops();
                    AudioManager.Instance.SetPausedDuck(true);
                    AudioManager.Instance.PlayButtonClick();
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                SetState(GameState.Paused);
            }
            else if (_state == GameState.Paused)
            {
                ResumeShift();
            }
        }

        public void ResumeShift()
        {
            if (_state != GameState.Paused) return;
            Time.timeScale = 1f;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetPausedDuck(false);
                AudioManager.Instance.PlayButtonClick();
            }

            bool unlock = IsOverlayOpen || (playerController != null && playerController.IsStationFocused);
            Cursor.lockState = unlock ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlock;
            SetState(GameState.Playing);
        }

        private void Update()
        {
            if (_state == GameState.Title)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartShift();
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_state == GameState.Playing || _state == GameState.Paused)
                {
                    TogglePause();
                    return;
                }
            }

            if (_state != GameState.Playing) return;

            if (_feedbackBannerTimer > 0f) _feedbackBannerTimer -= Time.deltaTime;
            if (_glitchFlashTimer > 0f) _glitchFlashTimer -= Time.deltaTime * 1.4f;

            if (_isTutorialMode)
            {
                UpdateTutorialProgression();
            }
            else
            {
                // Advance shift clock (18:00 -> 06:00)
                _elapsedShiftSeconds += Time.deltaTime;
                CheckStoryBeatNotes();

                if (_elapsedShiftSeconds >= ShiftDurationSeconds)
                {
                    EvaluateShiftEndAtSixAM();
                    return;
                }
            }

            // Spawn next patron when counter is free
            if (_activePatron == null && (!_isTutorialMode || _tutorialStep != TutorialStep.Completed))
            {
                _nextPatronTimer -= Time.deltaTime;
                if (_nextPatronTimer <= 0f)
                {
                    SpawnNextPatron();
                }
            }
        }

        private void CheckStoryBeatNotes()
        {
            float p = NormalizedShiftProgress;
            if (!_note22Pinned && p >= (4f / 12f))
            {
                _note22Pinned = true;
                _pinnedNotes.Add(
                    "22:00 MANAGEMENT NOTE\n" +
                    "• Neon sign started buzzing outside. Watch out for forged Bureau seals and missing accessories!");
                if (AudioManager.Instance != null) AudioManager.Instance.PlayManagementNote();
                ShowFeedback("NEW MANAGEMENT NOTE PINNED (22:00)", CafePalette.AccentAmber, 3.5f);
            }
            if (!_note00Pinned && p >= 0.5f)
            {
                _note00Pinned = true;
                _pinnedNotes.Add(
                    "00:00 MIDNIGHT ADVISORY\n" +
                    "• Crossroads rift activity peaking! Mimic frequency rises after midnight. Double-check surname checksums!");
                if (AudioManager.Instance != null) AudioManager.Instance.PlayManagementNote();
                ShowFeedback("00:00 MIDNIGHT — Rift drone detected. Stay sharp!", CafePalette.NeonCoral, 4.0f);
            }
        }

        private void SpawnNextPatron()
        {
            ActivePatronEncounter enc;
            if (_isTutorialMode)
            {
                bool spawnMimic = _tutorialPatronIndex >= 1;
                enc = IDCardGenerator.GenerateTutorialEncounter(dialoguePool, spawnMimic);
                _tutorialPatronIndex++;
            }
            else
            {
                float mimicChance = Mathf.Lerp(0.36f, 0.52f, NormalizedShiftProgress);
                enc = IDCardGenerator.GenerateEncounter(dialoguePool, mimicChance, _lastArchetypeIndex, _visitedHumanSet, out _lastArchetypeIndex);
            }

            var go = new GameObject($"Patron_{enc.Archetype.FullName}");
            var patron = go.AddComponent<PatronController>();
            Vector3 doorPos = patronDoorSpawn != null ? patronDoorSpawn.position : new Vector3(-2.2f, 0f, 3.8f);
            Vector3 counterPos = patronCounterSpot != null ? patronCounterSpot.position : new Vector3(0f, 0f, 1.35f);

            float patienceSec = _isTutorialMode
                ? BasePatronPatienceSeconds * 4.5f
                : Mathf.Lerp(BasePatronPatienceSeconds, BasePatronPatienceSeconds * 0.82f, NormalizedShiftProgress);
            patron.Initialize(enc, doorPos, counterPos, patienceSec, patronBodyPrefab);

            _activePatron = patron;
            _impatientLineShown = false;
            _questionsAskedMask = 0;
            _questionsAskedCount = 0;
            _currentDialogueSpeaker = "DOOR BELL";
            _currentDialogueText = "*Ding!* A patron steps in from the rain...";

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDoorBell();
            }
        }

        public void OnPatronReachedCounter(PatronController patron)
        {
            if (patron != _activePatron) return;
            if (idClipboard != null) idClipboard.SetCardVisible(true);

            _currentDialogueSpeaker = patron.Encounter.Archetype.FullName;
            _currentDialogueText = $"\"{patron.Encounter.GreetingLine}\"";
        }

        /// <summary>
        /// Barista asks the waiting patron a small-talk question. Humans answer normally; a Mimic
        /// sometimes answers in a way no person would. Two questions per patron, each costs patience.
        /// </summary>
        public void HandleAskAction()
        {
            if (_state != GameState.Playing || !HasWaitingPatron) return;

            if (_questionsAskedCount >= PatronInterrogation.MaxQuestionsPerPatron)
            {
                ShowFeedback("THEY'VE HAD ENOUGH QUESTIONS", CafePalette.WarningOrange, 2.0f);
                return;
            }

            ActivePatronEncounter enc = _activePatron.Encounter;
            if (!PatronInterrogation.Ask(enc, ref _questionsAskedMask, out string question, out string answer, out bool strange))
            {
                return;
            }

            _questionsAskedCount++;
            _activePatron.DrainPatience(QuestionPatienceCostSeconds);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();

            // Question rides in the speaker line so the one-line banner never overflows
            _currentDialogueSpeaker = $"YOU: \"{question}\"  →  {enc.Archetype.FullName.ToUpperInvariant()}";
            ShowFeedback($"ASKED {_questionsAskedCount}/{PatronInterrogation.MaxQuestionsPerPatron}", CafePalette.UiTextMuted, 1.6f);

            // Local LLM writes the words when it is running; the hand-written pool is the fallback.
            // The coin flip (strange or not) was already made above, so difficulty does not depend on the model.
            if (UseLocalLlm && OllamaPatronBrain.IsAvailable)
            {
                _currentDialogueText = "...";
                PatronController askedPatron = _activePatron;
                string fallback = answer;
                StartCoroutine(OllamaPatronBrain.Ask(OllamaEndpoint, OllamaModel, enc, question, strange, llmAnswer =>
                {
                    if (_activePatron != askedPatron || _state != GameState.Playing) return;   // patron already left
                    _currentDialogueText = $"\"{llmAnswer ?? fallback}\"";
                    if (llmAnswer == null) Debug.LogWarning($"[NightShift] Ollama answer failed, used canned line. {OllamaPatronBrain.LastError}");
                }));
            }
            else
            {
                _currentDialogueText = $"\"{answer}\"";
            }
        }

        public void NotifyPatronImpatient(PatronController patron)
        {
            if (patron != _activePatron || _impatientLineShown) return;
            _impatientLineShown = true;
            _currentDialogueSpeaker = patron.Encounter.Archetype.FullName;
            _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.ImpatientLines, "Is my drink almost ready?")}\"";
            ShowFeedback("PATRON IMPATIENT", CafePalette.WarningOrange, 2.5f);
        }

        public void OnPatronPatienceExpired(PatronController patron)
        {
            if (patron != _activePatron) return;
            CloseAllOverlays();
            if (idClipboard != null) idClipboard.SetCardVisible(false);

            _reputation = Mathf.Max(0, _reputation - 1);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayRepLoss();

            _currentDialogueSpeaker = patron.Encounter.Archetype.FullName;
            _currentDialogueText = "\"Forget it—I'm freezing out here and can't wait all night!\"";
            ShowFeedback("WALKED OUT  -1 REP", CafePalette.AlertCrimson, 3.0f);

            patron.TriggerLeaveNormal();
            _nextPatronTimer = 1.8f;

            if (_reputation <= 0)
            {
                EndShift(false, "Reputation dropped to 0 — Management terminated your shift.");
            }
        }

        public void OnPatronExitedDoor(PatronController patron)
        {
            if (_activePatron == patron)
            {
                _activePatron = null;
            }
        }

        public void HandleSpaceAction(HybridFPSController player)
        {
            if (_state != GameState.Playing || !HasWaitingPatron) return;

            if (player == null || !player.HeldCup.IsValid)
            {
                ShowFeedback($"ORDER: {BrewedCup.GetDisplayName(CurrentPatronOrder).ToUpperInvariant()}", CafePalette.AccentAmber, 2.0f);
                return;
            }

            BrewedCup served = player.TakeHeldCup();
            CloseAllOverlays();
            if (idClipboard != null) idClipboard.SetCardVisible(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCupSlide();

            ActivePatronEncounter enc = _activePatron.Encounter;

            if (enc.IsMimic)
            {
                // Served a Mimic -> Breach!
                _mimicsBreached++;
                _glitchFlashTimer = 1.0f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayMimicAttack();

                _currentDialogueSpeaker = "MIMIC BREACH";
                _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.MimicBreachedLines, "THANK YOU FOR SERVING US, BARISTA.")}\"";
                ShowFeedback($"BREACH {_mimicsBreached}/{MaxMimicBreaches}", CafePalette.AlertCrimson, 4.0f);

                _activePatron.TriggerMimicExposedRetreat();
                _nextPatronTimer = 2.0f;

                if (_mimicsBreached >= MaxMimicBreaches)
                {
                    EndShift(false, $"3 Mimics were served! The Crossroads café has been breached.");
                }
                return;
            }

            // Human served
            if (served.Type != enc.OrderedDrink)
            {
                _reputation = Mathf.Max(0, _reputation - 1);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayRepLoss();

                _currentDialogueSpeaker = enc.Archetype.FullName;
                _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.ServedBadOrWrongLines, "This isn't what I ordered!")}\"";
                ShowFeedback($"WRONG DRINK  -1 REP", CafePalette.AlertCrimson, 3.2f);
            }
            else if (served.Quality == DrinkQuality.Bad)
            {
                int halfPay = BrewedCup.GetBasePrice(served.Type) / 2;
                _coins += halfPay;
                _humansServed++;
                _reputation = Mathf.Max(0, _reputation - 1);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayRepLoss();

                _currentDialogueSpeaker = enc.Archetype.FullName;
                _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.ServedBadOrWrongLines, "Ugh, burnt shot... here's half price.")}\"";
                ShowFeedback($"BURNT CUP  +{halfPay}c  -1 REP", CafePalette.WarningOrange, 3.2f);
            }
            else
            {
                int basePay = BrewedCup.GetBasePrice(served.Type);
                int tip = BrewedCup.GetTipAmount(served.Quality);
                int total = basePay + tip;
                _coins += total;
                _humansServed++;
                bool perfect = served.Quality == DrinkQuality.Perfect;
                if (perfect) _perfectDrinksServed++;

                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoinsAndTip(perfect);

                _currentDialogueSpeaker = enc.Archetype.FullName;
                _currentDialogueText = perfect
                    ? $"\"{DialoguePoolSO.Pick(dialoguePool.ServedPerfectLines, "Incredible coffee! Keep the tip.")}\""
                    : $"\"{DialoguePoolSO.Pick(dialoguePool.ServedGoodLines, "Thanks, warm and solid.")}\"";

                string qualityTag = perfect ? "PERFECT" : "SERVED";
                ShowFeedback($"{qualityTag}  +{total}c", CafePalette.ValidMint, 2.8f);
            }

            _activePatron.TriggerLeaveNormal();
            _nextPatronTimer = 1.6f;

            RecordVisitedHuman(enc.Archetype.FullName);

            if (_isTutorialMode && !enc.IsMimic)
            {
                _tutorialStep = TutorialStep.InspectMimicId;
            }

            if (_reputation <= 0)
            {
                EndShift(false, "Reputation dropped to 0 — Too many dissatisfied patrons.");
            }
        }

        public void HandleRejectAction()
        {
            if (_state != GameState.Playing || !HasWaitingPatron) return;

            CloseAllOverlays();
            if (idClipboard != null) idClipboard.SetCardVisible(false);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySecurityAlarm();

            ActivePatronEncounter enc = _activePatron.Encounter;

            if (enc.IsMimic)
            {
                _mimicsCaught++;
                _coins += MimicCatchBounty;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayMimicReveal();

                _currentDialogueSpeaker = "EXPOSED MIMIC";
                _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.MimicExposedLines, "KHH—HOW DID YOU SPOT US?!")}\"";
                ShowFeedback($"MIMIC CAUGHT  +{MimicCatchBounty}c", CafePalette.ValidMint, 3.5f);

                _activePatron.TriggerMimicExposedRetreat();
                if (_isTutorialMode)
                {
                    _tutorialStep = TutorialStep.Completed;
                }
            }
            else
            {
                _reputation = Mathf.Max(0, _reputation - 1);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayRepLoss();

                _currentDialogueSpeaker = enc.Archetype.FullName;
                _currentDialogueText = $"\"{DialoguePoolSO.Pick(dialoguePool.HumanFalseRejectLines, "Hey! My ID is completely valid!")}\"";
                ShowFeedback("FALSE ALARM  -1 REP", CafePalette.AlertCrimson, 3.2f);

                _activePatron.TriggerLeaveNormal();
                RecordVisitedHuman(enc.Archetype.FullName);
                if (_reputation <= 0)
                {
                    EndShift(false, "Reputation dropped to 0 — Falsely rejected too many human patrons.");
                    return;
                }
            }

            _nextPatronTimer = 1.8f;
        }

        public void OpenIdInspection()
        {
            if (_state != GameState.Playing || !HasWaitingPatron) return;
            _notesOverlayOpen = false;
            _idOverlayOpen = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayIdClipboard();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (!_lookHintShown)
            {
                _lookHintShown = true;
                ShowFeedback("DRAG THE SCENE OR USE ARROW KEYS TO LOOK AT THE PATRON", CafePalette.UiTextMuted, 3.5f);
            }

            if (_isTutorialMode)
            {
                if (_tutorialStep == TutorialStep.InspectId)
                {
                    _tutorialStep = TutorialStep.BrewGrind;
                }
                else if (_tutorialStep == TutorialStep.InspectMimicId)
                {
                    _tutorialStep = TutorialStep.RejectMimic;
                }
            }
        }

        public void OpenManagementNotes()
        {
            if (_state != GameState.Playing) return;
            _idOverlayOpen = false;
            _notesOverlayOpen = true;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayManagementNote();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void CloseAllOverlays()
        {
            bool wasOpen = IsOverlayOpen;
            _idOverlayOpen = false;
            _notesOverlayOpen = false;
            if (wasOpen && _state == GameState.Playing)
            {
                bool focusUnlocked = playerController != null && playerController.IsStationFocused;
                Cursor.lockState = focusUnlocked ? CursorLockMode.None : CursorLockMode.Locked;
                Cursor.visible = focusUnlocked;
            }
        }

        private void EvaluateShiftEndAtSixAM()
        {
            bool enoughCoins = _coins >= TargetCoins;
            bool enoughRep = _reputation > 0;
            bool safeMimics = _mimicsBreached < MaxMimicBreaches;

            if (enoughCoins && enoughRep && safeMimics)
            {
                EndShift(true, $"06:00 Reached! Earned {_coins} Coins with {_reputation} Reputation and kept the Crossroads safe.");
            }
            else
            {
                string why = !enoughCoins
                    ? $"06:00 Reached, but earned {_coins}/{TargetCoins} Coins (rent unpaid)."
                    : "Shift requirements were not met.";
                EndShift(false, why);
            }
        }

        public void EndShift(bool won, string reason)
        {
            if (_state == GameState.Ended) return;
            _shiftWon = won;
            _endReason = reason;
            CloseAllOverlays();
            ClearActivePatron();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayShiftEndJingle(won);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SetState(GameState.Ended);
        }

        // Verification hooks for Playable-Loop floor checks
        public void AddCoinsForTest(int delta)
        {
            _coins = Mathf.Max(0, _coins + delta);
        }

        public string GetFormattedClockString()
        {
            float totalMinutes = NormalizedShiftProgress * 12f * 60f; // 720 minutes from 18:00 to 06:00
            int hour = (18 + Mathf.FloorToInt(totalMinutes / 60f)) % 24;
            int min = Mathf.FloorToInt(totalMinutes % 60f);
            return $"{hour:00}:{min:00}";
        }

        private void ShowFeedback(string text, Color color, float duration)
        {
            _feedbackBannerText = text;
            _feedbackBannerColor = color;
            _feedbackBannerTimer = duration;
        }

        private void UpdateTutorialProgression()
        {
            if (!_isTutorialMode) return;

            if (_tutorialStep == TutorialStep.BrewGrind && espressoStation != null &&
                espressoStation.State >= EspressoMachineState.GroundNeedTamp)
            {
                _tutorialStep = TutorialStep.BrewTamp;
            }
            else if (_tutorialStep == TutorialStep.BrewTamp && espressoStation != null &&
                     espressoStation.State >= EspressoMachineState.TampedReadyToBrew)
            {
                _tutorialStep = TutorialStep.BrewShot;
            }
            else if (_tutorialStep == TutorialStep.BrewShot && playerController != null &&
                     playerController.HeldCup.IsValid)
            {
                _tutorialStep = TutorialStep.ServeHuman;
            }
        }

        public bool GetTutorialBannerInfo(out string title, out string body)
        {
            if (!_isTutorialMode || _tutorialStep == TutorialStep.Inactive)
            {
                title = string.Empty;
                body = string.Empty;
                return false;
            }

            switch (_tutorialStep)
            {
                case TutorialStep.InspectId:
                    title = "1/6  CHECK ID";
                    body = "Click the ID Clipboard [E].";
                    break;
                case TutorialStep.BrewGrind:
                    title = "2/6  GRIND";
                    body = "Close ID [RMB]. Hold [E] on Grinder.";
                    break;
                case TutorialStep.BrewTamp:
                    title = "3/6  TAMP";
                    body = "Click Grinder [E] to tamp.";
                    break;
                case TutorialStep.BrewShot:
                    title = "4/6  PULL SHOT";
                    body = "Click Brew [E], stop in green, take cup.";
                    break;
                case TutorialStep.ServeHuman:
                    title = "5/6  SERVE";
                    body = "Press [Space] or click Serving Mat.";
                    break;
                case TutorialStep.InspectMimicId:
                    title = "6/6  CHECK NEXT ID";
                    body = "Open ID Clipboard [E] and spot the fake.";
                    break;
                case TutorialStep.RejectMimic:
                    title = "6/6  SOUND ALARM";
                    body = "Fake ID! Press [R] or click Red Alarm.";
                    break;
                default:
                    title = "READY";
                    body = "Tutorial done. Start your real shift.";
                    break;
            }
            return true;
        }

        private void RecordVisitedHuman(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return;
            if (_visitedHumanSet.Add(fullName))
            {
                _visitedHumansTonight.Add(fullName);
            }
        }

        private void ClearActivePatron()
        {
            if (_activePatron != null)
            {
                Destroy(_activePatron.gameObject);
                _activePatron = null;
            }
            if (idClipboard != null) idClipboard.SetCardVisible(false);
        }

        private void SetState(GameState next)
        {
            _state = next;
            StateChanged?.Invoke(_state);
        }
    }
}
