// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Spawns occasional retro sedans passing outside the rainy café front window
    /// on staggered near (left-to-right) and far (right-to-left) street lanes.
    /// </summary>
    public class PassingTrafficController : MonoBehaviour
    {
        private const float LeftEdgeX = -14.5f;
        private const float RightEdgeX = 16.5f;

        private static readonly Color[] NocturnalBodyPalette =
        {
            CafePalette.Hex("#1E2B3E"), // Midnight navy
            CafePalette.Hex("#4D2026"), // Dark burgundy
            CafePalette.Hex("#2B3B2E"), // Weathered olive
            CafePalette.Hex("#2A2E36"), // Charcoal slate
            CafePalette.Hex("#6A5128"), // Faded amber taxi
        };

        [SerializeField] private Transform nearCarRoot;
        [SerializeField] private Transform farCarRoot;
        [SerializeField] private MeshRenderer[] nearBodyRenderers;
        [SerializeField] private MeshRenderer[] farBodyRenderers;
        [SerializeField] private float minIntervalSeconds = 7.5f;
        [SerializeField] private float maxIntervalSeconds = 18.0f;
        [SerializeField] private float minSpeed = 6.8f;
        [SerializeField] private float maxSpeed = 11.2f;

        private sealed class LaneState
        {
            public Transform Root;
            public MeshRenderer[] Bodies;
            public float StartX;
            public float EndX;
            public float Direction;
            public float BaseY;
            public float Z;
            public float NextTimer;
            public float Speed;
            public bool Active;
        }

        private LaneState[] _lanes;

        public void Configure(
            Transform nearCar,
            MeshRenderer[] nearBodies,
            Transform farCar,
            MeshRenderer[] farBodies)
        {
            nearCarRoot = nearCar;
            nearBodyRenderers = nearBodies;
            farCarRoot = farCar;
            farBodyRenderers = farBodies;
            InitLanes();
        }

        private void Awake()
        {
            InitLanes();
        }

        private void InitLanes()
        {
            _lanes = new[]
            {
                BuildLane(nearCarRoot, nearBodyRenderers, LeftEdgeX, RightEdgeX, 1f, 3.5f),
                BuildLane(farCarRoot, farBodyRenderers, RightEdgeX, LeftEdgeX, -1f, 9.5f),
            };
        }

        private static LaneState BuildLane(
            Transform root,
            MeshRenderer[] bodies,
            float startX,
            float endX,
            float direction,
            float initialDelay)
        {
            float baseY = root != null ? root.position.y : -0.07f;
            float laneZ = root != null ? root.position.z : 7.25f;
            if (root != null)
            {
                root.gameObject.SetActive(false);
            }

            return new LaneState
            {
                Root = root,
                Bodies = bodies,
                StartX = startX,
                EndX = endX,
                Direction = direction,
                BaseY = baseY,
                Z = laneZ,
                NextTimer = initialDelay,
                Speed = 8.5f,
                Active = false,
            };
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || _lanes == null) return;

            float dt = Time.deltaTime;
            for (int i = 0; i < _lanes.Length; i++)
            {
                UpdateLane(_lanes[i], dt, i * 1.7f);
            }
        }

        private void UpdateLane(LaneState lane, float dt, float bobPhaseOffset)
        {
            if (lane.Root == null) return;

            if (!lane.Active)
            {
                lane.NextTimer -= dt;
                if (lane.NextTimer <= 0f)
                {
                    StartLanePass(lane, lane.StartX);
                }
                return;
            }

            Vector3 pos = lane.Root.position;
            pos.x += lane.Direction * lane.Speed * dt;
            pos.y = lane.BaseY + Mathf.Sin(Time.time * 18f + bobPhaseOffset) * 0.008f;
            pos.z = lane.Z;
            lane.Root.position = pos;

            bool finished = lane.Direction > 0f ? pos.x >= lane.EndX : pos.x <= lane.EndX;
            if (finished)
            {
                lane.Active = false;
                lane.Root.gameObject.SetActive(false);
                lane.NextTimer = Random.Range(minIntervalSeconds, maxIntervalSeconds);
            }
        }

        private void StartLanePass(LaneState lane, float startX)
        {
            if (lane.Root == null) return;

            lane.Active = true;
            lane.Speed = Random.Range(minSpeed, maxSpeed);
            lane.Root.position = new Vector3(startX, lane.BaseY, lane.Z);
            ApplyRandomBodyColor(lane.Bodies);
            lane.Root.gameObject.SetActive(true);
        }

        private static void ApplyRandomBodyColor(MeshRenderer[] bodies)
        {
            if (bodies == null || bodies.Length == 0) return;

            Color c = NocturnalBodyPalette[Random.Range(0, NocturnalBodyPalette.Length)];
            Material mat = CafePalette.GetToonMaterial(c);
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] != null)
                {
                    bodies[i].sharedMaterial = mat;
                }
            }
        }

        /// <summary>
        /// Immediately activates a car in the chosen lane at the specified X position.
        /// </summary>
        public void TriggerImmediatePass(int laneIndex = 0, float startX = 0f)
        {
            if (_lanes == null) InitLanes();
            if (laneIndex < 0 || laneIndex >= _lanes.Length) return;

            StartLanePass(_lanes[laneIndex], startX);
        }
    }
}
