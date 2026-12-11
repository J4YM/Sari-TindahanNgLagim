using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Debugging;
using Tindahan.Register;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Build Register Test Scene.
    /// Creates a playable scene (Assets/Scenes/RegisterTest.unity) with the whole cash register UI
    /// wired up, so you can test the change-making flow without building the canvas by hand.
    /// Needs: seed data (Tindahan > Generate Seed Data) and TextMeshPro essentials imported.
    /// The layout is plain and ugly on purpose; real art comes later.
    /// </summary>
    public static class RegisterSceneBuilder
    {
        private const string RegisterScenePath = "Assets/Scenes/RegisterTest.unity";
        private const string NightScenePath = "Assets/Scenes/Game.unity";
        private const string PrefabFolder = "Assets/Prefabs";
        private const string ItemPrefabPath = PrefabFolder + "/OrderItem.prefab";

        private static readonly Color PanelColor = new Color(0.1f, 0.12f, 0.1f, 0.9f);
        private static readonly Color ButtonColor = new Color(0.25f, 0.35f, 0.25f, 1f);

        [MenuItem("Tindahan/Build Register Test Scene")]
        public static void Build() => BuildScene(false);

        [MenuItem("Tindahan/Build Game Scene")]
        public static void BuildNight() => BuildScene(true);

        private static void BuildScene(bool night)
        {
            if (TMP_Settings.instance == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro needed",
                    "Import the essentials first: Window > TextMeshPro > Import TMP Essential Resources. Then run this menu again.", "OK");
                return;
            }

            var database = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");
            if (database == null)
            {
                EditorUtility.DisplayDialog("Seed data needed",
                    "Run Tindahan > Generate Seed Data first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Creating a new scene unloads unused assets, which makes the reference loaded above stale.
            // Load the database again so the reference we save into the scene is valid.
            database = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");

            // --- camera (so Unity does not warn "no cameras rendering") ---
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));   // the listener makes sound audible
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().backgroundColor = new Color(0.05f, 0.08f, 0.05f);
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;

            // --- EventSystem: sends mouse AND touch input to the UI through the Input System ---
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // --- logic objects ---
            var registerGO = new GameObject("CashRegister", typeof(CashRegister));
            var register = registerGO.GetComponent<CashRegister>();

            // The debug starter makes random sales without customers. The night scene has real customers instead.
            RegisterDebugStarter starter = null;
            if (!night)
            {
            var starterGO = new GameObject("DebugStarter", typeof(RegisterDebugStarter));
            starter = starterGO.GetComponent<RegisterDebugStarter>();
            SetRef(starter, "database", database);
            SetRef(starter, "register", register);
            }

            // --- canvas ---
            var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvas = canvasGO.transform;

            // The root of our UI. CashRegisterUI lives here because this object stays active.
            RectTransform root = NewRect("RegisterUI", canvas, 0, 0, 1, 1);
            var ui = root.gameObject.AddComponent<CashRegisterUI>();

            // Night scene: the 3D stage and the HUD go first (drawn underneath). The register panels are
            // grouped in one panel that only appears while a human is being served.
            RectTransform regParent = root;
            NightSceneBuilder.Refs nightRefs = null;
            if (night)
            {
                nightRefs = NightSceneBuilder.Build(cam.GetComponent<Camera>(), root, database, register);
                regParent = NewPanel("RegisterPanel", root, 0, 0, 1, 1);
                regParent.GetComponent<Image>().color = new Color(0.16f, 0.10f, 0.06f, 1f);   // dark wooden counter
                SetRef(ui, "registerPanel", regParent.gameObject);
                // He cannot walk away from the counter in the middle of a sale.
                SetRef(nightRefs.PlayerMode, "registerPanel", regParent.gameObject);
            }

            // ===== the register screen: a wooden counter, a paper receipt, the customer's money, a calculator =====
            Color ink = new Color(0.16f, 0.12f, 0.09f);
            Color cream = new Color(1f, 0.94f, 0.78f);

            // --- one paper receipt (left) that reads top to bottom like the math: items, Kabuuan, Bayad, Sukli ---
            RectTransform receipt = NewPanel("Receipt", regParent, 0.03f, 0.04f, 0.46f, 0.96f);
            receipt.GetComponent<Image>().color = new Color(0.93f, 0.89f, 0.76f, 1f);   // old paper
            TMP_Text receiptTitle = NewText("ReceiptTitle", receipt, "ORDER", 46, 0.05f, 0.915f, 0.95f, 0.99f);
            receiptTitle.color = ink; receiptTitle.fontStyle = FontStyles.Bold;
            InkLine("TitleLine", receipt, 0.91f, ink);
            RectTransform items = NewRect("Items", receipt, 0.04f, 0.495f, 0.96f, 0.908f);
            var itemLayout = items.gameObject.AddComponent<VerticalLayoutGroup>();
            itemLayout.spacing = 6; itemLayout.padding = new RectOffset(8, 8, 8, 8);
            itemLayout.childControlHeight = true; itemLayout.childControlWidth = true;
            itemLayout.childForceExpandHeight = false;
            InkLine("SumLine", receipt, 0.49f, ink);

            SumRow total = NewSumRow("TotalRow", receipt, 0.405f, 0.48f, ink);
            SumRow paid = NewSumRow("PaidRow", receipt, 0.32f, 0.395f, ink);
            // The real coins and bills the customer put down, right under "Bayad".
            RectTransform tenderedMoneyRect = NewRect("TenderedMoney", receipt, 0.05f, 0.155f, 0.95f, 0.315f);
            var tenderedMoney = tenderedMoneyRect.gameObject.AddComponent<MoneyRowView>();
            SumRow change = NewSumRow("ChangeRow", receipt, 0.05f, 0.14f, ink);

            // --- the one keypad (right), built like a calculator ---
            RectTransform keypadPanel = NewPanel("KeypadPanel", regParent, 0.475f, 0.04f, 0.905f, 0.96f);
            WoodLook(keypadPanel, new Color(0.5f, 0.46f, 0.44f, 1f));
            var keypad = keypadPanel.gameObject.AddComponent<KeypadUI>();
            TMP_Text prompt = NewText("PromptText", keypadPanel, "", 48, 0.05f, 0.905f, 0.95f, 0.99f);
            prompt.color = cream; prompt.fontStyle = FontStyles.Bold;

            RectTransform lcd = NewPanel("Screen", keypadPanel, 0.06f, 0.745f, 0.94f, 0.895f);
            lcd.GetComponent<Image>().color = new Color(0.03f, 0.09f, 0.05f, 1f);   // dark green glass
            TMP_Text display = NewText("Display", lcd, "₱0", 84, 0.04f, 0.05f, 0.96f, 0.95f);
            display.color = new Color(0.5f, 1f, 0.6f);
            display.alignment = TextAlignmentOptions.MidlineRight;
            display.fontStyle = FontStyles.Bold;
            SetRef(keypad, "register", register);
            SetRef(keypad, "display", display);
            SetRef(keypad, "promptText", prompt);

            RectTransform grid = NewRect("Keys", keypadPanel, 0.04f, 0.03f, 0.96f, 0.73f);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(240, 125);
            gridLayout.spacing = new Vector2(12, 10);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.childAlignment = TextAnchor.UpperCenter;
            foreach (string key in new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "<", "OK" })
            {
                Button b = NewButton(key, grid, key);
                // Painted keys: green OK, red clear, bare wood for the rest.
                ButtonStyle.Apply(b, key == "OK" ? ButtonKind.Serve : key == "C" ? ButtonKind.Refuse : ButtonKind.Wood);
                b.GetComponentInChildren<TMP_Text>().fontSize = 56;
                UnityEventTools.AddStringPersistentListener(b.onClick, keypad.Press, key);
            }

            // --- feedback panel (after Give), drawn last so it sits on top: result text, the right change in real money ---
            RectTransform feedback = NewPanel("FeedbackPanel", root, 0.22f, 0.2f, 0.78f, 0.8f);
            WoodLook(feedback, new Color(0.42f, 0.38f, 0.36f, 1f));
            TMP_Text feedbackText = NewText("FeedbackText", feedback, "", 46, 0.05f, 0.56f, 0.95f, 0.96f);
            feedbackText.fontStyle = FontStyles.Bold;
            TMP_Text changeLabel = NewText("ChangeLabel", feedback, "", 34, 0.05f, 0.45f, 0.95f, 0.56f);
            changeLabel.color = cream;
            RectTransform changeMoneyRect = NewRect("ChangeMoney", feedback, 0.05f, 0.22f, 0.95f, 0.45f);
            var changeMoney = changeMoneyRect.gameObject.AddComponent<MoneyRowView>();
            Button next = NewButton("Next", feedback, "Next customer");
            ButtonStyle.Apply(next, ButtonKind.Serve);
            RectTransform nextRt = (RectTransform)next.transform;
            nextRt.anchorMin = new Vector2(0.3f, 0.04f); nextRt.anchorMax = new Vector2(0.7f, 0.2f);
            nextRt.offsetMin = nextRt.offsetMax = Vector2.zero;
            if (night)
            {
                // After the sale, close the result and the register and go back to watching the customers.
                UnityEventTools.AddBoolPersistentListener(next.onClick, feedback.gameObject.SetActive, false);
                UnityEventTools.AddBoolPersistentListener(next.onClick, regParent.gameObject.SetActive, false);
                LocBind.Bind(next, K.RegNext);
            }
            else
            {
                UnityEventTools.AddPersistentListener(next.onClick, starter.NewSale);
            }
            feedback.gameObject.SetActive(false);

            // --- order item prefab ---
            OrderItemView itemPrefab = CreateItemPrefab();

            // --- wire CashRegisterUI ---
            SetRef(ui, "register", register);
            SetRef(ui, "feedbackPanel", feedback.gameObject);
            SetRef(ui, "itemContainer", items);
            SetRef(ui, "itemPrefab", itemPrefab);
            SetRef(ui, "tenderedText", paid.Value);
            SetRef(ui, "paidCaption", paid.Caption);
            SetRef(ui, "totalCaption", total.Caption);
            SetRef(ui, "totalText", total.Value);
            SetRef(ui, "totalHighlight", total.Highlight);
            SetRef(ui, "changeCaption", change.Caption);
            SetRef(ui, "changeText", change.Value);
            SetRef(ui, "changeHighlight", change.Highlight);
            SetRef(ui, "tenderedMoney", tenderedMoney);
            SetRef(ui, "changeMoney", changeMoney);
            SetRef(ui, "changeLabel", changeLabel);
            SetRef(ui, "feedbackText", feedbackText);

            // The result, ending, game over and pause screens go last so they cover everything else.
            if (night) NightSceneBuilder.BuildFlow(root, nightRefs);

            EditorSceneManager.MarkSceneDirty(scene);
            string scenePath = night ? NightScenePath : RegisterScenePath;
            if (night) regParent.gameObject.SetActive(false); // shown when a sale starts
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log("Scene saved to " + scenePath + ". Press Play.");
            if (night) RegisterBuildScenes();
        }

        // Scenes must be in Build Settings for SceneManager.LoadScene to find them. MainMenu goes first.
        internal static void RegisterBuildScenes()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>();
            foreach (string path in new[] { "Assets/Scenes/MainMenu.unity", NightScenePath })
                if (System.IO.File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ------------------------------------------------------------ prefab

        private static OrderItemView CreateItemPrefab()
        {
            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets", "Prefabs");

            var go = new GameObject("OrderItem", typeof(RectTransform), typeof(Image),
                                    typeof(LayoutElement), typeof(OrderItemView));
            go.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.09f, 0.07f);   // a faint stripe on the paper
            TMP_Text label = NewText("Label", (RectTransform)go.transform, "", 36, 0.03f, 0.03f, 0.58f, 0.97f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_Text price = NewText("Price", (RectTransform)go.transform, "", 30, 0.58f, 0.03f, 0.97f, 0.97f);
            price.alignment = TextAlignmentOptions.MidlineRight;
            foreach (TMP_Text text in new[] { label, price })
            {
                text.color = new Color(0.16f, 0.12f, 0.09f);   // ink on paper
                text.raycastTarget = false;
                text.enableAutoSizing = true;   // long product names shrink instead of spilling over
                text.fontSizeMin = 22; text.fontSizeMax = text.fontSize;
            }

            var view = go.GetComponent<OrderItemView>();
            SetRef(view, "label", label);
            SetRef(view, "priceLabel", price);
            SetRef(view, "layout", go.GetComponent<LayoutElement>());

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, ItemPrefabPath);
            Object.DestroyImmediate(go);
            return saved.GetComponent<OrderItemView>();
        }

        // ------------------------------------------------------------ the receipt's math rows

        private struct SumRow
        {
            public TMP_Text Caption, Value;
            public GameObject Highlight;
        }

        // "Kabuuan ........ ₱43", with a yellow marker behind it that is shown while it is being answered.
        private static SumRow NewSumRow(string name, RectTransform parent, float yMin, float yMax, Color ink)
        {
            RectTransform row = NewRect(name, parent, 0.04f, yMin, 0.96f, yMax);
            RectTransform marker = NewRect("Highlight", row, 0, 0, 1, 1);
            Image image = marker.gameObject.AddComponent<Image>();
            image.color = new Color(1f, 0.8f, 0.15f, 0.55f);
            image.raycastTarget = false;
            marker.gameObject.SetActive(false);

            var result = new SumRow { Highlight = marker.gameObject };
            result.Caption = NewText("Caption", row, "", 46, 0.03f, 0f, 0.5f, 1f);
            result.Caption.alignment = TextAlignmentOptions.MidlineLeft;
            result.Value = NewText("Value", row, "", 52, 0.5f, 0f, 0.97f, 1f);
            result.Value.alignment = TextAlignmentOptions.MidlineRight;
            foreach (TMP_Text text in new[] { result.Caption, result.Value })
            {
                text.color = ink; text.fontStyle = FontStyles.Bold; text.raycastTarget = false;
            }
            return result;
        }

        private static void InkLine(string name, RectTransform parent, float y, Color ink)
        {
            RectTransform line = NewRect(name, parent, 0.06f, y, 0.94f, y + 0.004f);
            line.gameObject.AddComponent<Image>().color = new Color(ink.r, ink.g, ink.b, 0.6f);
        }

        // ------------------------------------------------------------ small UI helpers

        /// <summary>Gives a panel the weathered wood-plank picture (same art as the buttons), tinted.</summary>
        private static void WoodLook(RectTransform panel, Color tint)
        {
            Image image = panel.GetComponent<Image>();
            image.sprite = ButtonStyle.Plank(ButtonKind.Wood);
            image.type = Image.Type.Sliced;
            image.color = tint;
        }


        internal static RectTransform NewRect(string name, Transform parent, float xMin, float yMin, float xMax, float yMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(xMin, yMin);
            rt.anchorMax = new Vector2(xMax, yMax);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        internal static RectTransform NewPanel(string name, Transform parent, float xMin, float yMin, float xMax, float yMax)
        {
            RectTransform rt = NewRect(name, parent, xMin, yMin, xMax, yMax);
            rt.gameObject.AddComponent<Image>().color = PanelColor;
            return rt;
        }

        internal static TMP_Text NewText(string name, RectTransform parent, string text, float size,
                                        float xMin, float yMin, float xMax, float yMax)
        {
            RectTransform rt = NewRect(name, parent, xMin, yMin, xMax, yMax);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = Color.white;
            t.alignment = TextAlignmentOptions.Center;
            t.enableAutoSizing = false;
            return t;
        }

        internal static Button NewButton(string name, Transform parent, string label)
        {
            var go = new GameObject("Button_" + name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonColor;
            NewText("Label", (RectTransform)go.transform, label, 44, 0, 0, 1, 1).raycastTarget = false;
            return go.GetComponent<Button>();
        }

        /// <summary>Sets a private [SerializeField] on a component, the same way the Inspector does.</summary>
        internal static void SetRef(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop == null) { Debug.LogError($"{target.GetType().Name} has no field '{field}'."); return; }
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target); // without this Unity may skip saving the change

            // Check it really stuck, so a silent failure shows up here and not as a runtime error.
            if (value != null && prop.objectReferenceValue != value)
                Debug.LogError($"Could not assign '{field}' on {target.GetType().Name}. Assign it in the Inspector.", target);
        }
    }
}
