using UnityEngine;
using UnityEngine.InputSystem;

namespace Tindahan.Player
{
    /// <summary>
    /// Berto walking around inside the store, in first person.
    /// Reads the "Player" action map of InputSystem_Actions:
    ///   Move   = WASD / arrows / gamepad left stick / on-screen stick (touch)
    ///   Look   = mouse / gamepad right stick. On touch, TouchLookArea supplies the look instead.
    ///   Sprint = Shift
    /// The CharacterController keeps him inside the walls and behind the counter.
    /// PlayerModeController turns this off while he is serving at the counter.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField, Tooltip("The camera, a child of this object at eye height.")]
        private Transform cameraPivot;

        [Header("Movement (meters per second)")]
        [SerializeField] private float walkSpeed = 1.8f;    // a small store: slow, careful steps
        [SerializeField] private float sprintSpeed = 3f;
        [SerializeField] private float gravity = -15f;

        [Header("Looking")]
        [SerializeField, Tooltip("Degrees per pixel of mouse movement.")] private float mouseSensitivity = 0.12f;
        [SerializeField, Tooltip("Degrees per second at full stick.")] private float stickSensitivity = 150f;
        [SerializeField, Tooltip("Degrees per pixel of finger drag.")] private float touchSensitivity = 0.15f;
        [SerializeField] private float minPitch = -70f, maxPitch = 75f;

        private CharacterController body;
        private InputAction move, look, sprint;
        private float pitch;          // up/down, on the camera
        private float verticalSpeed;  // falling

        /// <summary>Up/down angle of the camera in degrees (positive = looking down).</summary>
        public float Pitch { get => pitch; set => pitch = Mathf.Clamp(value, minPitch, maxPitch); }
        public Transform CameraPivot => cameraPivot;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            InputActionMap map = actions.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            sprint = map.FindAction("Sprint", true);
        }

        private void OnEnable() => actions.FindActionMap("Player", true).Enable();

        private void Update()
        {
            // The jumpscare moves the camera by itself; do not fight it.
            if (Customers.ScareEffects.IsPlaying) return;

            Look();
            Walk();
        }

        private void Look()
        {
            Vector2 delta = Vector2.zero;
            InputControl source = look.activeControl;
            Vector2 value = look.ReadValue<Vector2>();

            if (source != null && source.device is Gamepad)
                delta = value * (stickSensitivity * Time.deltaTime);
            else if (source != null && source.device is Mouse && Cursor.lockState == CursorLockMode.Locked)
                delta = value * mouseSensitivity;
            // A finger on the screen also moves the Pointer, so touch is ignored here:
            // only drags on the TouchLookArea turn the camera (not drags on the joystick or buttons).

            delta += TouchLookArea.ConsumeDelta() * touchSensitivity;

            transform.Rotate(0f, delta.x, 0f);       // turn the body left/right
            Pitch = pitch - delta.y;                  // tilt the camera up/down
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Walk()
        {
            Vector2 input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            float speed = sprint.IsPressed() ? sprintSpeed : walkSpeed;
            Vector3 velocity = (transform.right * input.x + transform.forward * input.y) * speed;

            // Simple gravity so he stays on the floor.
            verticalSpeed = body.isGrounded ? -1f : verticalSpeed + gravity * Time.deltaTime;
            velocity.y = verticalSpeed;

            body.Move(velocity * Time.deltaTime);
        }
    }
}
