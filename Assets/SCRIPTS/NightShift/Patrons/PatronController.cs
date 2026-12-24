// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System.Collections.Generic;
using NightShift.Audio;
using NightShift.Core;
using UnityEngine;

namespace NightShift.Patrons
{
    public enum PatronStage
    {
        Entering = 0,
        WaitingAtCounter = 1,
        MimicGlitchRetreat = 2,
        Leaving = 3
    }

    /// <summary>
    /// Stylized 3D Toon patron built from tapered compound primitives with idle breathing,
    /// blinking eyes, accessory swaps, footsteps, and impatient finger tapping below 25% patience.
    /// </summary>
    public class PatronController : MonoBehaviour
    {
        private ActivePatronEncounter _encounter;
        private Vector3 _doorPosition;
        private Vector3 _thresholdPosition;
        private Vector3 _counterPosition;
        private bool _passedEntryThreshold;
        private bool _passedExitThreshold;
        private PatronStage _stage = PatronStage.Entering;

        private float _patience = 1f;
        private float _maxPatienceSeconds = 52f;
        private float _walkSpeed = 2.65f;
        private float _stepTimer;
        private float _tapTimer;
        private float _blinkTimer = 2.2f;
        private float _glitchTimer;

        private Transform _bodyRoot;
        private Transform _headRoot;
        private Transform _leftEye;
        private Transform _rightEye;
        private readonly List<MeshRenderer> _allRenderers = new List<MeshRenderer>();
        // (renderer, material slot) pairs that show skin, so a PhysicalTell can recolor only the flesh
        private readonly List<KeyValuePair<MeshRenderer, int>> _skinSlots = new List<KeyValuePair<MeshRenderer, int>>();

        // Physical tell state (Mimics only)
        private Quaternion _headBaseRotation = Quaternion.identity;
        private float _faceZ = 0.145f;   // local z of the face surface under HeadRoot
        private float _eyeX = 0.062f;    // half the distance between the eyes
        private Vector3 _eyeOpenScale = new Vector3(0.045f, 0.052f, 0.03f);
        private bool _eyesCanBlink = true;

        public ActivePatronEncounter Encounter => _encounter;
        public PatronStage Stage => _stage;
        public float PatienceNormalized => _patience;
        public bool IsWaitingAtCounter => _stage == PatronStage.WaitingAtCounter;

        public void Initialize(ActivePatronEncounter encounter, Vector3 doorPos, Vector3 counterPos, float patienceDurationSec, GameObject bodyPrefab = null)
        {
            _encounter = encounter;
            _doorPosition = doorPos;
            _thresholdPosition = new Vector3(doorPos.x, 0f, 3.75f);
            _counterPosition = counterPos;
            _passedEntryThreshold = false;
            _passedExitThreshold = false;
            _maxPatienceSeconds = Mathf.Max(20f, patienceDurationSec);
            _patience = 1f;
            _stage = PatronStage.Entering;

            transform.position = _doorPosition;
            LookToward(_thresholdPosition, instant: true);
            BuildStylizedVisual(encounter, bodyPrefab);
            ApplyPhysicalTell(encounter.PhysicalTell);
        }

        private void Update()
        {
            var gm = NightShiftGameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) return;

            switch (_stage)
            {
                case PatronStage.Entering:
                    UpdateEntering();
                    break;
                case PatronStage.WaitingAtCounter:
                    UpdateWaiting();
                    break;
                case PatronStage.MimicGlitchRetreat:
                    UpdateMimicGlitch();
                    break;
                case PatronStage.Leaving:
                    UpdateLeaving();
                    break;
            }

            UpdateIdleAndBlink();
        }

        private void UpdateEntering()
        {
            Vector3 target = _passedEntryThreshold ? _counterPosition : _thresholdPosition;
            transform.position = Vector3.MoveTowards(transform.position, target, _walkSpeed * Time.deltaTime);
            LookToward(target);

            // Walk bob & footsteps (#7)
            if (_bodyRoot != null)
            {
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.045f, 0f);
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = 0.38f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep(transform.position);
            }

            if (!_passedEntryThreshold)
            {
                if (Vector3.Distance(transform.position, _thresholdPosition) <= 0.06f)
                {
                    _passedEntryThreshold = true;
                }
                return;
            }

            if (Vector3.Distance(transform.position, _counterPosition) <= 0.03f)
            {
                transform.position = _counterPosition;
                // Snap cleanly to face toward barista (-Z / counter interior)
                if (NightShiftGameManager.Instance != null && NightShiftGameManager.Instance.BaristaLookTarget != null)
                {
                    LookToward(NightShiftGameManager.Instance.BaristaLookTarget.position, instant: true);
                }
                _stage = PatronStage.WaitingAtCounter;
                if (NightShiftGameManager.Instance != null)
                {
                    NightShiftGameManager.Instance.OnPatronReachedCounter(this);
                }
            }
        }

        private void UpdateWaiting()
        {
            _patience = Mathf.Clamp01(_patience - Time.deltaTime / _maxPatienceSeconds);

            // #16 Impatient finger tapping below 25% patience (speeds up as patience nears 0)
            if (_patience <= 0.25f && _patience > 0f)
            {
                _tapTimer -= Time.deltaTime;
                if (_tapTimer <= 0f)
                {
                    float urgency = 1f - (_patience / 0.25f);
                    _tapTimer = Mathf.Lerp(0.75f, 0.26f, urgency);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayFingerTap(transform.position + Vector3.up * 1.1f);
                    if (NightShiftGameManager.Instance != null)
                    {
                        NightShiftGameManager.Instance.NotifyPatronImpatient(this);
                    }
                }
            }

            if (_patience <= 0f && NightShiftGameManager.Instance != null)
            {
                NightShiftGameManager.Instance.OnPatronPatienceExpired(this);
            }
        }

        private void UpdateMimicGlitch()
        {
            _glitchTimer -= Time.deltaTime;
            float jitter = 0.08f;
            if (_bodyRoot != null)
            {
                _bodyRoot.localPosition = new Vector3(
                    Random.Range(-jitter, jitter),
                    Random.Range(-0.04f, 0.10f),
                    Random.Range(-jitter, jitter));
                _bodyRoot.localScale = new Vector3(
                    1f + Random.Range(-0.22f, 0.22f),
                    1.15f + Random.Range(-0.18f, 0.28f),
                    1f + Random.Range(-0.22f, 0.22f));
            }

            if (_glitchTimer <= 0f)
            {
                _stage = PatronStage.Leaving;
                _walkSpeed = 4.5f;
            }
        }

        private void UpdateLeaving()
        {
            Vector3 target = _passedExitThreshold ? _doorPosition : _thresholdPosition;
            transform.position = Vector3.MoveTowards(transform.position, target, _walkSpeed * Time.deltaTime);
            LookToward(target);

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = 0.34f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep(transform.position);
            }

            if (!_passedExitThreshold)
            {
                if (Vector3.Distance(transform.position, _thresholdPosition) <= 0.08f)
                {
                    _passedExitThreshold = true;
                }
                return;
            }

            if (Vector3.Distance(transform.position, _doorPosition) <= 0.08f)
            {
                if (NightShiftGameManager.Instance != null)
                {
                    NightShiftGameManager.Instance.OnPatronExitedDoor(this);
                }
                Destroy(gameObject);
            }
        }

        private void UpdateIdleAndBlink()
        {
            if (_bodyRoot != null && _stage == PatronStage.WaitingAtCounter)
            {
                float bob = Mathf.Sin(Time.time * 2.4f) * 0.018f;
                float fidget = _patience < 0.25f ? Mathf.Sin(Time.time * 14f) * 0.015f : 0f;
                _bodyRoot.localPosition = new Vector3(fidget, bob, 0f);
            }

            if (_headRoot != null && _stage == PatronStage.WaitingAtCounter)
            {
                float sway = Mathf.Sin(Time.time * 1.3f) * 4.5f;
                _headRoot.localRotation = _headBaseRotation * Quaternion.Euler(2f, sway, 0f);
            }

            _blinkTimer -= Time.deltaTime;
            if (_blinkTimer <= 0f)
            {
                _blinkTimer = Random.Range(2.4f, 4.8f);
            }
            bool blinking = _eyesCanBlink && _blinkTimer < 0.11f;
            Vector3 eyeScale = blinking ? new Vector3(_eyeOpenScale.x, 0.008f, _eyeOpenScale.z) : _eyeOpenScale;
            if (_leftEye != null) _leftEye.localScale = eyeScale;
            if (_rightEye != null) _rightEye.localScale = eyeScale;
        }

        /// <summary>
        /// Deforms the finished visual so a Mimic visibly fails to pass as human. Called once after the body is built.
        /// </summary>
        private void ApplyPhysicalTell(PhysicalTell tell)
        {
            if (tell == PhysicalTell.None || _bodyRoot == null || _headRoot == null) return;

            switch (tell)
            {
                case PhysicalTell.MissingEye:
                {
                    Transform gone = Random.value < 0.5f ? _leftEye : _rightEye;
                    if (gone != null)
                    {
                        MeshRenderer mr = gone.GetComponent<MeshRenderer>();
                        if (mr != null) _allRenderers.Remove(mr);
                        Destroy(gone.gameObject);
                        if (gone == _leftEye) _leftEye = null; else _rightEye = null;
                    }
                    break;
                }

                case PhysicalTell.ThirdEye:
                    // Forehead, just below the hair fringe, pushed out past the brow so hair can't swallow it
                    MakePart("ThirdEye", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.085f, _faceZ + 0.02f), new Vector3(0.05f, 0.058f, 0.03f), Quaternion.Euler(-14f, 0f, 0f), CafePalette.BaseboardTrim);
                    break;

                case PhysicalTell.Towering:
                    _bodyRoot.localScale = new Vector3(1.04f, 1.42f, 1.04f);
                    break;

                case PhysicalTell.Shrunken:
                    _bodyRoot.localScale = new Vector3(0.78f, 0.70f, 0.78f);
                    break;

                case PhysicalTell.AshenSkin:
                {
                    Material ashen = CafePalette.GetToonMaterial(CafePalette.Hex("#8E9A8C"));
                    for (int i = 0; i < _skinSlots.Count; i++)
                    {
                        MeshRenderer mr = _skinSlots[i].Key;
                        if (mr == null) continue;
                        Material[] mats = mr.sharedMaterials;
                        int slot = _skinSlots[i].Value;
                        if (slot >= 0 && slot < mats.Length)
                        {
                            mats[slot] = ashen;
                            mr.sharedMaterials = mats;
                        }
                    }
                    break;
                }

                case PhysicalTell.BackwardsFace:
                    _headBaseRotation = Quaternion.Euler(0f, 180f, 0f);
                    _headRoot.localRotation = _headBaseRotation;
                    break;

                case PhysicalTell.WideEyes:
                    _eyeOpenScale = new Vector3(0.095f, 0.11f, 0.045f);
                    _eyesCanBlink = false;
                    if (_leftEye != null) _leftEye.localPosition += new Vector3(-0.015f, 0.005f, 0.012f);
                    if (_rightEye != null) _rightEye.localPosition += new Vector3(0.015f, 0.005f, 0.012f);
                    break;

                case PhysicalTell.TiltedHead:
                    _headBaseRotation = Quaternion.Euler(0f, 0f, Random.value < 0.5f ? 34f : -34f);
                    _headRoot.localRotation = _headBaseRotation;
                    break;
            }
        }

        /// <summary>Spends some of the patron's patience, e.g. while the barista chats instead of working.</summary>
        public void DrainPatience(float seconds)
        {
            if (_stage != PatronStage.WaitingAtCounter) return;
            _patience = Mathf.Clamp01(_patience - Mathf.Max(0f, seconds) / _maxPatienceSeconds);
        }

        public void TriggerLeaveNormal()
        {
            _stage = PatronStage.Leaving;
            _walkSpeed = 2.9f;
        }

        public void TriggerMimicExposedRetreat()
        {
            _stage = PatronStage.MimicGlitchRetreat;
            _glitchTimer = 0.95f;
            Material glitchMat = CafePalette.GetToonMaterial(CafePalette.NeonCoral, 1.8f, CafePalette.AlertCrimson);
            for (int i = 0; i < _allRenderers.Count; i++)
            {
                if (_allRenderers[i] != null && i % 2 == 0)
                {
                    _allRenderers[i].sharedMaterial = glitchMat;
                }
            }
        }

        private void LookToward(Vector3 worldTarget, bool instant = false)
        {
            Vector3 flat = worldTarget - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flat.normalized);
                transform.rotation = instant ? targetRot : Quaternion.Slerp(transform.rotation, targetRot, 0.35f);
            }
        }

        private void BuildStylizedVisual(ActivePatronEncounter enc, GameObject bodyPrefab)
        {
            _bodyRoot = new GameObject("BodyRoot").transform;
            _bodyRoot.SetParent(transform, false);

            // The counter shows the ACTUAL look; the ID photo shows what the card claims (Archetype).
            PatronArchetype a = enc.ActualAppearance ?? enc.Archetype;

            if (bodyPrefab != null)
            {
                GameObject meshInst = Instantiate(bodyPrefab, _bodyRoot);
                meshInst.name = "BlenderPatronMesh";
                meshInst.transform.localPosition = Vector3.zero;
                // Preserve Blender FBX Z-up->Y-up root rotation and face +Z
                meshInst.transform.localRotation = Quaternion.Euler(0f, 180f, 0f) * bodyPrefab.transform.localRotation;
                meshInst.transform.localScale = Vector3.one;

                foreach (var col in meshInst.GetComponentsInChildren<Collider>()) Destroy(col);
                foreach (var mr in meshInst.GetComponentsInChildren<MeshRenderer>())
                {
                    Material[] mats = mr.sharedMaterials;
                    Material[] mapped = new Material[mats.Length];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string n = mats[i] != null ? mats[i].name : "";
                        if (n.Contains("Skin"))
                        {
                            mapped[i] = CafePalette.GetToonMaterial(a.SkinColor);
                            _skinSlots.Add(new KeyValuePair<MeshRenderer, int>(mr, i));
                        }
                        else if (n.Contains("OutfitPrimary")) mapped[i] = CafePalette.GetToonMaterial(a.OutfitPrimary);
                        else if (n.Contains("OutfitSecondary")) mapped[i] = CafePalette.GetToonMaterial(a.OutfitSecondary);
                        else mapped[i] = CafePalette.GetToonMaterial(CafePalette.MachineDarkMetal);
                    }
                    mr.sharedMaterials = mapped;
                    _allRenderers.Add(mr);
                }

                _headRoot = new GameObject("HeadRoot").transform;
                _headRoot.SetParent(_bodyRoot, false);
                _headRoot.localPosition = new Vector3(0f, 1.54f, 0f);
            }
            else
            {
                // Fallback primitive torso & head if FBX prefab missing
                MakePart("TorsoLower", PrimitiveType.Cylinder, _bodyRoot,
                    new Vector3(0f, 0.72f, 0f), new Vector3(0.38f, 0.38f, 0.25f), Quaternion.identity, a.OutfitPrimary);
                MakePart("TorsoChest", PrimitiveType.Sphere, _bodyRoot,
                    new Vector3(0f, 1.12f, 0f), new Vector3(0.46f, 0.42f, 0.30f), Quaternion.identity, a.OutfitPrimary);
                MakePart("ShirtLapel", PrimitiveType.Cube, _bodyRoot,
                    new Vector3(0f, 1.16f, 0.135f), new Vector3(0.15f, 0.26f, 0.06f), Quaternion.Euler(6f, 0f, 0f), a.OutfitSecondary);
                RegisterSkin(MakePart("Neck", PrimitiveType.Cylinder, _bodyRoot,
                    new Vector3(0f, 1.36f, 0f), new Vector3(0.13f, 0.08f, 0.13f), Quaternion.identity, a.SkinColor));

                _headRoot = new GameObject("HeadRoot").transform;
                _headRoot.SetParent(_bodyRoot, false);
                _headRoot.localPosition = new Vector3(0f, 1.54f, 0f);

                RegisterSkin(MakePart("Head", PrimitiveType.Sphere, _headRoot,
                    Vector3.zero, new Vector3(0.32f, 0.35f, 0.31f), Quaternion.identity, a.SkinColor));
                RegisterSkin(MakePart("Nose", PrimitiveType.Cube, _headRoot,
                    new Vector3(0f, -0.01f, 0.155f), new Vector3(0.038f, 0.052f, 0.045f), Quaternion.Euler(10f, 0f, 0f), a.SkinColor));
            }

            // Face geometry differs: the Blender head is wider (half-width ~0.27) and its face surface sits at z≈0.174,
            // while the primitive head sphere's face is at z≈0.145. Eyes must sit ON the surface or they are swallowed.
            bool fbxFace = bodyPrefab != null;
            _faceZ = fbxFace ? 0.174f : 0.145f;
            _eyeX = fbxFace ? 0.09f : 0.062f;
            float eyeZ = fbxFace ? _faceZ + 0.03f : _faceZ;   // in front of the glasses rims on the FBX face
            float rimZ = fbxFace ? _faceZ + 0.018f : 0.162f;

            // Eyes (always dynamic for blinking)
            _leftEye = MakePart("LeftEye", PrimitiveType.Sphere, _headRoot,
                new Vector3(-_eyeX, 0.03f, eyeZ), new Vector3(0.042f, 0.048f, 0.03f), Quaternion.identity, CafePalette.BaseboardTrim);
            _rightEye = MakePart("RightEye", PrimitiveType.Sphere, _headRoot,
                new Vector3(_eyeX, 0.03f, eyeZ), new Vector3(0.042f, 0.048f, 0.03f), Quaternion.identity, CafePalette.BaseboardTrim);

            // Hair style silhouettes
            switch (a.HairStyle)
            {
                case PatronHairStyle.ShortCrop:
                    MakePart("HairCrown", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.08f, -0.02f), new Vector3(0.33f, 0.22f, 0.32f), Quaternion.Euler(-6f, 0f, 0f), a.HairColor);
                    break;
                case PatronHairStyle.BobCut:
                    MakePart("HairCrown", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.08f, -0.02f), new Vector3(0.36f, 0.26f, 0.35f), Quaternion.Euler(-8f, 0f, 0f), a.HairColor);
                    MakePart("HairSideL", PrimitiveType.Capsule, _headRoot,
                        new Vector3(-0.15f, -0.02f, -0.02f), new Vector3(0.11f, 0.16f, 0.14f), Quaternion.identity, a.HairColor);
                    MakePart("HairSideR", PrimitiveType.Capsule, _headRoot,
                        new Vector3(0.15f, -0.02f, -0.02f), new Vector3(0.11f, 0.16f, 0.14f), Quaternion.identity, a.HairColor);
                    MakePart("HairBack", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, -0.01f, -0.14f), new Vector3(0.28f, 0.25f, 0.14f), Quaternion.identity, a.HairColor);
                    break;
                case PatronHairStyle.TopBun:
                    MakePart("HairCrown", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.08f, -0.02f), new Vector3(0.33f, 0.23f, 0.32f), Quaternion.Euler(-8f, 0f, 0f), a.HairColor);
                    MakePart("HairTopBun", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.23f, -0.07f), new Vector3(0.15f, 0.14f, 0.15f), Quaternion.identity, a.HairColor);
                    break;
                case PatronHairStyle.CurlyCrown:
                    MakePart("HairCurlyTop", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0f, 0.11f, -0.02f), new Vector3(0.40f, 0.30f, 0.38f), Quaternion.identity, a.HairColor);
                    MakePart("HairCurlyL", PrimitiveType.Sphere, _headRoot,
                        new Vector3(-0.15f, 0.05f, -0.02f), new Vector3(0.17f, 0.17f, 0.17f), Quaternion.identity, a.HairColor);
                    MakePart("HairCurlyR", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0.15f, 0.05f, -0.02f), new Vector3(0.17f, 0.17f, 0.17f), Quaternion.identity, a.HairColor);
                    break;
                case PatronHairStyle.SidePart:
                    MakePart("HairCrown", PrimitiveType.Sphere, _headRoot,
                        new Vector3(0.02f, 0.09f, -0.01f), new Vector3(0.35f, 0.25f, 0.34f), Quaternion.Euler(-8f, 0f, -6f), a.HairColor);
                    MakePart("HairSweep", PrimitiveType.Cube, _headRoot,
                        new Vector3(-0.04f, 0.14f, 0.08f), new Vector3(0.24f, 0.08f, 0.14f), Quaternion.Euler(10f, 0f, -10f), a.HairColor);
                    break;
                case PatronHairStyle.Bald:
                    MakePart("HairFringeBack", PrimitiveType.Cylinder, _headRoot,
                        new Vector3(0f, 0.01f, -0.04f), new Vector3(0.32f, 0.04f, 0.28f), Quaternion.identity, a.HairColor);
                    break;
            }

            // Accessories (Actual3DAccessory — mimics with AppearanceMismatch visibly differ from ID!)
            bool hasGlasses    = enc.Actual3DAccessory == PatronAccessory.Glasses || enc.Actual3DAccessory == PatronAccessory.GlassesAndScarf;
            bool hasScarf      = enc.Actual3DAccessory == PatronAccessory.AmberScarf || enc.Actual3DAccessory == PatronAccessory.GlassesAndScarf;
            bool hasBeanie     = enc.Actual3DAccessory == PatronAccessory.CobaltBeanie;
            bool hasFlatCap    = enc.Actual3DAccessory == PatronAccessory.FlatCap;
            bool hasHeadphones = enc.Actual3DAccessory == PatronAccessory.Headphones;
            bool hasEarrings   = enc.Actual3DAccessory == PatronAccessory.GoldEarrings;

            if (hasGlasses)
            {
                float rimX = fbxFace ? _eyeX : 0.07f;
                MakePart("GlassesBridge", PrimitiveType.Cube, _headRoot,
                    new Vector3(0f, 0.035f, rimZ + 0.003f), new Vector3(rimX * 2.6f, 0.016f, 0.018f), Quaternion.identity, CafePalette.MachineBrass);
                MakePart("GlassesRimL", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(-rimX, 0.032f, rimZ), new Vector3(0.075f, 0.008f, 0.075f), Quaternion.Euler(90f, 0f, 0f), CafePalette.MachineBrass);
                MakePart("GlassesRimR", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(rimX, 0.032f, rimZ), new Vector3(0.075f, 0.008f, 0.075f), Quaternion.Euler(90f, 0f, 0f), CafePalette.MachineBrass);
            }

            if (hasScarf)
            {
                MakePart("ScarfRing", PrimitiveType.Cylinder, _bodyRoot,
                    new Vector3(0f, 1.33f, 0.01f), new Vector3(0.28f, 0.055f, 0.26f), Quaternion.Euler(5f, 0f, 0f), CafePalette.AccentAmber);
                MakePart("ScarfTail", PrimitiveType.Cube, _bodyRoot,
                    new Vector3(0.07f, 1.17f, 0.16f), new Vector3(0.075f, 0.24f, 0.035f), Quaternion.Euler(4f, 0f, -8f), CafePalette.AccentAmber);
            }

            if (hasBeanie)
            {
                MakePart("BeanieDome", PrimitiveType.Sphere, _headRoot,
                    new Vector3(0f, 0.13f, -0.01f), new Vector3(0.36f, 0.24f, 0.35f), Quaternion.Euler(-10f, 0f, 0f), CafePalette.CobaltAccent);
                MakePart("BeaniePom", PrimitiveType.Sphere, _headRoot,
                    new Vector3(0f, 0.26f, -0.04f), new Vector3(0.09f, 0.09f, 0.09f), Quaternion.identity, CafePalette.CeramicCream);
            }

            if (hasFlatCap)
            {
                MakePart("FlatCapCrown", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(0f, 0.14f, 0f), new Vector3(0.35f, 0.05f, 0.36f), Quaternion.Euler(6f, 0f, 0f), CafePalette.OutfitTweed);
                MakePart("FlatCapBrim", PrimitiveType.Cube, _headRoot,
                    new Vector3(0f, 0.105f, 0.17f), new Vector3(0.24f, 0.025f, 0.13f), Quaternion.Euler(8f, 0f, 0f), CafePalette.BaseboardTrim);
            }

            if (hasHeadphones)
            {
                MakePart("HeadphoneBand", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(0f, 0.15f, 0f), new Vector3(0.38f, 0.03f, 0.06f), Quaternion.identity, CafePalette.MachineDarkMetal);
                MakePart("HeadphoneCupL", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(-0.18f, 0.02f, 0f), new Vector3(0.11f, 0.045f, 0.11f), Quaternion.Euler(0f, 0f, 90f), CafePalette.NeonCoral);
                MakePart("HeadphoneCupR", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(0.18f, 0.02f, 0f), new Vector3(0.11f, 0.045f, 0.11f), Quaternion.Euler(0f, 0f, 90f), CafePalette.NeonCoral);
            }

            if (hasEarrings)
            {
                MakePart("EarringL", PrimitiveType.Sphere, _headRoot,
                    new Vector3(-0.165f, -0.04f, 0.01f), new Vector3(0.042f, 0.055f, 0.042f), Quaternion.identity, CafePalette.MachineBrass);
                MakePart("EarringR", PrimitiveType.Sphere, _headRoot,
                    new Vector3(0.165f, -0.04f, 0.01f), new Vector3(0.042f, 0.055f, 0.042f), Quaternion.identity, CafePalette.MachineBrass);
            }
        }

        private void RegisterSkin(Transform part)
        {
            MeshRenderer mr = part != null ? part.GetComponent<MeshRenderer>() : null;
            if (mr != null) _skinSlots.Add(new KeyValuePair<MeshRenderer, int>(mr, 0));
        }

        private Transform MakePart(string partName, PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;

            // Strip primitive colliders per placeholder-assets floor rule
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = CafePalette.GetToonMaterial(color);
                _allRenderers.Add(mr);
            }
            return go.transform;
        }
    }
}
