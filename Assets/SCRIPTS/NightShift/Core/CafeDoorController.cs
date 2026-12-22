// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using NightShift.Patrons;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Smoothly swings the café entrance door inward and rings/rocks the brass shop bell
    /// whenever an entering or leaving patron passes through the doorway threshold.
    /// </summary>
    public class CafeDoorController : MonoBehaviour
    {
        [SerializeField] private Transform doorHinge;
        [SerializeField] private Transform shopBell;
        [SerializeField] private Vector3 doorwayCenter = new Vector3(-2.15f, 0f, 4.70f);
        [SerializeField] private float openAngleY = 82f;
        [SerializeField] private float openSpeed = 4.5f;
        [SerializeField] private float closeSpeed = 2.4f;
        [SerializeField] private float triggerDistance = 1.65f;

        private float _currentAngle;
        private float _manualHoldTimer;
        private float _bellSwingTimer;
        private bool _wasOpening;

        public float CurrentAngleY => _currentAngle;

        public void Configure(Transform hinge, Transform bell, Vector3 center)
        {
            doorHinge = hinge;
            shopBell = bell;
            doorwayCenter = center;
        }

        public void TriggerOpen(float holdSeconds = 1.2f)
        {
            _manualHoldTimer = Mathf.Max(_manualHoldTimer, holdSeconds);
        }

        private void Update()
        {
            if (doorHinge == null || Time.timeScale <= 0f) return;

            float dt = Time.deltaTime;
            if (_manualHoldTimer > 0f)
            {
                _manualHoldTimer -= dt;
            }

            bool patronNearDoor = false;
            var gm = NightShiftGameManager.Instance;
            if (gm != null && gm.ActivePatron != null)
            {
                PatronController patron = gm.ActivePatron;
                if (patron.Stage == PatronStage.Entering || patron.Stage == PatronStage.Leaving)
                {
                    Vector3 a = patron.transform.position;
                    a.y = 0f;
                    Vector3 b = doorwayCenter;
                    b.y = 0f;
                    patronNearDoor = Vector3.Distance(a, b) <= triggerDistance;
                }
            }

            bool shouldOpen = patronNearDoor || _manualHoldTimer > 0f;
            if (shouldOpen && !_wasOpening)
            {
                _bellSwingTimer = 1.4f;
            }
            _wasOpening = shouldOpen;

            float targetAngle = shouldOpen ? openAngleY : 0f;
            float rate = shouldOpen ? openSpeed : closeSpeed;
            _currentAngle = Mathf.Lerp(_currentAngle, targetAngle, 1f - Mathf.Exp(-rate * dt));
            if (Mathf.Abs(_currentAngle - targetAngle) < 0.05f)
            {
                _currentAngle = targetAngle;
            }
            doorHinge.localRotation = Quaternion.Euler(0f, _currentAngle, 0f);

            if (shopBell != null)
            {
                if (_bellSwingTimer > 0f)
                {
                    _bellSwingTimer = Mathf.Max(0f, _bellSwingTimer - dt);
                    float rock = Mathf.Sin((1.4f - _bellSwingTimer) * 18f) * 16f * (_bellSwingTimer / 1.4f);
                    shopBell.localRotation = Quaternion.Euler(rock, 0f, 0f);
                }
                else
                {
                    shopBell.localRotation = Quaternion.identity;
                }
            }
        }
    }
}
