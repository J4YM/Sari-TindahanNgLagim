using System.Collections;
using TMPro;
using Tindahan.Customers;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// Easter egg: a locked cashbox on top of the fridge. Three number wheels like a luggage lock.
    /// The code is the number of products on each string at the grille, top to bottom: 7, 7, 5.
    /// (The strings are filled in StoreBuilder.HangProducts: change both together.)
    /// Inside is a note from Berto. PlayerModeController opens it with the Interact button.
    /// </summary>
    public class SecretCashbox : MonoBehaviour
    {
        private static readonly int[] Code = { 7, 7, 5 };

        [SerializeField, Tooltip("How close (meters, on the floor) Berto must stand.")]
        private float reach = 1.8f;
        [SerializeField, Tooltip("How directly he must look at the box, in degrees.")]
        private float lookAngle = 30f;

        /// <summary>The box in the loaded scene (null in scenes without one).</summary>
        public static SecretCashbox Instance { get; private set; }

        private static int closedFrame = -1;

        /// <summary>True while the lock or the note is on screen, and in the frame it closes (so that
        /// the same Escape press does not also pause the game).</summary>
        public static bool IsBusy => (Instance != null && Instance.screen != null) || Time.frameCount == closedFrame;

        private GameObject screen;          // the lock or note canvas, only while open
        private bool unlocked;              // after the first success the note shows straight away
        private readonly int[] digits = new int[3];
        private int selected;               // the wheel the keyboard turns
        private readonly Wheel[] wheels = new Wheel[3];
        private AudioSource clicks;

        private void Awake()
        {
            Instance = this;
            clicks = gameObject.AddComponent<AudioSource>();
            clicks.playOnAwake = false;
            clicks.spatialBlend = 0f;
            clicks.clip = ProceduralSounds.TypeTick();
            SoundChannel.Attach(clicks, SoundGroup.Effects);
        }

        private void OnDestroy()
        {
            if (screen != null) Destroy(screen);
        }

        /// <summary>True when the player stands near the box and looks at it.</summary>
        public bool CanReach(Transform eye)
        {
            Vector3 toBox = transform.position + Vector3.up * 0.1f - eye.position;
            Vector3 flat = new Vector3(toBox.x, 0f, toBox.z);
            return flat.magnitude <= reach && Vector3.Angle(eye.forward, toBox) <= lookAngle;
        }

        public void Open()
        {
            if (screen != null) return;
            if (unlocked) ShowNote();
            else ShowLock();
        }

        public void Close()
        {
            if (screen == null) return;
            StopAllCoroutines();
            Destroy(screen);
            screen = null;
            closedFrame = Time.frameCount;
        }

        private void Update()
        {
            if (screen == null) return;
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (unlocked) return;

            if (keys.leftArrowKey.wasPressedThisFrame) Select((selected + 2) % 3);
            if (keys.rightArrowKey.wasPressedThisFrame) Select((selected + 1) % 3);
            if (keys.upArrowKey.wasPressedThisFrame) Turn(selected, 1);
            if (keys.downArrowKey.wasPressedThisFrame) Turn(selected, -1);
        }

        // ---------------------------------------------------------------- the lock

        private void ShowLock()
        {
            Transform panel = BuildScreen("CashboxLock", new Vector2(900f, 760f), "UI/Button_Wood", new Color(0.45f, 0.4f, 0.36f));

            TMP_Text title = Label(panel, new Vector2(0f, 310f), new Vector2(800f, 80f), 52);
            title.text = T("Nakakandadong Kaha", "Locked Cashbox");
            title.fontStyle = FontStyles.Bold;

            for (int i = 0; i < 3; i++) wheels[i] = BuildWheel(panel, i, (i - 1) * 220f);
            Select(0);

            Button close = MakeButton(panel, new Vector2(0f, -305f), new Vector2(300f, 90f), "UI/Button_Wood", T("Isara", "Close"));
            close.onClick.AddListener(Close);
        }

        private Wheel BuildWheel(Transform panel, int index, float x)
        {
            Button up = MakeButton(panel, new Vector2(x, 205f), new Vector2(180f, 90f), "UI/Button_Wood", ">");
            up.GetComponentInChildren<TMP_Text>().rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            up.onClick.AddListener(() => { Select(index); Turn(index, 1); });

            // The wheel itself: a metal strip that shows the digit, with its neighbours above and below.
            Image metal = Box(panel, "Wheel", new Vector2(x, 0f), new Vector2(180f, 300f), new Color(0.62f, 0.64f, 0.68f));
            metal.gameObject.AddComponent<RectMask2D>();
            var wheel = metal.gameObject.AddComponent<Wheel>();
            wheel.Metal = metal;
            wheel.Turned = step => { Select(index); Turn(index, step); };

            var strip = new GameObject("Numbers", typeof(RectTransform)).GetComponent<RectTransform>();
            strip.SetParent(metal.transform, false);
            wheel.Strip = strip;
            for (int n = 0; n < 3; n++)
            {
                TMP_Text number = Label(strip, new Vector2(0f, (1 - n) * Wheel.Spacing), new Vector2(180f, 100f), n == 1 ? 90 : 60);
                number.color = new Color(0.1f, 0.1f, 0.12f, n == 1 ? 1f : 0.4f);
                number.fontStyle = FontStyles.Bold;
                wheel.Numbers[n] = number;
            }
            wheel.Show(digits[index]);

            Button down = MakeButton(panel, new Vector2(x, -205f), new Vector2(180f, 90f), "UI/Button_Wood", ">");
            down.GetComponentInChildren<TMP_Text>().rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            down.onClick.AddListener(() => { Select(index); Turn(index, -1); });
            return wheel;
        }

        private void Select(int index)
        {
            selected = index;
            for (int i = 0; i < 3; i++)
                if (wheels[i] != null)
                    wheels[i].Metal.color = i == index ? new Color(0.82f, 0.8f, 0.7f) : new Color(0.62f, 0.64f, 0.68f);
        }

        private void Turn(int index, int step)
        {
            digits[index] = (digits[index] + step + 10) % 10;
            wheels[index].Show(digits[index]);
            wheels[index].Roll(step);
            clicks.pitch = Random.Range(0.8f, 0.95f);
            clicks.PlayOneShot(clicks.clip, 0.6f);

            StopAllCoroutines();   // the check waits until the wheels have been still for a moment
            if (digits[0] == Code[0] && digits[1] == Code[1] && digits[2] == Code[2]) StartCoroutine(Unlock());
        }

        private IEnumerator Unlock()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            unlocked = true;
            clicks.pitch = 0.5f;
            clicks.PlayOneShot(clicks.clip, 1f);   // the latch
            Destroy(screen);
            ShowNote();
        }

        // ---------------------------------------------------------------- the note

        private void ShowNote()
        {
            Transform paper = BuildScreen("CashboxNote", new Vector2(1000f, 800f), null, new Color(0.9f, 0.84f, 0.68f));

            TMP_Text body = Label(paper, new Vector2(0f, 60f), new Vector2(860f, 560f), 46);
            body.color = new Color(0.15f, 0.09f, 0.05f);
            body.fontStyle = FontStyles.Italic;
            body.text = T(
                "Hindi ka kung sino ang inaakala mo.\n\nAng pinakamadilim na lihim ay nagtatago sa liwanag ng araw.\n\nKailan ka huling tumingin sa salamin?\n\n- Berto",
                "You are not who you think you are.\n\nThe darkest secrets hide in broad daylight.\n\nWhen did you last look in the mirror?\n\n- Berto");

            Button close = MakeButton(paper, new Vector2(0f, -315f), new Vector2(300f, 90f), "UI/Button_Wood", T("Isara", "Close"));
            close.onClick.AddListener(Close);
        }

        // ---------------------------------------------------------------- UI helpers

        // A dark full-screen backdrop with one panel in the middle. Returns the panel.
        private Transform BuildScreen(string name, Vector2 size, string sprite, Color color)
        {
            screen = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 820;   // above the game screens, below pop-ups and the old-tape filter
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image dim = Box(screen.transform, "Dim", Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.75f));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;

            Image panel = Box(screen.transform, "Panel", Vector2.zero, size, color);
            Sprite wood = sprite != null ? Resources.Load<Sprite>(sprite) : null;
            if (wood != null) { panel.sprite = wood; panel.type = Image.Type.Sliced; }
            return panel.transform;
        }

        private static Image Box(Transform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Label(Transform parent, Vector2 position, Vector2 size, float fontSize)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.94f, 0.8f);
            text.raycastTarget = false;
            return text;
        }

        private static Button MakeButton(Transform parent, Vector2 position, Vector2 size, string sprite, string caption)
        {
            Image image = Box(parent, "Button", position, size, Color.white);
            Sprite art = Resources.Load<Sprite>(sprite);
            if (art != null) { image.sprite = art; image.type = Image.Type.Sliced; }
            else image.color = new Color(0.35f, 0.2f, 0.1f);
            var button = image.gameObject.AddComponent<Button>();
            TMP_Text label = Label(image.transform, Vector2.zero, size, 44);
            label.text = caption;
            label.fontStyle = FontStyles.Bold;
            return button;
        }

        private static string T(string filipino, string english) =>
            UiText.CurrentLanguage == UiText.Filipino ? filipino : english;

        /// <summary>One number wheel. It can be dragged up or down, like a real combination lock.</summary>
        private class Wheel : MonoBehaviour, IDragHandler
        {
            public const float Spacing = 100f;
            private const float DragPerStep = 55f;   // screen movement for one number

            public Image Metal;
            public RectTransform Strip;
            public readonly TMP_Text[] Numbers = new TMP_Text[3];
            public System.Action<int> Turned;

            private float dragged;

            public void OnDrag(PointerEventData e)
            {
                float scale = GetComponentInParent<Canvas>().scaleFactor;
                dragged += e.delta.y / scale;
                while (dragged >= DragPerStep) { dragged -= DragPerStep; Turned(1); }
                while (dragged <= -DragPerStep) { dragged += DragPerStep; Turned(-1); }
            }

            // Shows the digit in the middle: the one before it on top, the next one below.
            public void Show(int digit)
            {
                for (int n = 0; n < 3; n++) Numbers[n].text = ((digit + n - 1 + 10) % 10).ToString();
            }

            // The numbers slide into place, so the wheel looks like it spins.
            public void Roll(int step) => Strip.anchoredPosition = new Vector2(0f, -step * Spacing * 0.7f);

            private void Update() =>
                Strip.anchoredPosition = Vector2.Lerp(Strip.anchoredPosition, Vector2.zero, 18f * Time.unscaledDeltaTime);
        }
    }
}
