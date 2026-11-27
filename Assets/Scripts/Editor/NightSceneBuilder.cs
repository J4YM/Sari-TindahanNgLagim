using TMPro;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Register;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Adds the "night" layer to the test scene: a simple 3D stage (floor, light, grille position),
    /// the customer logic objects, and the HUD with the tool, Serve and Wala po buttons.
    /// Called by RegisterSceneBuilder (menu: Tindahan > Build Night Test Scene).
    /// </summary>
    public static class NightSceneBuilder
    {
        /// <summary>The objects the flow screens (results, ending, pause) need to be wired to.</summary>
        public class Refs
        {
            public CustomerSpawner Spawner;
            public InspectionTools Tools;
            public Tindahan.Save.SaveCoordinator Save;
            public DecisionController Decisions;
            public TMP_Text EndlessText;
            public Tindahan.Player.PlayerModeController PlayerMode;
        }

        public static Refs Build(Camera cam, RectTransform root, ContentDatabase database, CashRegister register)
        {
            // The GameManager owns the run, lives, cash and save connection. If the menu scene already
            // created one, this scene's copy destroys itself at runtime, so the Game scene also works alone.
            var gmGO = new GameObject("GameManager", typeof(Tindahan.Game.GameManager));
            RegisterSceneBuilder.SetRef(gmGO.GetComponent<Tindahan.Game.GameManager>(), "database", database);

            // --- 3D stage: the store, the grille window, the street outside, and the first-person player ---
            StoreBuilder.Refs store = StoreBuilder.BuildStore(cam);

            // The moonlight / street light outside. Shadows from it drive the shadow tells on the customer.
            // (The store's own bulb is a point light inside, built by StoreBuilder.)
            var lightGO = new GameObject("BulbLight", typeof(Light));
            lightGO.transform.rotation = Quaternion.Euler(60f, 20f, 0f);
            var light = lightGO.GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1f, 0.85f, 0.55f);
            light.intensity = 1.2f;

            Transform spawnPoint = store.SpawnPoint;   // just outside the grille, facing the window

            // --- logic objects ---
            var spawnerGO = new GameObject("CustomerSpawner", typeof(CustomerSpawner));
            var spawner = spawnerGO.GetComponent<CustomerSpawner>();
            RegisterSceneBuilder.SetRef(spawner, "database", database);
            RegisterSceneBuilder.SetRef(spawner, "spawnPoint", spawnPoint);
            // GameFlowController starts the right night; the spawner must not start Night 1 by itself.
            var spawnerSO = new SerializedObject(spawner);
            spawnerSO.FindProperty("startOnPlay").boolValue = false;
            spawnerSO.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(spawner);

            var toolsGO = new GameObject("InspectionTools", typeof(InspectionTools));
            var tools = toolsGO.GetComponent<InspectionTools>();
            RegisterSceneBuilder.SetRef(tools, "spawner", spawner);

            var decisionGO = new GameObject("DecisionController", typeof(DecisionController));
            var decisions = decisionGO.GetComponent<DecisionController>();
            RegisterSceneBuilder.SetRef(decisions, "spawner", spawner);
            RegisterSceneBuilder.SetRef(decisions, "register", register);

            var counterGO = new GameObject("CounterController", typeof(CounterController));
            var counters = counterGO.GetComponent<CounterController>();
            RegisterSceneBuilder.SetRef(counters, "spawner", spawner);
            RegisterSceneBuilder.SetRef(counters, "tools", tools);
            RegisterSceneBuilder.SetRef(counters, "decisions", decisions);

            var saveGO = new GameObject("SaveCoordinator", typeof(Tindahan.Save.SaveCoordinator));
            var save = saveGO.GetComponent<Tindahan.Save.SaveCoordinator>();
            RegisterSceneBuilder.SetRef(save, "spawner", spawner);
            RegisterSceneBuilder.SetRef(save, "decisions", decisions);

            var hintGO = new GameObject("KutobHintService", typeof(KutobHintService));
            var hints = hintGO.GetComponent<KutobHintService>();
            RegisterSceneBuilder.SetRef(hints, "spawner", spawner);

            // --- HUD ---
            RectTransform hud = RegisterSceneBuilder.NewRect("NightHud", root, 0, 0, 1, 1);
            var nightHud = hud.gameObject.AddComponent<NightHudView>();

            TMP_Text status = Text("Status", hud, 34, 0.02f, 0.93f, 0.68f, 0.99f, TextAlignmentOptions.Left);
            // Endless Night only: banished monsters out of the goal. Hidden in the story.
            TMP_Text endlessProgress = Text("EndlessProgress", hud, 34, 0.68f, 0.93f, 0.98f, 0.99f, TextAlignmentOptions.Right);
            endlessProgress.color = new Color(1f, 0.85f, 0.4f);
            endlessProgress.gameObject.SetActive(false);
            TMP_Text customer = Text("Customer", hud, 40, 0.02f, 0.80f, 0.55f, 0.92f, TextAlignmentOptions.Left);
            TMP_Text supplies = Text("Supplies", hud, 30, 0.58f, 0.80f, 0.98f, 0.92f, TextAlignmentOptions.Right);
            TMP_Text log = Text("Log", hud, 30, 0.02f, 0.30f, 0.48f, 0.79f, TextAlignmentOptions.TopLeft);
            TMP_Text end = Text("EndText", hud, 56, 0.1f, 0.4f, 0.9f, 0.7f, TextAlignmentOptions.Center);
            end.color = new Color(1f, 0.9f, 0.4f);

            // Tool buttons.
            RectTransform toolBar = RegisterSceneBuilder.NewRect("ToolBar", hud, 0.02f, 0.14f, 0.98f, 0.27f);
            var toolRow = toolBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            toolRow.spacing = 12; toolRow.childForceExpandWidth = true; toolRow.childControlWidth = true; toolRow.childControlHeight = true; toolRow.childForceExpandHeight = true;
            AddButton(toolBar, K.ToolMirror, tools.UseMirror);
            AddButton(toolBar, K.ToolFlashlight, tools.UseFlashlight);
            AddButton(toolBar, K.ToolShadow, tools.UseShadow);
            AddButton(toolBar, K.ToolGarlic, tools.UseGarlic);
            AddButton(toolBar, K.ToolSalt, tools.UseSalt);
            AddButton(toolBar, K.ToolMoney, tools.UseMoneyCheck);
            AddButton(toolBar, K.ToolShirt, counters.UseInsideOutShirt);
            AddButton(toolBar, K.ToolHint, hints.UseHint);

            // Serve / refuse.
            RectTransform decideBar = RegisterSceneBuilder.NewRect("DecideBar", hud, 0.02f, 0.02f, 0.98f, 0.12f);
            var decideRow = decideBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            decideRow.spacing = 30; decideRow.childForceExpandWidth = true; decideRow.childControlWidth = true; decideRow.childControlHeight = true; decideRow.childForceExpandHeight = true;
            AddButton(decideBar, K.ActionServe, decisions.Serve);
            AddButton(decideBar, K.ActionRefuse, decisions.RequestRefuse);

            BuildIdentifyPanel(hud, database, decisions);

            RegisterSceneBuilder.SetRef(nightHud, "spawner", spawner);
            RegisterSceneBuilder.SetRef(nightHud, "decisions", decisions);
            RegisterSceneBuilder.SetRef(nightHud, "tools", tools);
            RegisterSceneBuilder.SetRef(nightHud, "hints", hints);
            RegisterSceneBuilder.SetRef(nightHud, "counters", counters);
            RegisterSceneBuilder.SetRef(nightHud, "statusText", status);
            RegisterSceneBuilder.SetRef(nightHud, "customerText", customer);
            RegisterSceneBuilder.SetRef(nightHud, "suppliesText", supplies);
            RegisterSceneBuilder.SetRef(nightHud, "logText", log);
            RegisterSceneBuilder.SetRef(nightHud, "endText", end);

            // Walking around the store: prompt, Walk / Tend-the-counter button, phone joystick.
            Tindahan.Player.PlayerModeController playerMode = StoreBuilder.BuildPlayerHud(root, store, hud, spawner, decisions);

            return new Refs { Spawner = spawner, Tools = tools, Save = save, Decisions = decisions, EndlessText = endlessProgress, PlayerMode = playerMode };
        }

        /// <summary>
        /// The results, ending, game over and pause screens. Built last so they draw on top of everything.
        /// </summary>
        public static void BuildFlow(RectTransform root, Refs refs)
        {
            RectTransform host = RegisterSceneBuilder.NewRect("GameFlow", root, 0, 0, 1, 1);
            var flow = host.gameObject.AddComponent<Tindahan.Game.GameFlowController>();

            // Results after each night.
            RectTransform results = FlowPanel("ResultsPanel", host, out TMP_Text resultsText, 38);
            Button next = FlowButton(results, "Next", K.FlowNextNight, 0.25f, 0.75f, flow.OnNextPressed);
            TMP_Text nextLabel = next.GetComponentInChildren<TMP_Text>();

            // The ending after the last night.
            RectTransform ending = FlowPanel("EndingPanel", host, out TMP_Text endingText, 42);
            FlowButton(ending, "Menu", K.FlowMenu, 0.25f, 0.75f, flow.OnMenuPressed);

            // Game over.
            RectTransform gameOver = FlowPanel("GameOverPanel", host, out TMP_Text gameOverText, 44);
            FlowButton(gameOver, "Retry", K.FlowRetry, 0.05f, 0.48f, flow.OnRetryPressed);
            FlowButton(gameOver, "Menu", K.FlowMenu, 0.52f, 0.95f, flow.OnMenuPressed);

            // Pause (Escape or the Android back button).
            RectTransform pause = FlowPanel("PausePanel", host, out TMP_Text pauseText, 56);
            LocBind.Bind(pauseText, K.FlowPause);
            FlowButton(pause, "Resume", K.FlowResume, 0.04f, 0.33f, flow.OnResumePressed);
            Button bestiaryButton = FlowButton(pause, "Bestiary", K.FlowBestiary, 0.355f, 0.645f, null);
            FlowButton(pause, "Menu", K.FlowMenu, 0.67f, 0.96f, flow.OnMenuPressed);

            // The bestiary is built last, so it draws above the pause screen.
            Tindahan.Bestiary.BestiaryScreen bestiary = BestiaryUiBuilder.Build(root);
            UnityEventTools.AddPersistentListener(bestiaryButton.onClick, bestiary.Open);
            RegisterSceneBuilder.SetRef(flow, "bestiary", bestiary);

            // Lola Sari's note, shown before each night (also drawn above everything below it).
            RectTransform note = FlowPanel("NotePanel", host, out TMP_Text noteText, 44);
            FlowButton(note, "Start", K.NoteStart, 0.25f, 0.75f, flow.OnNoteStartPressed);

            // The last scene, after the final night: a full-screen panel that you tap through.
            var finalScene = BuildFinalScene(host);
            RegisterSceneBuilder.SetRef(flow, "finalScene", finalScene);
            RegisterSceneBuilder.SetRef(flow, "notePanel", note.gameObject);
            RegisterSceneBuilder.SetRef(flow, "noteText", noteText);
            note.gameObject.SetActive(false);

            RegisterSceneBuilder.SetRef(flow, "spawner", refs.Spawner);
            RegisterSceneBuilder.SetRef(flow, "tools", refs.Tools);
            RegisterSceneBuilder.SetRef(flow, "save", refs.Save);
            RegisterSceneBuilder.SetRef(flow, "decisions", refs.Decisions);
            RegisterSceneBuilder.SetRef(flow, "endlessText", refs.EndlessText);
            RegisterSceneBuilder.SetRef(flow, "resultsPanel", results.gameObject);
            RegisterSceneBuilder.SetRef(flow, "endingPanel", ending.gameObject);
            RegisterSceneBuilder.SetRef(flow, "gameOverPanel", gameOver.gameObject);
            RegisterSceneBuilder.SetRef(flow, "pausePanel", pause.gameObject);
            RegisterSceneBuilder.SetRef(flow, "resultsText", resultsText);
            RegisterSceneBuilder.SetRef(flow, "nextButtonLabel", nextLabel);
            RegisterSceneBuilder.SetRef(flow, "endingText", endingText);
            RegisterSceneBuilder.SetRef(flow, "gameOverText", gameOverText);

            foreach (RectTransform p in new[] { results, ending, gameOver, pause }) p.gameObject.SetActive(false);
        }

        // The last scene: black screen, the speaker's name, the line, and a tap hint. The whole screen is one button.
        private static Tindahan.Game.FinalSceneController BuildFinalScene(RectTransform parent)
        {
            RectTransform host = RegisterSceneBuilder.NewRect("FinalScene", parent, 0, 0, 1, 1);
            var controller = host.gameObject.AddComponent<Tindahan.Game.FinalSceneController>();
            var voice = host.gameObject.AddComponent<AudioSource>();   // plays Lola Sari's voice clips once they exist
            voice.playOnAwake = false;

            RectTransform panel = RegisterSceneBuilder.NewRect("Panel", host, 0, 0, 1, 1);
            var background = panel.gameObject.AddComponent<Image>();
            background.color = Color.black;
            var tap = panel.gameObject.AddComponent<Button>();   // tap anywhere to go on
            tap.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(tap.onClick, controller.Advance);

            TMP_Text speaker = Text("Speaker", panel, 54, 0.12f, 0.50f, 0.88f, 0.60f, TextAlignmentOptions.Left);
            speaker.color = new Color(1f, 0.55f, 0.5f);
            TMP_Text line = Text("Line", panel, 60, 0.12f, 0.30f, 0.88f, 0.50f, TextAlignmentOptions.TopLeft);
            TMP_Text hint = Text("Hint", panel, 30, 0.1f, 0.04f, 0.9f, 0.1f, TextAlignmentOptions.Center);
            hint.color = new Color(0.6f, 0.6f, 0.6f);
            LocBind.Bind(hint, K.StoryTap);

            RegisterSceneBuilder.SetRef(controller, "panel", panel.gameObject);
            RegisterSceneBuilder.SetRef(controller, "background", background);
            RegisterSceneBuilder.SetRef(controller, "voiceSource", voice);
            RegisterSceneBuilder.SetRef(controller, "speakerText", speaker);
            RegisterSceneBuilder.SetRef(controller, "lineText", line);

            panel.gameObject.SetActive(false);
            return controller;
        }

        // A dark panel with a text area on top and room for buttons at the bottom.
        private static RectTransform FlowPanel(string name, RectTransform parent, out TMP_Text text, float fontSize)
        {
            RectTransform panel = RegisterSceneBuilder.NewPanel(name, parent, 0.15f, 0.1f, 0.85f, 0.9f);
            panel.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.04f, 0.97f);
            text = Text("Text", panel, fontSize, 0.05f, 0.25f, 0.95f, 0.95f, TextAlignmentOptions.Center);
            return panel;
        }

        private static Button FlowButton(RectTransform panel, string name, string label, float x0, float x1,
                                         UnityEngine.Events.UnityAction action)
        {
            Button b = RegisterSceneBuilder.NewButton(name, panel, label);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(x0, 0.05f);
            rt.anchorMax = new Vector2(x1, 0.2f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            b.GetComponentInChildren<TMP_Text>().fontSize = 36;
            LocBind.Bind(b, label);   // label is a text key; the button follows the language
            if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }

        // The Kilalanin panel: one button per creature, plus skip and back. Hidden until the player refuses on Night 3+.
        private static void BuildIdentifyPanel(RectTransform hud, ContentDatabase database, DecisionController decisions)
        {
            RectTransform host = RegisterSceneBuilder.NewRect("IdentifyHost", hud, 0, 0, 1, 1);
            var identify = host.gameObject.AddComponent<IdentifyPanel>();

            RectTransform panel = RegisterSceneBuilder.NewPanel("IdentifyPanel", host, 0.15f, 0.1f, 0.85f, 0.9f);
            LocBind.Bind(Text("Title", panel, 48, 0.05f, 0.88f, 0.95f, 0.98f, TextAlignmentOptions.Center), K.IdentifyTitle);

            RectTransform grid = RegisterSceneBuilder.NewRect("Creatures", panel, 0.05f, 0.25f, 0.95f, 0.86f);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(380, 100);
            layout.spacing = new Vector2(12, 12);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 3;

            Button template = RegisterSceneBuilder.NewButton("CreatureTemplate", panel, "Creature");
            template.gameObject.SetActive(false);

            RectTransform bottom = RegisterSceneBuilder.NewRect("Bottom", panel, 0.05f, 0.04f, 0.95f, 0.2f);
            var row = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 20; row.childForceExpandWidth = true; row.childControlWidth = true; row.childControlHeight = true; row.childForceExpandHeight = true;
            AddButton(bottom, K.IdentifySkip, identify.Skip);
            AddButton(bottom, K.IdentifyBack, identify.Cancel);

            RegisterSceneBuilder.SetRef(identify, "decisions", decisions);
            RegisterSceneBuilder.SetRef(identify, "database", database);
            RegisterSceneBuilder.SetRef(identify, "panel", panel.gameObject);
            RegisterSceneBuilder.SetRef(identify, "buttonContainer", grid);
            RegisterSceneBuilder.SetRef(identify, "buttonTemplate", template);
            RegisterSceneBuilder.SetRef(decisions, "identifyPanel", identify);
            panel.gameObject.SetActive(false);
        }

        private static TMP_Text Text(string name, RectTransform parent, float size,
                                     float x0, float y0, float x1, float y1, TextAlignmentOptions align)
        {
            TMP_Text t = RegisterSceneBuilder.NewText(name, parent, "", size, x0, y0, x1, y1);
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static void AddButton(Transform parent, string label, UnityEngine.Events.UnityAction action)
        {
            Button b = RegisterSceneBuilder.NewButton(label.Replace("\n", " "), parent, label);
            // The default label size (44) is too big for two-line tool names.
            b.GetComponentInChildren<TMP_Text>().fontSize = 30;
            LocBind.Bind(b, label);   // label is a text key; the button follows the language
            if (action != null) UnityEventTools.AddPersistentListener(b.onClick, action);
        }
    }
}
