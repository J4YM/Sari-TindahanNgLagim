using System.Collections;
using TMPro;
using Tindahan.Customers;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tindahan.Player
{
    /// <summary>
    /// Berto is either WALKING around the store or SERVING at the counter (the grille window).
    ///   Walking: free first-person movement, mouse cursor hidden, the serving HUD is hidden.
    ///   Serving: he stands at the counter facing the window, cursor free, tool / Serve / Wala po buttons shown.
    /// Interact (E on PC, the round button on phones) switches between them. He can only start serving
    /// when he is close to the counter, and cannot walk off in the middle of a sale.
    /// </summary>
    public class PlayerModeController : MonoBehaviour
    {
        public enum Mode { Walking, Serving }

        [SerializeField] private InputActionAsset actions;
        [SerializeField] private FirstPersonController player;
        [SerializeField, Tooltip("Where Berto stands to serve. Its forward faces the window.")]
        private Transform counterSpot;
        [SerializeField, Tooltip("Camera tilt while serving, degrees down.")] private float counterPitch = 2f;
        [SerializeField, Tooltip("How close (meters) he must be to the counter spot to start serving.")]
        private float reach = 1.4f;

        [Header("UI")]
        [SerializeField, Tooltip("The tool / Serve / Wala po HUD. Only shown while serving.")]
        private CanvasGroup servingHud;
        [SerializeField, Tooltip("Joystick and look area. Only on touch screens, only while walking.")]
        private GameObject touchControls;
        [SerializeField] private TMP_Text promptText;
        [SerializeField, Tooltip("Centre dot, only while walking.")] private GameObject crosshair;
        [SerializeField] private TMP_Text modeButtonLabel;
        [SerializeField, Tooltip("The cash register panel. While it is open he cannot walk away.")]
        private GameObject registerPanel;

        [Header("Game")]
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private DecisionController decisions;

        /// <summary>The player object (turns around for the mirror).</summary>
        public Transform PlayerBody => player.transform;

        public Mode Current { get; private set; } = Mode.Serving;

        private InputAction interact;
        private bool moving;   // true during the short glide to / from the counter

        private static bool IsTouch => TouchMode.IsTouch;   // what the player used last (touch or keyboard)

        private void Awake()
        {
            interact = actions.FindActionMap("Player", true).FindAction("Interact", true);
        }

        private void OnEnable()
        {
            actions.FindActionMap("Player", true).Enable();   // Interact must work even while serving
            if (spawner != null) spawner.NightFinished += ForceServing;
            if (decisions != null) decisions.GameOver += ForceServing;
        }

        private void OnDisable()
        {
            if (spawner != null) spawner.NightFinished -= ForceServing;
            if (decisions != null) decisions.GameOver -= ForceServing;
        }

        private void Start()
        {
            // A night starts at the counter, so the opening and the first customer work as before.
            SnapToCounter();
            Apply(Mode.Serving);
        }

        private void Update()
        {
            bool boxOpen = Tindahan.Game.SecretCashbox.IsBusy;
            if (Current == Mode.Walking) player.enabled = !boxOpen && CanWalk;   // he stands still while using the cashbox
            if (Time.timeScale > 0f && !boxOpen && !Tindahan.Game.NightGuide.BlocksInteract && interact.WasPressedThisFrame()) Toggle();
            if (touchControls != null) touchControls.SetActive(Current == Mode.Walking && IsTouch);   // follows the input in use
            UpdateCursor();
            UpdatePrompt();
        }

        /// <summary>The on-screen button (phones) and the E key both land here.</summary>
        public void Toggle()
        {
            if (moving || ScareEffects.IsPlaying || Tindahan.Game.SecretCashbox.IsBusy) return;

            if (Current == Mode.Serving)
            {
                if (registerPanel != null && registerPanel.activeSelf) return;   // finish the sale first
                Apply(Mode.Walking);
            }
            else if (LookingAtCashbox())
            {
                Tindahan.Game.SecretCashbox.Instance.Open();
            }
            else if (IsNearCounter())
            {
                StartCoroutine(GlideToCounter());
            }
        }

        /// <summary>
        /// Puts Berto out in the store, a few steps from the counter and free to walk. Used by the first
        /// walkthrough, so the player learns to go to the counter.
        /// </summary>
        public void StartWalkingAway()
        {
            StopAllCoroutines();
            moving = false;
            Vector3 position = counterSpot.position + new Vector3(-1.7f, 0f, -1.3f);
            Quaternion facing = Quaternion.LookRotation(new Vector3(1f, 0f, 0.7f));   // looking toward the window
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(position, facing);
            body.enabled = true;
            player.Pitch = counterPitch;
            player.CameraPivot.localRotation = Quaternion.Euler(counterPitch, 0f, 0f);
            Apply(Mode.Walking);
        }

        private static bool CanWalk => !Tindahan.Game.NightGuide.IsOpen || Tindahan.Game.NightGuide.FreeWalk;   // first step only

        private bool LookingAtCashbox() =>
            Tindahan.Game.SecretCashbox.Instance != null && Tindahan.Game.SecretCashbox.Instance.CanReach(player.CameraPivot);

        private bool IsNearCounter()
        {
            Vector3 d = player.transform.position - counterSpot.position;
            d.y = 0f;
            return d.magnitude <= reach;
        }

        // Night over or game over: the result screens need the cursor, so go back to the counter at once.
        private void ForceServing()
        {
            if (Tindahan.Game.SecretCashbox.Instance != null) Tindahan.Game.SecretCashbox.Instance.Close();
            StopAllCoroutines();
            moving = false;
            SnapToCounter();
            Apply(Mode.Serving);
        }

        private IEnumerator GlideToCounter()
        {
            moving = true;
            player.enabled = false;
            Transform t = player.transform;
            Vector3 startPos = t.position;
            Quaternion startRot = t.rotation;
            float startPitch = player.Pitch;
            Quaternion endRot = Quaternion.Euler(0f, counterSpot.eulerAngles.y, 0f);

            const float duration = 0.35f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, time / duration);
                t.SetPositionAndRotation(Vector3.Lerp(startPos, counterSpot.position, k), Quaternion.Slerp(startRot, endRot, k));
                player.Pitch = Mathf.Lerp(startPitch, counterPitch, k);
                player.CameraPivot.localRotation = Quaternion.Euler(player.Pitch, 0f, 0f);
                yield return null;
            }
            SnapToCounter();
            moving = false;
            Apply(Mode.Serving);
        }

        private void SnapToCounter()
        {
            // The CharacterController would undo a direct move, so switch it off for a moment.
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.SetPositionAndRotation(counterSpot.position, Quaternion.Euler(0f, counterSpot.eulerAngles.y, 0f));
            body.enabled = true;
            player.Pitch = counterPitch;
            player.CameraPivot.localRotation = Quaternion.Euler(counterPitch, 0f, 0f);
        }

        private void Apply(Mode mode)
        {
            Current = mode;
            bool serving = mode == Mode.Serving;
            player.enabled = !serving && CanWalk;

            servingHud.alpha = serving ? 1f : 0f;
            servingHud.interactable = serving;
            servingHud.blocksRaycasts = serving;

            if (touchControls != null) touchControls.SetActive(!serving && IsTouch);
            if (crosshair != null) crosshair.SetActive(!serving);
            if (modeButtonLabel != null)
                modeButtonLabel.text = UiText.Get(serving ? K.PlayerWalk : K.PlayerServe);
        }

        private void UpdateCursor()
        {
            // Lock the mouse only while walking on PC, and never while the game is paused.
            bool lockIt = Current == Mode.Walking && !Tindahan.Game.SecretCashbox.IsBusy && !IsTouch && Time.timeScale > 0f && (!Tindahan.Game.NightGuide.IsOpen || Tindahan.Game.NightGuide.FreeWalk);
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }

        private static string OpenWord => UiText.CurrentLanguage == UiText.Filipino ? "Buksan" : "Open";

        private void UpdatePrompt()
        {
            if (promptText == null) return;
            string text = "";
            if (Current == Mode.Walking)
            {
                bool customerWaiting = spawner != null && spawner.Current != null
                                       && spawner.Current.State == CustomerState.Waiting;
                bool atBox = LookingAtCashbox();
                if (modeButtonLabel != null)   // the round button on phones says what it will do
                    modeButtonLabel.text = atBox ? OpenWord : UiText.Get(K.PlayerServe);
                if (atBox)
                    text = IsTouch ? OpenWord : "[E] " + OpenWord;
                else if (IsNearCounter())
                    text = IsTouch ? UiText.Get(K.PlayerServe) : "[E] " + UiText.Get(K.PlayerServe);
                else if (customerWaiting)
                    text = UiText.Get(K.PlayerCustomerWaiting);
            }
            if (promptText.text != text) promptText.text = text;
        }
    }
}
