using Tindahan.Data;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// Marks a 3D tool (flashlight, mirror...) that Berto can pick up. It rests on the little tray at the
    /// edge of his view; ToolHand does the clicking, holding and using. This script only stores which tool it is.
    /// </summary>
    public class ToolPickup : MonoBehaviour
    {
        [SerializeField] private DetectTool tool = DetectTool.Flashlight;

        [SerializeField, Tooltip("Used with one click, no holding (the bulb cord, the shirt).")]
        private bool instant;
        [SerializeField, Tooltip("This is the inside-out shirt (a counter, not a detection tool).")]
        private bool isShirt;

        [SerializeField, Tooltip("This is Lola Sari's diary: clicking it opens the bestiary.")]
        private bool isDiary;

        public bool IsDiary => isDiary;
        public DetectTool Tool => tool;
        public bool Instant => instant;
        public bool IsShirt => isShirt;

        /// <summary>Where it rests (camera-local), remembered so it can be put back.</summary>
        public Vector3 HomePosition { get; set; }
        public Quaternion HomeRotation { get; set; }
        public Vector3 HomeScale { get; set; }
    }
}
