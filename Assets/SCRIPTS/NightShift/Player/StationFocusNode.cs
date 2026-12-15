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
