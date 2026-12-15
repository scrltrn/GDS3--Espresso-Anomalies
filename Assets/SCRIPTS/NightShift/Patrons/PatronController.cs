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
        private Vector3 _counterPosition;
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

        public ActivePatronEncounter Encounter => _encounter;
        public PatronStage Stage => _stage;
        public float PatienceNormalized => _patience;
        public bool IsWaitingAtCounter => _stage == PatronStage.WaitingAtCounter;

        public void Initialize(ActivePatronEncounter encounter, Vector3 doorPos, Vector3 counterPos, float patienceDurationSec)
        {
            _encounter = encounter;
            _doorPosition = doorPos;
            _counterPosition = counterPos;
            _maxPatienceSeconds = Mathf.Max(20f, patienceDurationSec);
            _patience = 1f;
            _stage = PatronStage.Entering;

            transform.position = _doorPosition;
            LookToward(_counterPosition);
            BuildStylizedVisual(encounter);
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
            transform.position = Vector3.MoveTowards(transform.position, _counterPosition, _walkSpeed * Time.deltaTime);
            LookToward(_counterPosition);

            // Walk bob & footsteps (#7)
            if (_bodyRoot != null)
            {
                _bodyRoot.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.045f, 0f);
            }

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = 0.38f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep();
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
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayFingerTap();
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
            transform.position = Vector3.MoveTowards(transform.position, _doorPosition, _walkSpeed * Time.deltaTime);
            LookToward(_doorPosition);

            _stepTimer -= Time.deltaTime;
            if (_stepTimer <= 0f)
            {
                _stepTimer = 0.34f;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayFootstep();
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
                _headRoot.localRotation = Quaternion.Euler(2f, sway, 0f);
            }

            _blinkTimer -= Time.deltaTime;
            if (_blinkTimer <= 0f)
            {
                _blinkTimer = Random.Range(2.4f, 4.8f);
            }
            bool blinking = _blinkTimer < 0.11f;
            if (_leftEye != null) _leftEye.localScale = new Vector3(0.045f, blinking ? 0.008f : 0.052f, 0.03f);
            if (_rightEye != null) _rightEye.localScale = new Vector3(0.045f, blinking ? 0.008f : 0.052f, 0.03f);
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

        private void BuildStylizedVisual(ActivePatronEncounter enc)
        {
            _bodyRoot = new GameObject("BodyRoot").transform;
            _bodyRoot.SetParent(transform, false);

            PatronArchetype a = enc.Archetype;

            // Torso & Coat (tapered two-tone silhouette)
            MakePart("TorsoLower", PrimitiveType.Cylinder, _bodyRoot,
                new Vector3(0f, 0.72f, 0f), new Vector3(0.38f, 0.38f, 0.25f), Quaternion.identity, a.OutfitPrimary);
            MakePart("TorsoChest", PrimitiveType.Sphere, _bodyRoot,
                new Vector3(0f, 1.12f, 0f), new Vector3(0.46f, 0.42f, 0.30f), Quaternion.identity, a.OutfitPrimary);
            MakePart("ShirtLapel", PrimitiveType.Cube, _bodyRoot,
                new Vector3(0f, 1.16f, 0.135f), new Vector3(0.15f, 0.26f, 0.06f), Quaternion.Euler(6f, 0f, 0f), a.OutfitSecondary);

            // Connected shoulders & natural hanging arms
            MakePart("LeftShoulder", PrimitiveType.Sphere, _bodyRoot,
                new Vector3(-0.22f, 1.22f, 0f), new Vector3(0.14f, 0.14f, 0.14f), Quaternion.identity, a.OutfitPrimary);
            MakePart("RightShoulder", PrimitiveType.Sphere, _bodyRoot,
                new Vector3(0.22f, 1.22f, 0f), new Vector3(0.14f, 0.14f, 0.14f), Quaternion.identity, a.OutfitPrimary);
            MakePart("LeftArm", PrimitiveType.Capsule, _bodyRoot,
                new Vector3(-0.245f, 0.98f, 0.02f), new Vector3(0.11f, 0.24f, 0.11f), Quaternion.Euler(6f, 0f, -7f), a.OutfitPrimary);
            MakePart("RightArm", PrimitiveType.Capsule, _bodyRoot,
                new Vector3(0.245f, 0.98f, 0.02f), new Vector3(0.11f, 0.24f, 0.11f), Quaternion.Euler(6f, 0f, 7f), a.OutfitPrimary);
            MakePart("LeftHand", PrimitiveType.Sphere, _bodyRoot,
                new Vector3(-0.265f, 0.75f, 0.05f), new Vector3(0.085f, 0.085f, 0.085f), Quaternion.identity, a.SkinColor);
            MakePart("RightHand", PrimitiveType.Sphere, _bodyRoot,
                new Vector3(0.265f, 0.75f, 0.05f), new Vector3(0.085f, 0.085f, 0.085f), Quaternion.identity, a.SkinColor);

            // Legs
            MakePart("LeftLeg", PrimitiveType.Capsule, _bodyRoot,
                new Vector3(-0.11f, 0.24f, 0f), new Vector3(0.13f, 0.24f, 0.13f), Quaternion.Euler(0f, 0f, 2f), CafePalette.MachineDarkMetal);
            MakePart("RightLeg", PrimitiveType.Capsule, _bodyRoot,
                new Vector3(0.11f, 0.24f, 0f), new Vector3(0.13f, 0.24f, 0.13f), Quaternion.Euler(0f, 0f, -2f), CafePalette.MachineDarkMetal);

            // Neck & Head
            MakePart("Neck", PrimitiveType.Cylinder, _bodyRoot,
                new Vector3(0f, 1.36f, 0f), new Vector3(0.13f, 0.08f, 0.13f), Quaternion.identity, a.SkinColor);

            _headRoot = new GameObject("HeadRoot").transform;
            _headRoot.SetParent(_bodyRoot, false);
            _headRoot.localPosition = new Vector3(0f, 1.54f, 0f);

            MakePart("Head", PrimitiveType.Sphere, _headRoot,
                Vector3.zero, new Vector3(0.32f, 0.35f, 0.31f), Quaternion.identity, a.SkinColor);
            MakePart("Nose", PrimitiveType.Cube, _headRoot,
                new Vector3(0f, -0.01f, 0.155f), new Vector3(0.038f, 0.052f, 0.045f), Quaternion.Euler(10f, 0f, 0f), a.SkinColor);

            // Eyes
            _leftEye = MakePart("LeftEye", PrimitiveType.Sphere, _headRoot,
                new Vector3(-0.07f, 0.03f, 0.142f), new Vector3(0.045f, 0.052f, 0.03f), Quaternion.identity, CafePalette.BaseboardTrim);
            _rightEye = MakePart("RightEye", PrimitiveType.Sphere, _headRoot,
                new Vector3(0.07f, 0.03f, 0.142f), new Vector3(0.045f, 0.052f, 0.03f), Quaternion.identity, CafePalette.BaseboardTrim);

            // Hair crown & silhouette
            MakePart("HairCrown", PrimitiveType.Sphere, _headRoot,
                new Vector3(0f, 0.08f, -0.02f), new Vector3(0.34f, 0.25f, 0.33f), Quaternion.Euler(-8f, 0f, 0f), a.HairColor);
            MakePart("HairBack", PrimitiveType.Sphere, _headRoot,
                new Vector3(0f, 0.02f, -0.14f), new Vector3(0.22f, 0.20f, 0.14f), Quaternion.identity, a.HairColor);

            // Accessories (Actual3DAccessory — mimics with AppearanceMismatch visibly differ from ID!)
            bool hasGlasses = enc.Actual3DAccessory == PatronAccessory.Glasses || enc.Actual3DAccessory == PatronAccessory.GlassesAndScarf;
            bool hasScarf   = enc.Actual3DAccessory == PatronAccessory.AmberScarf || enc.Actual3DAccessory == PatronAccessory.GlassesAndScarf;
            bool hasBeanie  = enc.Actual3DAccessory == PatronAccessory.CobaltBeanie;

            if (hasGlasses)
            {
                MakePart("GlassesBridge", PrimitiveType.Cube, _headRoot,
                    new Vector3(0f, 0.035f, 0.165f), new Vector3(0.18f, 0.016f, 0.018f), Quaternion.identity, CafePalette.MachineBrass);
                MakePart("GlassesRimL", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(-0.07f, 0.032f, 0.162f), new Vector3(0.075f, 0.008f, 0.075f), Quaternion.Euler(90f, 0f, 0f), CafePalette.MachineBrass);
                MakePart("GlassesRimR", PrimitiveType.Cylinder, _headRoot,
                    new Vector3(0.07f, 0.032f, 0.162f), new Vector3(0.075f, 0.008f, 0.075f), Quaternion.Euler(90f, 0f, 0f), CafePalette.MachineBrass);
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
