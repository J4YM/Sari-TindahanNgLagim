using UnityEngine;
using UnityEngine.EventSystems;

namespace Tindahan.Player
{
    /// <summary>
    /// An invisible UI area (the right side of the screen on phones). Dragging a finger on it turns
    /// the camera. Because it is a UI element, drags on the joystick or buttons never reach it.
    /// </summary>
    public class TouchLookArea : MonoBehaviour, IDragHandler
    {
        private static Vector2 pending;

        public void OnDrag(PointerEventData eventData) => pending += eventData.delta;

        /// <summary>The finger movement since the last call, in pixels. FirstPersonController reads it once per frame.</summary>
        public static Vector2 ConsumeDelta()
        {
            Vector2 d = pending;
            pending = Vector2.zero;
            return d;
        }
    }
}
