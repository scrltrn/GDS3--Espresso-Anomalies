// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Brewing;
using NightShift.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightShift.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class HybridFPSController : MonoBehaviour
    {
        [Header("Movement & Look")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float moveSpeed = 3.6f;
        [SerializeField] private float mouseSensitivity = 2.0f;
        [SerializeField] private float interactionDistance = 7.5f;

        [Header("Station Focus")]
        [SerializeField] private List<StationFocusNode> stations = new List<StationFocusNode>();
        [SerializeField] private float focusLerpSpeed = 10f;

        [Header("Held Cup Visual")]
        [SerializeField] private Transform handCupRoot;
        [SerializeField] private MeshRenderer handCupLiquidRenderer;
        [SerializeField] private GameObject handCupFoamVisual;

        private CharacterController _cc;
        private Vector3 _defaultCamLocalPos;
        private float _pitch;
        private float _overlayYaw;    // look offset while the ID card is open
        private float _overlayPitch;
        private float _verticalVelocity;

        private int _focusedStationIndex = -1;
        private IInteractable _hoveredInteractable;
        private IInteractable _activeHoldInteractable;
        private BrewedCup _heldCup = BrewedCup.Empty;
        private readonly List<(Collider col, IInteractable interactable)> _interactableCache = new List<(Collider, IInteractable)>();

        // Debug/automation input hook for automated verification drives
        [HideInInspector] public Vector2 ExternalMoveInput;

        public Camera PlayerCamera => playerCamera;
        public bool IsStationFocused => _focusedStationIndex >= 0 && _focusedStationIndex < stations.Count;
        public StationFocusNode ActiveStation => IsStationFocused ? stations[_focusedStationIndex] : null;
        public IInteractable HoveredInteractable => _hoveredInteractable;
        public BrewedCup HeldCup => _heldCup;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }
            if (playerCamera != null)
            {
                _defaultCamLocalPos = playerCamera.transform.localPosition;
                playerCamera.nearClipPlane = 0.03f;
            }
            UpdateHeldCupVisual();
            RefreshInteractableCache();
        }

        private void RefreshInteractableCache()
        {
            _interactableCache.Clear();
            var allCols = FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allCols.Length; i++)
            {
                Collider c = allCols[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                IInteractable inter = c.GetComponentInParent<IInteractable>();
                if (inter != null)
                {
                    _interactableCache.Add((c, inter));
                }
            }
        }

        public void ConfigureReferences(Camera cam, List<StationFocusNode> stationNodes, Transform cupRoot, MeshRenderer liquidRenderer, GameObject foamObj)
        {
            playerCamera = cam;
            if (playerCamera != null)
            {
                _defaultCamLocalPos = playerCamera.transform.localPosition;
                playerCamera.nearClipPlane = 0.03f;
            }
            stations = stationNodes ?? new List<StationFocusNode>();
            handCupRoot = cupRoot;
            handCupLiquidRenderer = liquidRenderer;
            handCupFoamVisual = foamObj;
            UpdateHeldCupVisual();
        }

        public void ResetPlayerState(Vector3 spawnPos, Quaternion spawnRot)
        {
            ExitStationFocus(silent: true);
            _heldCup = BrewedCup.Empty;
            UpdateHeldCupVisual();
            _pitch = 6f;
            if (_cc != null) _cc.enabled = false;
            transform.SetPositionAndRotation(spawnPos, spawnRot);
            if (_cc != null) _cc.enabled = true;
            if (playerCamera != null)
            {
                playerCamera.transform.localPosition = _defaultCamLocalPos;
                playerCamera.transform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void Update()
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || gm.State != GameState.Playing)
            {
                ReleaseHoldIfNeeded();
                return;
            }

            if (gm.IsOverlayOpen)
            {
                ReleaseHoldIfNeeded();
                // Allow A/D or Right-Click or Tab to close overlay & navigate
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Tab))
                {
                    gm.CloseAllOverlays();
                }
                else if (Input.GetKeyDown(KeyCode.Space))
                {
                    gm.CloseAllOverlays();
                    gm.HandleSpaceAction(this);
                }
                else if (Input.GetKeyDown(KeyCode.R))
                {
                    gm.CloseAllOverlays();
                    gm.HandleRejectAction();
                }
                else if (Input.GetKeyDown(KeyCode.Q))
                {
                    // Ask while the card stays open: the answer appears in the dialogue banner
                    gm.HandleAskAction();
                }
                UpdateOverlayLook(gm);
                return;
            }

            _overlayYaw = 0f;
            _overlayPitch = 0f;
            HandleStationHotkeys();

            if (IsStationFocused)
            {
                UpdateStationFocusCamera();
            }
            else
            {
                UpdateFreeWalkAndLook();
            }

            UpdateInteractionRaycast();
            HandleInteractionInputs();
            HandleGlobalShiftShortcuts(gm);
        }

        private void HandleStationHotkeys()
        {
            // Number keys 1..4 focus stations directly; Tab toggles focus
            if (Input.GetKeyDown(KeyCode.Alpha1) && stations.Count > 0) FocusStation(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) && stations.Count > 1) FocusStation(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3) && stations.Count > 2) FocusStation(2);
            else if (Input.GetKeyDown(KeyCode.Alpha4) && stations.Count > 3) FocusStation(3);
            else if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (IsStationFocused) ExitStationFocus();
                else if (stations.Count > 0) FocusStation(0);
            }

            if (IsStationFocused)
            {
                // GDD A/D switches between stations while focused; S or Right-Click steps back to free walk
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    int next = (_focusedStationIndex - 1 + stations.Count) % stations.Count;
                    FocusStation(next);
                }
                else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                {
                    int next = (_focusedStationIndex + 1) % stations.Count;
                    FocusStation(next);
                }
                else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.W) || Input.GetMouseButtonDown(1))
                {
                    ExitStationFocus();
                }
            }
        }

        public void FocusStation(int index)
        {
            if (stations == null || index < 0 || index >= stations.Count) return;
            if (_focusedStationIndex != index)
            {
                _focusedStationIndex = index;
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayStationSwitch();
                }
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ExitStationFocus(bool silent = false)
        {
            if (_focusedStationIndex != -1 && !silent && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayStationSwitch();
            }
            _focusedStationIndex = -1;
            if (NightShiftGameManager.Instance != null &&
                NightShiftGameManager.Instance.State == GameState.Playing &&
                !NightShiftGameManager.Instance.IsOverlayOpen)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        /// <summary>
        /// With the ID card open the cursor is free for the buttons, so looking around works by
        /// dragging with the left mouse button on the scene (not on UI) or with the arrow keys.
        /// The look is an offset on top of the station camera, limited so the card never leaves the screen.
        /// </summary>
        private void UpdateOverlayLook(NightShiftGameManager gm)
        {
            if (!gm.IsIdOverlayOpen || playerCamera == null) return;

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            float dx = 0f, dy = 0f;
            if (Input.GetMouseButton(0) && !overUi)
            {
                dx = Input.GetAxis("Mouse X") * mouseSensitivity;
                dy = Input.GetAxis("Mouse Y") * mouseSensitivity;
            }
            float kx = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float ky = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            dx += kx * 95f * Time.deltaTime;
            dy += ky * 65f * Time.deltaTime;

            _overlayYaw = Mathf.Clamp(_overlayYaw + dx, -70f, 70f);
            _overlayPitch = Mathf.Clamp(_overlayPitch - dy, -40f, 40f);

            Quaternion baseRot = IsStationFocused && ActiveStation != null && ActiveStation.CameraAnchor != null
                ? ActiveStation.CameraAnchor.rotation
                : transform.rotation * Quaternion.Euler(_pitch, 0f, 0f);
            Quaternion target = baseRot * Quaternion.Euler(_overlayPitch, _overlayYaw, 0f);
            playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation, target, Time.deltaTime * 14f);
        }

        private void UpdateStationFocusCamera()
        {
            StationFocusNode node = ActiveStation;
            if (node == null || node.CameraAnchor == null || playerCamera == null) return;

            playerCamera.transform.position = Vector3.Lerp(
                playerCamera.transform.position,
                node.CameraAnchor.position,
                Time.deltaTime * focusLerpSpeed);
            playerCamera.transform.rotation = Quaternion.Slerp(
                playerCamera.transform.rotation,
                node.CameraAnchor.rotation,
                Time.deltaTime * focusLerpSpeed);
        }

        private void UpdateFreeWalkAndLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            transform.Rotate(0f, mouseX, 0f);
            _pitch = Mathf.Clamp(_pitch - mouseY, -72f, 84f);

            if (playerCamera != null)
            {
                Vector3 targetWorldPos = transform.TransformPoint(_defaultCamLocalPos);
                playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, targetWorldPos, Time.deltaTime * 16f);
                Quaternion targetRot = transform.rotation * Quaternion.Euler(_pitch, 0f, 0f);
                playerCamera.transform.rotation = Quaternion.Slerp(playerCamera.transform.rotation, targetRot, Time.deltaTime * 20f);
            }

            float moveX = ExternalMoveInput.x;
            float moveZ = ExternalMoveInput.y;
            if (Input.GetKey(KeyCode.D)) moveX += 1f;
            if (Input.GetKey(KeyCode.A)) moveX -= 1f;
            if (Input.GetKey(KeyCode.W)) moveZ += 1f;
            if (Input.GetKey(KeyCode.S)) moveZ -= 1f;

            Vector3 inputDir = new Vector3(moveX, 0f, moveZ);
            if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

            Vector3 moveWorld = transform.TransformDirection(inputDir) * moveSpeed;

            if (_cc.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += Physics.gravity.y * Time.deltaTime;
            }

            moveWorld.y = _verticalVelocity;
            _cc.Move(moveWorld * Time.deltaTime);
        }

        private void UpdateInteractionRaycast()
        {
            _hoveredInteractable = null;
            if (playerCamera == null) return;

            if (IsStationFocused && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            if (_interactableCache.Count == 0)
            {
                RefreshInteractableCache();
            }

            Ray ray = IsStationFocused
                ? playerCamera.ScreenPointToRay(Input.mousePosition)
                : new Ray(playerCamera.transform.position, playerCamera.transform.forward);

            float maxDist = IsStationFocused ? 8.5f : interactionDistance;

            // Pass 1: Direct exact raycast against every interactable collider (immune to counter-lip blocking)
            float bestDirectDist = maxDist;
            IInteractable bestDirect = null;

            for (int i = 0; i < _interactableCache.Count; i++)
            {
                var entry = _interactableCache[i];
                if (entry.col == null || !entry.col.enabled || !entry.col.gameObject.activeInHierarchy) continue;

                if (entry.col.bounds.Contains(ray.origin))
                {
                    bestDirect = entry.interactable;
                    bestDirectDist = 0f;
                    break;
                }

                if (entry.col.Raycast(ray, out RaycastHit hit, bestDirectDist))
                {
                    bestDirectDist = hit.distance;
                    bestDirect = entry.interactable;
                }
            }

            if (bestDirect != null)
            {
                _hoveredInteractable = bestDirect;
                return;
            }

            // Pass 2: Generous aim-cone assist (works seamlessly both up close and far away)
            float bestScore = float.MaxValue;
            IInteractable bestAssist = null;
            const float maxConeAngleDeg = 9.5f;
            const float maxPerpDist = 0.18f;

            for (int i = 0; i < _interactableCache.Count; i++)
            {
                var entry = _interactableCache[i];
                if (entry.col == null || !entry.col.enabled || !entry.col.gameObject.activeInHierarchy) continue;

                Vector3 center = entry.col.bounds.center;
                Vector3 toCenter = center - ray.origin;
                float forwardProj = Vector3.Dot(toCenter, ray.direction);
                if (forwardProj < 0.05f || forwardProj > maxDist) continue;

                Vector3 pointOnRay = ray.origin + ray.direction * forwardProj;
                Vector3 closestOnBounds = entry.col.bounds.ClosestPoint(pointOnRay);
                float perpDist = Vector3.Distance(pointOnRay, closestOnBounds);
                float angleDeg = Vector3.Angle(ray.direction, (closestOnBounds - ray.origin).normalized);

                if (angleDeg <= maxConeAngleDeg || perpDist <= maxPerpDist)
                {
                    float score = angleDeg * 0.1f + perpDist;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestAssist = entry.interactable;
                    }
                }
            }

            _hoveredInteractable = bestAssist;
        }

        private void HandleInteractionInputs()
        {
            bool pointerOverUi = IsStationFocused && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool down = !pointerOverUi && (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0));
            bool held = Input.GetKey(KeyCode.E) || Input.GetMouseButton(0);
            bool up = Input.GetKeyUp(KeyCode.E) || Input.GetMouseButtonUp(0);

            if (down && _hoveredInteractable != null)
            {
                _activeHoldInteractable = _hoveredInteractable;
                _hoveredInteractable.OnInteractDown(this);
            }

            if (held && _activeHoldInteractable != null)
            {
                _activeHoldInteractable.OnInteractHold(this, Time.deltaTime);
            }

            if (up || !held)
            {
                ReleaseHoldIfNeeded();
            }
        }

        private void ReleaseHoldIfNeeded()
        {
            if (_activeHoldInteractable != null)
            {
                _activeHoldInteractable.OnInteractUp(this);
                _activeHoldInteractable = null;
            }
        }

        private void HandleGlobalShiftShortcuts(NightShiftGameManager gm)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                gm.HandleSpaceAction(this);
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                gm.HandleRejectAction();
            }
            else if (Input.GetKeyDown(KeyCode.Q))
            {
                gm.HandleAskAction();
            }
        }

        public bool GiveCup(BrewedCup cup)
        {
            if (_heldCup.IsValid) return false;
            _heldCup = cup;
            UpdateHeldCupVisual();
            return true;
        }

        public BrewedCup TakeHeldCup()
        {
            BrewedCup c = _heldCup;
            _heldCup = BrewedCup.Empty;
            UpdateHeldCupVisual();
            return c;
        }

        public void ClearHeldCup()
        {
            _heldCup = BrewedCup.Empty;
            UpdateHeldCupVisual();
        }

        private void UpdateHeldCupVisual()
        {
            if (handCupRoot != null)
            {
                handCupRoot.gameObject.SetActive(_heldCup.IsValid);
            }
            if (!_heldCup.IsValid) return;

            if (handCupLiquidRenderer != null)
            {
                Color liq = CafePalette.EspressoLiquid;
                if (_heldCup.Type == DrinkType.Espresso) liq = CafePalette.CremaGold;
                else if (_heldCup.Type == DrinkType.Cappuccino) liq = CafePalette.SteamedMilk;
                else if (_heldCup.Type == DrinkType.BlackMidnightDrip) liq = CafePalette.MidnightDripBrew;
                handCupLiquidRenderer.sharedMaterial = CafePalette.GetToonMaterial(liq);
            }
            if (handCupFoamVisual != null)
            {
                handCupFoamVisual.SetActive(_heldCup.Type == DrinkType.Cappuccino);
            }
        }
    }
}
