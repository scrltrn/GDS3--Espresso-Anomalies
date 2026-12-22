// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Drives the café wall clock hour, minute, and mechanical 1-Hz second hands
    /// synchronized to the 18:00–06:00 night shift timeline.
    /// </summary>
    public class CafeWallClock : MonoBehaviour
    {
        [SerializeField] private Transform hourHandPivot;
        [SerializeField] private Transform minuteHandPivot;
        [SerializeField] private Transform secondHandPivot;

        public void Configure(Transform hourPivot, Transform minutePivot, Transform secondPivot)
        {
            hourHandPivot = hourPivot;
            minuteHandPivot = minutePivot;
            secondHandPivot = secondPivot;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f) return;

            float hours12 = 6f;
            float minutes = 0f;
            float seconds = Mathf.Floor(Time.unscaledTime % 60f);

            var gm = NightShiftGameManager.Instance;
            if (gm != null && gm.State == GameState.Playing)
            {
                float totalMinutes = gm.NormalizedShiftProgress * 720f;
                hours12 = (6f + totalMinutes / 60f) % 12f;
                minutes = totalMinutes % 60f;
                seconds = Mathf.Floor(Time.time % 60f);
            }

            if (hourHandPivot != null)
            {
                hourHandPivot.localRotation = Quaternion.Euler(0f, 0f, -(hours12 * 30f));
            }
            if (minuteHandPivot != null)
            {
                minuteHandPivot.localRotation = Quaternion.Euler(0f, 0f, -(minutes * 6f));
            }
            if (secondHandPivot != null)
            {
                secondHandPivot.localRotation = Quaternion.Euler(0f, 0f, -(seconds * 6f));
            }
        }
    }
}
