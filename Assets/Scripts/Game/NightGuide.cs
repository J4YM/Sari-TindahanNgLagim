using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The full walkthrough at the start of Night 1, before the first customer. It darkens the screen, lights up
    /// one thing at a time with a gold frame and an arrow, and explains it. The first step asks the player to
    /// press "Tend the counter" for real; the last one is about Lola Sari's journal. Can be skipped.
    /// </summary>
    public class NightGuide : MonoBehaviour
    {
        [SerializeField] private PlayerModeController playerMode;
        [Header("Things to point at")]
        [SerializeField] private RectTransform modeButton;
        [SerializeField] private RectTransform hearts;
        [SerializeField] private RectTransform statusText;
        [SerializeField] private RectTransform serveButton;
        [SerializeField] private RectTransform refuseButton;
        [SerializeField] private RectTransform shirtButton;
        [SerializeField] private RectTransform pauseButton;
        [SerializeField] private RectTransform journalButton;

        private const string DoneKey = "guide_done";

        /// <summary>True while the guide is on screen: tools, walking keys and pause stay out of its way.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>True when the walk / counter key should not work (every step except "tend the counter").</summary>
        public static bool BlocksInteract { get; private set; }

        public static bool AlreadyDone => PlayerPrefs.GetInt(DoneKey, 0) == 1;
        public static void Reset() => PlayerPrefs.DeleteKey(DoneKey);

        private class Step
        {
            public Func<Rect?> Target;       // screen area to light up (0..1), or null for none
            public string Title, Body;
            public bool WaitForCounter;      // goes on when the player is tending the counter, not with Next
            public bool Important;
        }

        private GameObject root;
        private readonly RectTransform[] dims = new RectTransform[4];
        private readonly RectTransform[] frame = new RectTransform[4];
        private RectTransform holeBlocker, arrow, card;
        private TMP_Text title, body, nextLabel, count;
        private Button nextButton;
        private bool nextPressed, skipPressed;

        /// <summary>Runs the walkthrough, then calls `done`.</summary>
        public void Run(Action done) => StartCoroutine(Walkthrough(done));

        private void OnDisable() { IsOpen = false; BlocksInteract = false; }

        private IEnumerator Walkthrough(Action done)
        {
            IsOpen = true;
            skipPressed = false;
            Build();

            // The player starts out in the store, away from the counter, and has to take the post.
            if (playerMode.Current == PlayerModeController.Mode.Serving) playerMode.Toggle();

            List<Step> steps = Steps();
            for (int i = 0; i < steps.Count && !skipPressed; i++)
            {
                Step step = steps[i];
                BlocksInteract = !step.WaitForCounter;
                title.text = step.Title;
                body.text = step.Body;
                count.text = (i + 1) + " / " + steps.Count;
                title.color = step.Important ? new Color(1f, 0.45f, 0.35f) : new Color(1f, 0.85f, 0.45f);
                nextButton.gameObject.SetActive(!step.WaitForCounter);
                nextLabel.text = i == steps.Count - 1 ? T("Simulan ang gabi", "Start the night") : T("Susunod", "Next");
                holeBlocker.gameObject.SetActive(!step.WaitForCounter);   // elsewhere the lit button must not act

                nextPressed = false;
                yield return null;   // let the screen settle before measuring
                while (!skipPressed && !(step.WaitForCounter ? playerMode.Current == PlayerModeController.Mode.Serving : nextPressed))
                {
                    Highlight(step.Target != null ? step.Target() : null, step.Important);
                    yield return null;
                }
            }

            // Whatever happened, end up standing at the counter.
            BlocksInteract = false;
            if (playerMode.Current == PlayerModeController.Mode.Walking) playerMode.Toggle();

            Destroy(root);
            IsOpen = false;
            PlayerPrefs.SetInt(DoneKey, 1);
            Tutorial.MarkSeen("serve", "refuse", "flashlight", "mirror", "garlic", "salt", "money", "shadow", "diary", "shirt");
            done?.Invoke();
        }

        private static string T(string fil, string en) => UiText.CurrentLanguage == UiText.Filipino ? fil : en;

        private List<Step> Steps()
        {
            var list = new List<Step>();
            void Add(Func<Rect?> target, string titleFil, string titleEn, string fil, string en, bool wait = false, bool important = false) =>
                list.Add(new Step { Target = target, Title = T(titleFil, titleEn), Body = T(fil, en), WaitForCounter = wait, Important = important });

            Add(() => Of(modeButton), "Maligayang pagdating, Berto", "Welcome, Berto",
                "Ito ang tindahan ni Lola. Ang una mong gagawin: pumwesto sa counter.\n\nPindutin ang may ilaw na button para magbantay ng tindahan (E sa PC).",
                "This is Lola's store. First thing to do: take your place at the counter.\n\nPress the lit button to tend the counter (E on PC).", wait: true);
            Add(() => Of(hearts), "Mga Buhay", "Your Lives",
                "Tatlong puso. Mawawalan ka ng isa kapag nabentahan mo ang isang halimaw. Isa ang bumabalik pagkatapos ng bawat gabi.",
                "Three hearts. You lose one if you sell to a monster. One comes back after each night.");
            Add(() => Of(statusText), "Reputasyon, Pera at Oras", "Reputation, Cash and Time",
                "Bababa ang reputasyon kapag tinanggihan mo ang tao. Magsasara ka nang 5 AM, pagkatapos ng huling mamimili.",
                "Reputation drops if you turn away a human. You close at 5 AM, after the last customer.");
            Add(() => Of(serveButton), "Ibenta", "Serve",
                "Kung tao ang kaharap mo, ibenta. Kwentahin ang kabuuan sa isip, i-type ito, tapos i-type ang eksaktong sukli.",
                "If your customer is human, serve them. Add up the total in your head, type it, then type the exact change.");
            Add(() => Of(refuseButton), "Tanggihan", "Refuse",
                "Kung sa tingin mo ay halimaw, huwag pagbilhan. Hulaan kung anong nilalang ito.",
                "If you think it is a monster, do not sell. Name the creature you think it is.");
            Add(() => Tool(DetectTool.Flashlight), "Flashlight", "Flashlight",
                "Pindutin para kunin, pindutin ulit para ilawan ang mamimili. May mga matang kumikinang.",
                "Tap to pick it up, tap again to shine it on the customer. Some eyes glow.");
            Add(() => Tool(DetectTool.Mirror), "Salamin", "Mirror",
                "Tatalikod ka para makita ang mamimili sa salamin. Walang repleksyon? Hindi siya tao.",
                "You turn around to see the customer in the glass. No reflection? Not human.");
            Add(() => Tool(DetectTool.Garlic), "Bawang", "Garlic",
                "Iabot sa mamimili. May mga uurong. Limitado ito bawat gabi.",
                "Hold it out to the customer. Some will recoil. You only have a few each night.");
            Add(() => Tool(DetectTool.Salt), "Asin", "Salt",
                "Ibuwal sa harap ng mamimili. May mga iiwas. Limitado rin.",
                "Shake it toward the customer. Some will flinch. It is limited too.");
            Add(() => Tool(DetectTool.MoneyCheck), "Lente sa Pera", "Money Lens",
                "Suriin ang ibinayad. Ang lumang barya ay masamang palatandaan.",
                "Check what they paid with. An old coin is a bad sign.");
            Add(() => Tool(DetectTool.Shadow), "Bumbilya", "Bulb Cord",
                "Hilahin para tingnan ang anino. Wala ba? Iba ba ang hugis?",
                "Pull it to check their shadow. Is it missing? Is the shape wrong?");
            Add(() => Of(shirtButton), "Baliktad na Damit", "Inside-Out Shirt",
                "Panlaban sa ilang nilalang na nanlilinlang. Gamitin kapag may duda.",
                "A counter against some trickster creatures. Use it when you suspect one.");
            Add(() => Of(modeButton), "Maglakad", "Walk",
                "Maaari kang umalis sa counter para maglibot. Bumalik kapag may mamimili.",
                "You can leave the counter and walk around. Come back when a customer is waiting.");
            Add(() => Of(pauseButton), "Pahinga", "Pause",
                "Ihinto muna ang laro o bumalik sa menu.",
                "Pause the game or go back to the menu.");
            Add(() => Of(journalButton), "PINAKAMAHALAGA: Journal ni Lola", "MOST IMPORTANT: Lola's Journal",
                "Narito ang LAHAT ng halimaw at ang kanilang mga palatandaan. Kahit sino ang itsura nila, ang journal ang magsasabi kung ano sila.\n\nBuksan ito tuwing may kakaiba. Hindi umaalis ang mamimili habang nagbabasa ka.",
                "Every monster and its warning signs are in here. They can look like anyone, but the journal tells you what they are.\n\nOpen it whenever something feels odd. Customers will wait while you read.", important: true);
            return list;
        }

        // ---------------------------------------------------------------- where things are on screen

        private static Rect? Of(RectTransform t)
        {
            if (t == null || !t.gameObject.activeInHierarchy) return null;
            var corners = new Vector3[4];
            t.GetWorldCorners(corners);
            Canvas canvas = t.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return Rect.MinMaxRect(a.x / Screen.width, a.y / Screen.height, b.x / Screen.width, b.y / Screen.height);
        }

        // The tools are 3D objects on the shelf: their box is projected onto the screen.
        private static Rect? Tool(DetectTool tool)
        {
            Camera cam = Camera.main;
            if (cam == null) return null;
            foreach (ToolPickup p in cam.GetComponentsInChildren<ToolPickup>())
            {
                if (p.Tool != tool) continue;
                Collider col = p.GetComponentInChildren<Collider>();
                if (col == null) return null;
                Bounds b = col.bounds;
                Vector2 min = Vector2.one * 10f, max = Vector2.one * -10f;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 v = cam.WorldToViewportPoint(corner);
                    min = Vector2.Min(min, v); max = Vector2.Max(max, v);
                }
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            return null;
        }

        // ---------------------------------------------------------------- drawing

        private void Highlight(Rect? target, bool important)
        {
            bool has = target.HasValue;
            Rect r = has ? target.Value : new Rect(0.5f, 0.5f, 0f, 0f);
            const float pad = 0.008f;
            float x0 = Mathf.Clamp01(r.xMin - pad), x1 = Mathf.Clamp01(r.xMax + pad);
            float y0 = Mathf.Clamp01(r.yMin - pad), y1 = Mathf.Clamp01(r.yMax + pad);

            Place(dims[0], 0f, 0f, x0, 1f);
            Place(dims[1], x1, 0f, 1f, 1f);
            Place(dims[2], x0, y1, x1, 1f);
            Place(dims[3], x0, 0f, x1, y0);
            Place(holeBlocker, x0, y0, x1, y1);

            float thick = (important ? 0.008f : 0.005f) * (1f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f));
            float tx = thick * Screen.height / Screen.width;
            Place(frame[0], x0 - tx, y0 - thick, x0, y1 + thick);
            Place(frame[1], x1, y0 - thick, x1 + tx, y1 + thick);
            Place(frame[2], x0, y1, x1, y1 + thick);
            Place(frame[3], x0, y0 - thick, x1, y0);
            foreach (RectTransform f in frame) f.gameObject.SetActive(has);

            // The arrow sits above things low on the screen and below things high up, and bobs.
            bool targetLow = (y0 + y1) / 2f < 0.5f;
            arrow.gameObject.SetActive(has);
            float bob = 0.012f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));
            float ax = Mathf.Clamp((x0 + x1) / 2f, 0.03f, 0.97f);
            float ay = targetLow ? y1 + 0.05f + bob : y0 - 0.05f - bob;
            Place(arrow, ax, ay, ax, ay);
            arrow.localRotation = Quaternion.Euler(0f, 0f, targetLow ? 0f : 180f);

            // The explanation goes in the half of the screen the target is not in.
            if (targetLow) Place(card, 0.2f, 0.52f, 0.8f, 0.88f);
            else Place(card, 0.2f, 0.12f, 0.8f, 0.48f);
        }

        private static void Place(RectTransform t, float x0, float y0, float x1, float y1)
        {
            t.anchorMin = new Vector2(x0, y0);
            t.anchorMax = new Vector2(Mathf.Max(x0, x1), Mathf.Max(y0, y1));
        }

        private void Build()
        {
            root = new GameObject("NightGuideCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;   // above the game screens, below pop-ups and the old-tape filter
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            for (int i = 0; i < 4; i++) dims[i] = Box("Dim", root.transform, new Color(0f, 0f, 0f, 0.7f), true).rectTransform;
            holeBlocker = Box("HoleBlocker", root.transform, Color.clear, true).rectTransform;
            for (int i = 0; i < 4; i++) frame[i] = Box("Frame", root.transform, new Color(1f, 0.8f, 0.25f), false).rectTransform;

            Image point = Box("Arrow", root.transform, new Color(1f, 0.8f, 0.25f), false);
            point.sprite = Triangle();
            arrow = point.rectTransform;
            arrow.sizeDelta = new Vector2(80f, 70f);

            Sprite wood = Resources.Load<Sprite>("UI/Button_Wood");
            Image panel = Box("Card", root.transform, wood != null ? new Color(0.5f, 0.45f, 0.4f) : new Color(0.18f, 0.1f, 0.05f), true);
            panel.sprite = wood; panel.type = Image.Type.Sliced;
            card = panel.rectTransform;
            title = Label("Title", card, 0.05f, 0.76f, 0.95f, 0.95f, 48, TextAlignmentOptions.Center, FontStyles.Bold);
            body = Label("Body", card, 0.06f, 0.23f, 0.94f, 0.74f, 36, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            body.enableAutoSizing = true; body.fontSizeMin = 22; body.fontSizeMax = 36;
            body.color = new Color(1f, 0.94f, 0.8f);
            count = Label("Count", card, 0.05f, 0.05f, 0.2f, 0.19f, 28, TextAlignmentOptions.Left, FontStyles.Normal);
            count.color = new Color(1f, 0.94f, 0.8f, 0.7f);

            nextButton = MakeButton("Next", card, 0.62f, 0.04f, 0.95f, 0.2f, "UI/Button_Serve", out nextLabel);
            nextButton.onClick.AddListener(() => nextPressed = true);
            Button skip = MakeButton("Skip", card, 0.24f, 0.05f, 0.45f, 0.18f, "UI/Button_Wood", out TMP_Text skipLabel);
            skipLabel.text = T("Laktawan", "Skip");
            skip.onClick.AddListener(() => skipPressed = true);
        }

        private static Image Box(string name, Transform parent, Color color, bool blocks)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = blocks;
            return image;
        }

        private static TMP_Text Label(string name, Transform parent, float x0, float y0, float x1, float y1,
                                      float size, TextAlignmentOptions align, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            Place(rt, x0, y0, x1, y1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.GetComponent<TextMeshProUGUI>();
            t.fontSize = size; t.alignment = align; t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        private static Button MakeButton(string name, Transform parent, float x0, float y0, float x1, float y1, string spritePath, out TMP_Text label)
        {
            Sprite sprite = Resources.Load<Sprite>(spritePath);
            Image image = Box(name, parent, sprite != null ? Color.white : new Color(0.25f, 0.35f, 0.2f), true);
            image.sprite = sprite; image.type = Image.Type.Sliced;
            Place(image.rectTransform, x0, y0, x1, y1);
            var button = image.gameObject.AddComponent<Button>();
            label = Label("Label", image.transform, 0f, 0f, 1f, 1f, 34, TextAlignmentOptions.Center, FontStyles.Bold);
            label.color = new Color(1f, 0.95f, 0.8f);
            return button;
        }

        private static Sprite Triangle()
        {
            const int size = 48;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)   // pointing down: widest at the top
                    tex.SetPixel(x, y, Mathf.Abs(x - size / 2) <= y / 2 ? Color.white : Color.clear);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
