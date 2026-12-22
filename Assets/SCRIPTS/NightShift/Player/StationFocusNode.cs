// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using UnityEngine;

namespace NightShift.Player
{
    public class StationFocusNode : MonoBehaviour
    {
        public string StationName = "Station";
        public Transform CameraAnchor;
        [TextArea] public string HintText = "Use E / Click to interact";
    }
}
