using System.Collections;
using TMPro;
using Tindahan.Customers;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The film after the final night. There are two endings, and the hearts left decide which one plays.
    /// With a missing heart: the camera slowly pulls away from the empty tindahan, one line, then the credits.
    /// With full hearts, the secret ending (the plot twist). Everything is built in code when it starts:
    ///   1. The screen fades in on Berto, seen from the front (third person). The camera slowly pulls back.
    ///   2. In the last seconds he changes: a flash, and the Bakunawa rises where he stood.
    ///   3. Hard cut to black and a thunderclap.
    ///   4. A line at the bottom of the screen (Lola Sari's voice, typed letter by letter).
    ///   5. Black again, then the credits roll.
    ///   6. Back to the main menu, where Endless Night is now unlocked.
    /// The 3D scene lives on a hidden stage far below the store and is drawn into a picture that covers the
    /// screen, so the night's HUD never shows through. All timings are constants at the top: easy to tune.
    /// </summary>
    public class EndingCinematic : MonoBehaviour
    {
        [SerializeField, Tooltip("Berto's model (the first part of the film).")] private GameObject bertoModel;
        [SerializeField, Tooltip("The Bakunawa, which he turns into.")] private GameObject bakunawaModel;

        // ---- timings, in seconds ----
        private const float FadeInSeconds = 3f;      // black to the picture
        private const float PullBackSeconds = 15f;   // how long the camera takes to zoom out, up to the change
        private const float LoomSeconds = 2.8f;      // the Bakunawa towering, after the first flash
        private const float TrappedSeconds = 3.6f;   // Berto trapped in the tindahan, after the second flash
        private const float BlackBeforeLine = 2.2f;  // black and silence after the thunder
        private const float LineLettersPerSecond = 16f;   // slower than the night's narration: heavier
        private const float LineHoldSeconds = 4.5f;
        private const float BlackBeforeCredits = 2f;
        private const float CreditsScrollSpeed = 70f;     // reference pixels per second

        // The other ending (a heart is missing): one long, slow pull away from the empty store.
        private const float ZoomOutSeconds = 20f;    // the whole camera move
        private const float ZoomOutLineAt = 5f;      // when the words start, while the camera is still moving
        private const float ZoomOutFadeOut = 2.5f;   // to black at the end of the move
        private const float ZoomOutBrightness = 0.75f;   // dimmed so the words stay easy to read
        // In the store's own space: the grille window is at z 0.65, the road is toward +z.
        private static readonly Vector3 ZoomFrom = new Vector3(0f, 1.7f, 2.2f), ZoomTo = new Vector3(0f, 2.9f, 8.8f);
        private static readonly Vector3 ZoomLookFrom = new Vector3(0f, 1.4f, -1f), ZoomLookTo = new Vector3(0f, 1.7f, 0f);

        private static readonly Vector3 StagePosition = new Vector3(0f, -700f, 0f);

        public bool IsPlaying { get; private set; }

        private Canvas canvas;
        private RawImage picture;            // the 3D stage
        private Image blackout;              // full-screen black, over the picture
        private TMP_Text lineText;
        private RenderTexture frames;
        private AudioSource sfx;
        private AudioSource drone;
        private SoundChannel droneChannel;
        private Camera cam;
        private Light redLight;
        private Light moonLight;
        private Transform berto;
        private Transform bakunawa;
        private Transform bertoInside;       // the second Berto, behind the grille
        private GameObject shack;            // the tindahan seen from outside
        private float flash;                 // 0..1, how white the screen still is
        private Vector3 bakunawaFullScale;
        private bool fastForward;
        private readonly System.Collections.Generic.List<GameObject> created = new System.Collections.Generic.List<GameObject>();   // everything this film makes

        /// <summary>Starts the film. Safe to call once; it ends by loading the main menu.</summary>
        /// <param name="secretEnding">true = the player kept every heart and sees the twist.</param>
        public void Play(bool secretEnding)
        {
            if (IsPlaying) return;
            IsPlaying = true;
            StartCoroutine(Film(secretEnding));
        }

        private void Update()
        {
            // Holding a key or a finger speeds up the credits (nothing else can be skipped: it is short).
            Keyboard k = Keyboard.current;
            Pointer p = Pointer.current;
            fastForward = (k != null && (k.spaceKey.isPressed || k.enterKey.isPressed))
                          || (p != null && p.press.isPressed);
        }

        // ---------------------------------------------------------------- the film

        private IEnumerator Film(bool secretEnding)
        {
            AudioListener.pause = true;                // the store's music box and dog go quiet; our sources ignore this
            BuildCanvas();
            yield return secretEnding ? SecretEnding() : UnfinishedEnding();

            // Black again, then the credits.
            yield return Wait(BlackBeforeCredits);
            yield return Credits();

            // Back to the main menu. Endless Night is already unlocked: the run was saved as won.
            yield return Wait(1f);
            CleanUp();
            SceneManager.LoadScene(SceneNames.MainMenu);
        }

        private IEnumerator SecretEnding()
        {
            BuildStage();
            yield return null;                          // one frame, so the first picture is ready before the fade

            // 1. Fade in on Berto, while the camera starts to pull back.
            drone.Play();
            float t = 0f;
            while (t < PullBackSeconds)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / PullBackSeconds);
                blackout.color = new Color(0f, 0f, 0f, 1f - Mathf.Clamp01(t / FadeInSeconds));
                PlaceCamera(Mathf.SmoothStep(0f, 1f, u), 0f);
                // He stands still, only breathing; near the end he starts to tremble.
                float tremble = Mathf.Clamp01((u - 0.75f) / 0.25f);
                berto.localPosition = new Vector3(Mathf.Sin(t * 41f) * 0.012f * tremble, 0f, 0f);
                berto.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.4f) * 4f, 0f);
                droneChannel.BaseVolume = Mathf.Lerp(0.05f, 0.35f, u);
                VhsOverlay.Strength = 1f - u;                  // the old-tape look melts away as the camera pulls back
                redLight.intensity = Mathf.Lerp(0f, 1.2f, tremble * tremble);
                yield return null;
            }

            // 2. Thunder and a white flash: Berto is gone, the Bakunawa towers where he stood.
            yield return Flash(1f);
            berto.gameObject.SetActive(false);
            bakunawa.gameObject.SetActive(true);
            moonLight.color = new Color(0.8f, 0.15f, 0.12f);
            bakunawa.localScale = bakunawaFullScale;                 // it appears at once, full size, no rising
            bakunawa.localPosition = Vector3.zero;
            redLight.intensity = 6f;
            Play(ProceduralSounds.Rumble(), 0.9f);
            for (t = 0f; t < LoomSeconds; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.Clamp01(t / LoomSeconds);
                FadeFlash();
                PlaceCamera(1f, u);
                redLight.intensity = 6f + Mathf.Sin(t * 30f) * 1.5f;
                yield return null;
            }

            // 2b. Thunder and a white flash again: now we see where Berto really is,
            //     small and trapped inside the tindahan, behind its iron grille, with the Bakunawa looming over it.
            yield return Flash(1f);
            shack.SetActive(true);
            bertoInside.gameObject.SetActive(true);
            bakunawa.localScale = bakunawaFullScale;
            bakunawa.localPosition = new Vector3(0f, -1f, -7f);
            redLight.intensity = 2.5f;
            moonLight.color = new Color(0.55f, 0.65f, 1f);
            for (t = 0f; t < TrappedSeconds; t += Time.unscaledDeltaTime)
            {
                FadeFlash();
                float u = Mathf.Clamp01(t / TrappedSeconds);
                PlaceWideCamera(u);
                bakunawa.localPosition = new Vector3(Mathf.Sin(t * 0.5f) * 0.4f, -1f + Mathf.Sin(t * 0.7f) * 0.3f, -7f);
                yield return null;
            }

            // 3. Cut to black. At the same moment the thunder.
            picture.gameObject.SetActive(false);
            blackout.color = Color.black;
            drone.Stop();
            Play(ProceduralSounds.Thunder(), 1f);
            yield return Wait(BlackBeforeLine);

            // 4. The line at the bottom of the screen.
            yield return TypeLine(UiText.CurrentLanguage == UiText.Filipino ? FinalLineFilipino : FinalLineEnglish);
            yield return Wait(LineHoldSeconds);
            yield return FadeLineOut();
        }

        // The camera starts just outside the grille of the real, empty store and slowly backs away down the road.
        private IEnumerator UnfinishedEnding()
        {
            ShowStore();
            drone.Play();
            bool said = false;
            for (float t = 0f; t < ZoomOutSeconds; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))   // a hitch must not jump the camera
            {
                float u = Mathf.SmoothStep(0f, 1f, t / ZoomOutSeconds);
                cam.transform.position = Vector3.Lerp(ZoomFrom, ZoomTo, u);
                cam.transform.LookAt(Vector3.Lerp(ZoomLookFrom, ZoomLookTo, u));
                float light = Mathf.Clamp01(t / FadeInSeconds) * Mathf.Clamp01((ZoomOutSeconds - t) / ZoomOutFadeOut);
                blackout.color = new Color(0f, 0f, 0f, 1f - light * ZoomOutBrightness);
                droneChannel.BaseVolume = 0.15f * light;
                if (!said && t >= ZoomOutLineAt)
                {
                    said = true;
                    StartCoroutine(TypeLine(UiText.CurrentLanguage == UiText.Filipino ? UnfinishedLineFilipino : UnfinishedLineEnglish));
                }
                yield return null;
            }
            blackout.color = Color.black;
            drone.Stop();
            yield return Wait(1.5f);          // the words stay a moment on black
            yield return FadeLineOut();
            picture.gameObject.SetActive(false);
        }

        // A camera of our own films the Game scene's store into the full-screen picture.
        private void ShowStore()
        {
            frames = new RenderTexture(Mathf.Min(Screen.width, 1280), Mathf.Min(Screen.height, 720), 24);
            var camObject = new GameObject("EndingCamera");
            created.Add(camObject);
            cam = camObject.AddComponent<Camera>();
            if (Camera.main != null) cam.CopyFrom(Camera.main);
            cam.targetTexture = frames;
            cam.fieldOfView = 50f;
            cam.depth = -10f;
            cam.transform.position = ZoomFrom;
            cam.transform.LookAt(ZoomLookFrom);
            picture.texture = frames;

            // Berto's tool shelf floats in front of the player: the store should look left behind.
            ToolPickup pickup = Object.FindFirstObjectByType<ToolPickup>();
            if (pickup != null) pickup.transform.parent.gameObject.SetActive(false);
        }

        private IEnumerator FadeLineOut()
        {
            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                lineText.alpha = 1f - t / 0.8f;
                yield return null;
            }
            lineText.text = "";
        }

        // A thunderclap and the screen goes white at once. Waits a moment so the swap behind it is not seen.
        private IEnumerator Flash(float volume)
        {
            Play(ProceduralSounds.Thunder(), volume);
            flash = 1f;
            blackout.color = new Color(1f, 0.95f, 0.95f, 1f);
            yield return Wait(0.12f);
        }

        // Fades the white out quickly, with a second weaker flicker, like real lightning.
        private bool flickered;
        private void FadeFlash()
        {
            if (flash <= 0f) { flickered = false; return; }
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 2.5f);
            if (!flickered && flash < 0.55f) { flickered = true; flash = 0.9f; }
            blackout.color = new Color(1f, 0.95f, 0.95f, flash);
        }

        // Lola Sari's last words. The English is the author's wording; the Filipino is a programmer's translation.
        private const string FinalLineEnglish = "Sorry my child, you were the only monster I failed to save";
        private const string FinalLineFilipino = "Patawad, anak ko. Ikaw lang ang halimaw na hindi ko nailigtas.";

        // The words of the other ending. Again, the Filipino is a programmer's translation.
        private const string UnfinishedLineEnglish = "Some secrets are yet to be written.\nMysteries do not unfold through imperfect work.";
        private const string UnfinishedLineFilipino = "May mga lihim na hindi pa naisusulat.\nHindi nabubunyag ang mga hiwaga sa gawang hindi perpekto.";

        private IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private IEnumerator TypeLine(string text)
        {
            lineText.text = text;
            lineText.alpha = 1f;
            lineText.maxVisibleCharacters = 0;
            lineText.ForceMeshUpdate();
            int total = lineText.textInfo.characterCount;
            int last = -1;
            for (float shown = 0f; shown < total; shown += Time.unscaledDeltaTime * LineLettersPerSecond)
            {
                int n = (int)shown;
                lineText.maxVisibleCharacters = n;
                if (n != last && n % 2 == 0)
                {
                    sfx.pitch = Random.Range(0.8f, 1f);
                    sfx.PlayOneShot(ProceduralSounds.TypeTick(), 0.5f);
                }
                last = n;
                yield return null;
            }
            lineText.maxVisibleCharacters = int.MaxValue;
        }

        // ---------------------------------------------------------------- credits

        private IEnumerator Credits()
        {
            var go = new GameObject("Credits", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvas.transform, false);
            var block = (RectTransform)go.transform;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.text = GameText.Credits(UiText.CurrentLanguage == UiText.Filipino);
            text.fontSize = 44;
            text.alignment = TextAlignmentOptions.Top;
            text.color = new Color(0.92f, 0.9f, 0.85f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            block.anchorMin = new Vector2(0.15f, 0f);
            block.anchorMax = new Vector2(0.85f, 0f);
            block.pivot = new Vector2(0.5f, 1f);       // hangs from its top edge, so y = 0 is just below the screen
            block.sizeDelta = new Vector2(0f, 100f);
            text.ForceMeshUpdate();
            float height = text.preferredHeight + 20f;
            block.sizeDelta = new Vector2(0f, height);

            // Starts just below the screen, scrolls up until it has left the top.
            float y = 0f;
            float endY = 1080f + height;
            block.anchoredPosition = Vector2.zero;
            while (y < endY)
            {
                y += Time.unscaledDeltaTime * CreditsScrollSpeed * (fastForward ? 5f : 1f);
                block.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            Destroy(go);
        }

        // ---------------------------------------------------------------- the 3D stage

        // The camera is in front of Berto (he faces +Z, so the camera is on the +Z side, looking back at him).
        // pullBack 0 = close on his face, 1 = far, showing the whole body. shake: 0..1 while the Bakunawa rises.
        private void PlaceCamera(float pullBack, float shake)
        {
            float distance = Mathf.Lerp(1.7f, 9.5f, pullBack);
            float height = Mathf.Lerp(1.55f, 3.2f, pullBack);
            Vector3 pos = StagePosition + new Vector3(0f, height, distance);
            if (shake > 0f)
            {
                float power = 0.06f * (1f - shake * 0.5f);
                pos += new Vector3(Random.Range(-power, power), Random.Range(-power, power), 0f);
            }
            cam.transform.position = pos;
            // Looks at his chest early on, then at a point high above him so the Bakunawa towers in frame.
            Vector3 target = StagePosition + new Vector3(0f, Mathf.Lerp(1.45f, 3.4f, pullBack), 0f);
            cam.transform.rotation = Quaternion.LookRotation(target - pos);
        }

        // A wide shot of the tindahan from the front, pulling slowly away.
        private void PlaceWideCamera(float u)
        {
            Vector3 pos = StagePosition + new Vector3(0f, 2.6f, Mathf.Lerp(13f, 16f, u));
            cam.transform.position = pos + new Vector3(Random.Range(-0.02f, 0.02f), Random.Range(-0.02f, 0.02f), 0f);
            cam.transform.rotation = Quaternion.LookRotation(StagePosition + new Vector3(0f, 2.6f, 0f) - pos);
        }

        private void BuildStage()
        {
            var root = new GameObject("EndingStage");
            // No parent either: the HUD canvas is scaled, which would shrink and shift the stage.
            root.transform.position = StagePosition;
            created.Add(root);

            // Berto, scaled to a person 1.7 m tall, standing on the stage floor.
            berto = FitModel(bertoModel, root.transform, 1.7f, heightMode: true);

            // The Bakunawa: its longest side is 13 m. Hidden until the change.
            bakunawa = FitModel(bakunawaModel, root.transform, 13f, heightMode: false);
            bakunawaFullScale = bakunawa.localScale;
            bakunawa.gameObject.SetActive(false);

            // The tindahan, built from plain boxes: a wooden shack with a tin roof, a counter and an iron grille
            // across the front. Berto stands inside. Both stay hidden until the second flash.
            shack = new GameObject("Tindahan");
            shack.transform.SetParent(root.transform, false);
            shack.transform.localPosition = Vector3.zero;
            Color wood = new Color(0.22f, 0.13f, 0.07f), iron = new Color(0.06f, 0.06f, 0.07f), tin = new Color(0.22f, 0.22f, 0.24f);
            Box(shack.transform, new Vector3(0f, 1.3f, -1.6f), new Vector3(4f, 2.6f, 0.15f), wood);      // back wall
            Box(shack.transform, new Vector3(-2f, 1.3f, 0f), new Vector3(0.15f, 2.6f, 3.3f), wood);      // left wall
            Box(shack.transform, new Vector3(2f, 1.3f, 0f), new Vector3(0.15f, 2.6f, 3.3f), wood);       // right wall
            Box(shack.transform, new Vector3(0f, 2.7f, 0f), new Vector3(4.6f, 0.15f, 3.9f), tin);        // roof
            Box(shack.transform, new Vector3(0f, 0.45f, 1.55f), new Vector3(4f, 0.9f, 0.2f), wood);      // counter front
            Box(shack.transform, new Vector3(0f, 0.95f, 1.3f), new Vector3(4.1f, 0.08f, 0.7f), wood);    // counter top
            Box(shack.transform, new Vector3(0f, 2.5f, 1.6f), new Vector3(4f, 0.2f, 0.12f), iron);       // grille top bar
            for (float x = -1.9f; x <= 1.91f; x += 0.19f)                                                  // grille bars
                Box(shack.transform, new Vector3(x, 1.7f, 1.6f), new Vector3(0.04f, 1.6f, 0.04f), iron);
            var warm = new GameObject("StoreLight");
            warm.transform.SetParent(shack.transform, false);
            warm.transform.localPosition = new Vector3(0f, 2.1f, 0.2f);
            var warmLight = warm.AddComponent<Light>();
            warmLight.type = LightType.Point;
            warmLight.range = 7f;
            warmLight.intensity = 5f;
            warmLight.color = new Color(1f, 0.7f, 0.35f);
            shack.SetActive(false);

            // Berto again, standing inside behind the counter.
            bertoInside = FitModel(bertoModel, root.transform, 1.7f, heightMode: true);
            bertoInside.localPosition = new Vector3(0f, 0f, -0.2f);
            bertoInside.gameObject.SetActive(false);

            // A dark floor, so he does not stand in nothing.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.SetParent(root.transform, false);
            floor.transform.localScale = new Vector3(8f, 1f, 8f);
            Destroy(floor.GetComponent<Collider>());
            floor.GetComponent<Renderer>().sharedMaterial = NewMaterial(new Color(0.015f, 0.015f, 0.02f));

            // A cold moon light from behind and above, and a red light that grows as he changes.
            var moon = new GameObject("MoonLight");
            moon.transform.SetParent(root.transform, false);
            moon.transform.localPosition = new Vector3(-2f, 5f, -4f);
            moon.transform.LookAt(root.transform.position + Vector3.up);
            moonLight = moon.AddComponent<Light>();
            moonLight.type = LightType.Spot;
            moonLight.spotAngle = 70f;
            moonLight.range = 30f;
            moonLight.intensity = 6f;
            moonLight.color = new Color(0.55f, 0.65f, 1f);

            var red = new GameObject("RedLight");
            red.transform.SetParent(root.transform, false);
            red.transform.localPosition = new Vector3(0f, 2f, 3.5f);
            redLight = red.AddComponent<Light>();
            redLight.type = LightType.Point;
            redLight.range = 22f;
            redLight.color = new Color(1f, 0.15f, 0.1f);
            redLight.intensity = 0f;

            frames = new RenderTexture(Mathf.Min(Screen.width, 1280), Mathf.Min(Screen.height, 720), 24);
            var camObject = new GameObject("EndingCamera");
            camObject.transform.SetParent(root.transform, false);
            cam = camObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = frames;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 60f;
            cam.fieldOfView = 45f;
            picture.texture = frames;
            PlaceCamera(0f, 0f);
        }

        // Instantiates a model, scales it (to a height, or to its longest side) and stands it on the stage floor.
        // Returns a holder object, so the model can be moved and scaled around its feet.
        private static Transform FitModel(GameObject prefab, Transform stage, float size, bool heightMode)
        {
            var holder = new GameObject(prefab != null ? prefab.name : "Missing").transform;
            holder.SetParent(stage, false);
            if (prefab == null) return holder;   // a missing model: an empty stage, the film still plays

            Transform model = Instantiate(prefab, holder).transform;
            model.localPosition = Vector3.zero;
            Bounds b = Measure(model);
            float length = heightMode ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            model.localScale *= size / Mathf.Max(0.01f, length);
            b = Measure(model);
            // Feet on the floor, centred on the stage's middle.
            model.position += new Vector3(stage.position.x - b.center.x, stage.position.y - b.min.y, stage.position.z - b.center.z);
            return holder;
        }

        // A plain coloured material made from the render pipeline's default one. (Shader.Find would work in the
        // editor but the shader can be left out of a built game, which would make the stage invisible.)
        private static Material NewMaterial(Color color)
        {
            Material source = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline != null
                ? UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline.defaultMaterial : null;
            var material = new Material(source != null ? source : new Material(Shader.Find("Sprites/Default")));
            material.color = color;                       // the old name for the base colour
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            return material;
        }

        private static void Box(Transform parent, Vector3 position, Vector3 size, Color color)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            Destroy(box.GetComponent<Collider>());
            box.GetComponent<Renderer>().sharedMaterial = NewMaterial(color);
        }

        private static Bounds Measure(Transform t)
        {
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------------------------------------------------------------- UI and sound

        private void BuildCanvas()
        {
            var go = new GameObject("EndingCanvas", typeof(Canvas), typeof(CanvasScaler));
            // No parent: this object sits inside the HUD canvas, which would make it a small nested canvas
            // sized to that panel. A canvas of its own fills the whole screen.
            canvas = go.GetComponent<Canvas>();
            created.Add(go);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 960;   // above the game's screens, below the old-tape filter (1000)
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            picture = NewFullImage<RawImage>("Picture", go.transform);
            picture.color = Color.white;
            blackout = NewFullImage<Image>("Blackout", go.transform);
            blackout.color = Color.black;   // the very first frame is black
            blackout.raycastTarget = true;  // nothing underneath can be tapped during the film

            var textGO = new GameObject("Line", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGO.transform.SetParent(go.transform, false);
            var rt = (RectTransform)textGO.transform;
            rt.anchorMin = new Vector2(0.1f, 0.06f); rt.anchorMax = new Vector2(0.9f, 0.22f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            lineText = textGO.GetComponent<TextMeshProUGUI>();
            lineText.fontSize = 46;
            lineText.fontStyle = FontStyles.Italic;
            lineText.alignment = TextAlignmentOptions.Center;
            lineText.color = new Color(1f, 0.94f, 0.78f);
            lineText.textWrappingMode = TextWrappingModes.Normal;
            lineText.raycastTarget = false;
            lineText.text = "";

            sfx = NewSource("EndingSfx", false);
            drone = NewSource("EndingDrone", true);
            drone.clip = ProceduralSounds.Drone();
            drone.volume = 0f;
            droneChannel = SoundChannel.Attach(drone, SoundGroup.Music);
            SoundChannel.Attach(sfx, SoundGroup.Effects);
        }

        private static T NewFullImage<T>(string name, Transform parent) where T : MaskableGraphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return go.GetComponent<T>();
        }

        private AudioSource NewSource(string name, bool loop)
        {
            var s = new GameObject(name).AddComponent<AudioSource>();
            created.Add(s.gameObject);
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;   // the store's sounds are paused, ours are not
            return s;
        }

        private void Play(AudioClip clip, float volume)
        {
            sfx.pitch = 1f;
            sfx.PlayOneShot(clip, volume);
        }

        private void CleanUp()
        {
            AudioListener.pause = false;
            VhsOverlay.Strength = 1f;   // the old-tape look comes back for the menu
            Time.timeScale = 1f;
            if (frames != null) { frames.Release(); Destroy(frames); }
            foreach (GameObject g in created) if (g != null) Destroy(g);
            created.Clear();
            IsPlaying = false;
        }

        private void OnDestroy()
        {
            AudioListener.pause = false;   // never leave the game muted
            VhsOverlay.Strength = 1f;
            foreach (GameObject g in created) if (g != null) Destroy(g);
        }
    }
}
