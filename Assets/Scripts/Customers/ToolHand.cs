using System.Collections;
using Tindahan.Data;
using Tindahan.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tindahan.Customers
{
    /// <summary>
    /// Berto's hands. While serving:
    ///   click a tool on the tray  -> he picks it up,
    ///   click again               -> he uses it on the customer (flashlight beam / handheld mirror),
    ///   right-click (or Esc)      -> he puts it back.
    /// Replaces the on-screen tool buttons for the flashlight and the mirror.
    /// </summary>
    public class ToolHand : MonoBehaviour
    {
        [SerializeField] private InspectionTools tools;
        [SerializeField] private CustomerSpawner spawner;
        [SerializeField] private PlayerModeController playerMode;
        [SerializeField] private CounterController counters;

        // Where a held tool sits, relative to the camera.
        private static readonly Vector3 HeldPosition = new Vector3(0.16f, -0.13f, 0.42f);

        private Camera cam;
        private ToolPickup[] pickups;
        private ToolPickup held;
        private GameObject tray;           // the row of tools; hidden while walking
        private int heldForId;             // instance id of the customer the held tool is for (0 = picked up with nobody there yet)
        private Light beam;             // the flashlight's spot light, only on while shining
        private bool busy;              // a use animation is running
        private bool wasServing = true;
        private Tindahan.Bestiary.BestiaryScreen bestiary;   // Lola Sari's diary screen
        private Tindahan.Register.CashRegisterUI register;   // the till screen: while it is open the tools are out of reach
        private float trayAspect;                            // the screen shape the tray was last fitted to
        private static readonly System.Collections.Generic.List<RaycastResult> uiHits = new System.Collections.Generic.List<RaycastResult>();

        /// <summary>True while the flashlight beam is on. Eye glow tells read this.</summary>
        public static bool BeamOn { get; private set; }

        private void Start()
        {
            cam = Camera.main;
            bestiary = Object.FindFirstObjectByType<Tindahan.Bestiary.BestiaryScreen>(FindObjectsInactive.Include);
            register = Object.FindFirstObjectByType<Tindahan.Register.CashRegisterUI>(FindObjectsInactive.Include);
            pickups = cam.GetComponentsInChildren<ToolPickup>(true);
            if (pickups.Length > 0) tray = pickups[0].transform.parent.gameObject;
            foreach (ToolPickup p in pickups)
            {
                p.HomePosition = p.transform.localPosition;
                p.HomeRotation = p.transform.localRotation;
                p.HomeScale = p.transform.localScale;
            }
        }

        private void OnDisable() { BeamOn = false; }

        private void Update()
        {
            FitTrayToScreen();
            bool serving = playerMode.Current == PlayerModeController.Mode.Serving;
            if (serving != wasServing)
            {
                wasServing = serving;
                if (!serving) PutBack();
                if (tray != null) tray.SetActive(serving);
            }
            // A tool is only held for one customer: put it back when the next one comes, a night ends, or the customer is gone.
            Customer now = spawner.Current;
            int nowId = now != null ? now.GetInstanceID() : 0;
            if (held != null && !busy)
            {
                if (heldForId == 0 && nowId != 0) heldForId = nowId;   // picked up before the customer arrived: it is for them
                else if (heldForId != 0 && (nowId != heldForId || now.State == CustomerState.Finished || now.State == CustomerState.Revealing))
                    PutBack();                                          // that customer is gone (or the visit is over)
            }
            if (bestiary != null && bestiary.IsOpen) return;   // reading the diary: tools are out of reach
            if (Tindahan.Game.Tutorial.IsOpen) return;         // a how-to popup is showing
            if (Tindahan.Game.NightGuide.IsOpen) return;       // the Night 1 walkthrough is explaining things
            if (register != null && register.IsOpen) return;   // typing on the till: those taps are not for the tools behind it
            if (!serving || busy || Time.timeScale <= 0f || Pointer.current == null) return;

            Mouse mouse = Mouse.current;
            bool rightClick = mouse != null && mouse.rightButton.wasPressedThisFrame;
            bool back = rightClick || (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
            if (back && held != null) { PutBack(); return; }

            if (!Pointer.current.press.wasPressedThisFrame) return;
            // A tap on a button (Walk, Shirt, Serve...) belongs to the button, not to a tool that happens to be behind it.
            if (IsOverButton(Pointer.current.position.ReadValue())) return;

            // Clicking a tool on the tray (while empty-handed) picks it up.
            ToolPickup target = PickupUnderPointer();
            if (held == null)
            {
                if (target == null) return;
                ToolPickup chosen = target;
                // The first time on Night 1, a short how-to appears first; the action then goes ahead after OK.
                if (Tindahan.Game.Tutorial.Intercept(TutorialId(chosen), () => Activate(chosen))) return;
                Activate(chosen);
                return;
            }
            if (target != null && target.Instant) { PutBack(); StartCoroutine(UseInstant(target)); return; }
            if (target != null && target == held) { PutBack(); return; }   // tap the held tool again to put it back (no right-click on phones)
            if (target != null && target != held) { PutBack(); Activate(target); return; }
            if (IsOverUi()) return;
            UseHeld();
        }

        private static string TutorialId(ToolPickup p)
        {
            if (p.IsDiary) return "diary";
            switch (p.Tool)
            {
                case DetectTool.Flashlight: return "flashlight";
                case DetectTool.Mirror: return "mirror";
                case DetectTool.Garlic: return "garlic";
                case DetectTool.Salt: return "salt";
                case DetectTool.MoneyCheck: return "money";
                case DetectTool.Shadow: return "shadow";
                default: return "";
            }
        }

        // What clicking an item does: open the diary, use a one-click item, or pick the tool up.
        private void Activate(ToolPickup p)
        {
            if (p.IsDiary) { if (bestiary != null) bestiary.Open(); }   // the game keeps running behind it
            else if (p.Instant) StartCoroutine(UseInstant(p));
            else if (!Tindahan.Game.RestockPrompt.TryOffer(p.Tool)) PickUp(p);   // run out: offer to buy more
        }

        // ---------- picking up / putting back ----------

        private ToolPickup PickupUnderPointer()
        {
            Ray ray = cam.ScreenPointToRay(Pointer.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 3f)) return null;
            return hit.collider.GetComponentInParent<ToolPickup>();
        }

        // True when a working UI button is under this screen position. Asks the UI directly instead of
        // IsPointerOverGameObject, which can be one frame behind for a touch that has only just started.
        private static bool IsOverButton(Vector2 screenPosition)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, uiHits);
            foreach (RaycastResult hit in uiHits)
            {
                Selectable ui = hit.gameObject.GetComponentInParent<Selectable>();
                if (ui != null && ui.IsInteractable()) return true;
            }
            return false;
        }

        // The tray was laid out for a wide 16:9 screen. On a squarer screen (most tablets) the same camera-side
        // distances reach further across the picture and would slide under the Walk and Shirt buttons.
        // So on narrower screens the tray is shrunk toward the middle: its tools stay at the same
        // fraction of the screen width, and keep their row height.
        private const float TrayDesignAspect = 16f / 9f;
        private const float TrayRowY = -0.25f;   // keep in step with StoreProps.BuildTray

        private void FitTrayToScreen()
        {
            if (tray == null) return;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (Mathf.Approximately(aspect, trayAspect)) return;
            trayAspect = aspect;
            float k = Mathf.Min(1f, aspect / TrayDesignAspect);
            tray.transform.localScale = new Vector3(k, k, 1f);
            tray.transform.localPosition = new Vector3(0f, TrayRowY * (1f - k), 0f);
        }

        private static bool IsOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }

        private void PickUp(ToolPickup p)
        {
            held = p;
            heldForId = spawner.Current != null ? spawner.Current.GetInstanceID() : 0;
            StartCoroutine(Move(p.transform, HeldPosition, HeldRotation(p), p.HomeScale * 2f, 0.15f));   // bigger in hand
        }

        private void PutBack()
        {
            if (held == null) return;
            StopAllCoroutines();
            busy = false;
            BeamOn = false;
            if (beam != null) beam.enabled = false;
            ToolPickup p = held;
            held = null;
            StartCoroutine(Move(p.transform, p.HomePosition, p.HomeRotation, p.HomeScale, 0.15f));
        }

        // Flashlight: lens points away from Berto. Mirror: tilted up so its face is toward him.
        private static Quaternion HeldRotation(ToolPickup p)
        {
            return p.Tool == DetectTool.Mirror ? Quaternion.Euler(-60f, 0f, 0f) : Quaternion.Euler(0f, 0f, 0f);   // others point forward
        }

        private static IEnumerator Move(Transform t, Vector3 pos, Quaternion rot, Vector3 scale, float time)
        {
            Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation; Vector3 s0 = t.localScale;
            for (float x = 0f; x < time; x += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, x / time);
                t.localPosition = Vector3.Lerp(p0, pos, k);
                t.localRotation = Quaternion.Slerp(r0, rot, k);
                t.localScale = Vector3.Lerp(s0, scale, k);
                yield return null;
            }
            t.localPosition = pos; t.localRotation = rot; t.localScale = scale;
        }

        // After a use the tool goes back to its place on its own (no right-click needed).
        private IEnumerator ReturnHome()
        {
            ToolPickup p = held;
            held = null;
            yield return Move(p.transform, p.HomePosition, p.HomeRotation, p.HomeScale, 0.2f);
            busy = false;
        }

        // ---------- using ----------

        private void UseHeld()
        {
            Customer c = spawner.Current;
            if (c == null || c.State != CustomerState.Waiting) return;
            if (held.Tool == DetectTool.Flashlight && !tools.CanUse(DetectTool.Flashlight))
            {
                // Flat battery: the switch clicks, no light comes, and the flashlight goes back.
                Tindahan.Game.GameSounds.Instance?.PlayFlashlightClick();
                tools.UseFlashlight();   // reports "empty"; the customer loses no patience
                PutBack();
                return;
            }
            if (held.Tool == DetectTool.Flashlight) StartCoroutine(ShineFlashlight(c));
            else if (held.Tool == DetectTool.Mirror) StartCoroutine(UseMirror(c));
            else StartCoroutine(Reach(c));
        }

        // Garlic, salt and the money check: hold it out toward the customer, use it, bring it back.
        private IEnumerator Reach(Customer c)
        {
            busy = true;
            Transform t = held.transform;
            DetectTool tool = held.Tool;
            Vector3 toward = new Vector3(0.05f, -0.05f, 0.75f);   // out toward the grille
            yield return Move(t, toward, t.localRotation, t.localScale, 0.2f);

            if (tool == DetectTool.Salt) Tindahan.Game.GameSounds.Instance?.PlaySaltShake();
            // Salt is shaken, the others are held still for a moment.
            for (float x = 0f; x < 0.5f; x += Time.deltaTime)
            {
                if (tool == DetectTool.Salt)
                    t.localRotation = Quaternion.Euler(Mathf.Sin(x * 40f) * 25f + 60f, 0f, 0f);
                yield return null;
            }
            tools.Use(tool);
            yield return new WaitForSeconds(0.3f);
            yield return ReturnHome();   // used: the tool goes back on the shelf by itself
        }

        // One-click items: the bulb cord (flicker the light to check shadows) and the shirt (turn it inside out).
        private IEnumerator UseInstant(ToolPickup p)
        {
            Customer c = spawner.Current;
            if (c == null || c.State != CustomerState.Waiting) yield break;
            busy = true;
            Transform t = p.transform;

            if (p.IsShirt)
            {
                // The shirt flips over (a full turn), then counts as worn inside out.
                Quaternion r0 = t.localRotation;
                for (float x = 0f; x < 0.6f; x += Time.deltaTime)
                {
                    t.localRotation = r0 * Quaternion.Euler(0f, 0f, 360f * x / 0.6f);
                    yield return null;
                }
                t.localRotation = r0;
                counters.UseInsideOutShirt();
            }
            else
            {
                // Pull the cord: it dips, the lights flicker, and the shadows show.
                Vector3 home = t.localPosition;
                t.localPosition = home + Vector3.down * 0.04f;
                Light[] lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                var original = new float[lights.Length];
                for (int i = 0; i < lights.Length; i++) original[i] = lights[i].intensity;
                tools.UseShadow();
                for (float x = 0f; x < 0.9f; x += Time.deltaTime)
                {
                    bool off = Random.value < 0.4f;
                    for (int i = 0; i < lights.Length; i++)
                        if (lights[i] != null && lights[i] != beam) lights[i].intensity = off ? original[i] * 0.1f : original[i];
                    yield return null;
                }
                for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = original[i];
                t.localPosition = home;
            }
            busy = false;
        }

        // The beam: aim at the customer's face, light them up, show the tell, switch off.
        private IEnumerator ShineFlashlight(Customer c)
        {
            busy = true;
            Transform flash = held.transform;
            if (beam == null)
            {
                beam = new GameObject("FlashlightBeam").AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.spotAngle = 38f; beam.innerSpotAngle = 20f;
                beam.range = 7f; beam.intensity = 14f;
                beam.color = new Color(1f, 0.96f, 0.82f);
                beam.shadows = LightShadows.None;
                beam.transform.SetParent(flash, false);
            }
            beam.transform.SetParent(flash, false);
            beam.transform.localPosition = new Vector3(0f, 0f, 0.1f);
            beam.transform.localRotation = Quaternion.identity;

            // Aim the flashlight at the customer's head.
            Vector3 head = c.HeadPosition();
            Quaternion aim = Quaternion.Inverse(cam.transform.rotation) * Quaternion.LookRotation(head - flash.position);
            yield return Move(flash, new Vector3(0.12f, -0.12f, 0.4f), aim, flash.localScale, 0.12f);

            BeamOn = true;
            beam.enabled = true;
            Tindahan.Game.GameSounds.Instance?.PlayFlashlightClick();
            tools.UseFlashlight();      // a monster's tell fires here: glowing eyes, the lunge
            yield return new WaitForSeconds(1.3f);
            BeamOn = false;
            beam.enabled = false;
            Tindahan.Game.GameSounds.Instance?.PlayFlashlightClick();

            yield return ReturnHome();   // used: the tool goes back on the shelf by itself
        }

        // The mirror: turn around, look at the customer in the glass, turn back.
        private IEnumerator UseMirror(Customer c)
        {
            busy = true;
            Transform body = playerMode.PlayerBody;
            Quaternion start = body.rotation;
            Quaternion turned = start * Quaternion.Euler(0f, 180f, 0f);

            // The reflection camera sees what Berto sees now, from his eyes toward the customer.
            var rt = new RenderTexture(512, 512, 16);
            var camGO = new GameObject("MirrorCamera");
            Camera mc = camGO.AddComponent<Camera>();
            mc.CopyFrom(cam);
            mc.enabled = false;
            mc.targetTexture = rt;
            mc.fieldOfView = 32f;
            mc.transform.SetPositionAndRotation(cam.transform.position,
                Quaternion.LookRotation(c.HeadPosition() - cam.transform.position));

            GameObject ui = BuildMirrorUi(rt, out CanvasGroup group);

            // Raise the mirror, then turn around.
            StartCoroutine(Move(held.transform, new Vector3(0.0f, -0.12f, 0.35f), Quaternion.Euler(-80f, 0f, 0f), held.transform.localScale, 0.3f));
            yield return Turn(body, start, turned, 0.6f);

            tools.UseMirror();   // pays the patience, runs the tell logic
            Renderer[] renderers = c.GetComponentsInChildren<Renderer>();
            for (float x = 0f; x < 2.2f; x += Time.deltaTime)
            {
                group.alpha = Mathf.Clamp01(x / 0.3f) * Mathf.Clamp01((2.2f - x) / 0.3f);
                // No reflection: the customer is left out of the picture (a real mirror cannot show it).
                bool hide = !c.ReflectionVisible;
                if (hide) foreach (Renderer r in renderers) if (r != null) r.enabled = false;
                mc.Render();
                if (hide) foreach (Renderer r in renderers) if (r != null) r.enabled = true;
                yield return null;
            }

            Destroy(ui);
            Destroy(camGO);
            rt.Release();
            yield return Turn(body, turned, start, 0.6f);
            yield return ReturnHome();   // used: the tool goes back on the shelf by itself
        }

        private static IEnumerator Turn(Transform body, Quaternion from, Quaternion to, float time)
        {
            for (float x = 0f; x < time; x += Time.deltaTime)
            {
                body.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, x / time));
                yield return null;
            }
            body.rotation = to;
        }

        // A round-ish dark frame with the flipped reflection inside, in the middle of the screen.
        private static GameObject BuildMirrorUi(RenderTexture rt, out CanvasGroup group)
        {
            var go = new GameObject("MirrorView", typeof(Canvas), typeof(CanvasGroup));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            group = go.GetComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false;

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(go.transform, false);
            var fr = (RectTransform)frame.transform;
            fr.anchorMin = fr.anchorMax = new Vector2(0.5f, 0.55f);
            fr.sizeDelta = new Vector2(760f, 760f);
            frame.GetComponent<Image>().color = new Color(0.25f, 0.16f, 0.08f, 0.95f);   // wood-brown rim

            var glass = new GameObject("Glass", typeof(RectTransform), typeof(RawImage));
            glass.transform.SetParent(frame.transform, false);
            var gr = (RectTransform)glass.transform;
            gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one;
            gr.offsetMin = new Vector2(28f, 28f); gr.offsetMax = new Vector2(-28f, -28f);
            var raw = glass.GetComponent<RawImage>();
            raw.texture = rt;
            raw.uvRect = new Rect(1f, 0f, -1f, 1f);   // a mirror flips left and right
            raw.color = new Color(0.85f, 0.95f, 0.95f);
            raw.raycastTarget = false;
            return go;
        }
    }
}
