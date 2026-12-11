using TMPro;
using Tindahan.Data;
using Tindahan.Game;
using Tindahan.Loc;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Menu: Tindahan > Build Main Menu Scene.
    /// Creates Assets/Scenes/MainMenu.unity laid out like the design mockup: a full-screen night picture,
    /// the title "SARI" on the left, and the buttons New game, Options, Quit under it
    /// (plus Continue above them when a run is in progress). Language and the bestiary live in Options.
    ///
    /// Art and sound: the looping background video is Assets/Art/UI/MainMenu.mp4; the music and wind are in
    /// Assets/Audio. MenuAmbience plays them.
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainMenu.unity";
        private const string VideoPath = "Assets/Art/UI/MainMenuV2.mp4";
        private const string MusicPath = "Assets/Audio/leberch-horror-music-box-375927.mp3";
        private const string WindPath = "Assets/Audio/soundreality-wind-blowing-457954.mp3";

        private static readonly Color TitleWhite = new Color(0.95f, 0.95f, 0.95f);
        private static readonly Color ButtonText = new Color(0.85f, 0.85f, 0.85f);

        [MenuItem("Tindahan/Build Main Menu Scene")]
        public static void Build()
        {
            if (TMP_Settings.instance == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro needed",
                    "Import the essentials first: Window > TextMeshPro > Import TMP Essential Resources.", "OK");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset") == null)
            {
                EditorUtility.DisplayDialog("Seed data needed", "Run Tindahan > Generate Seed Data first.", "OK");
                return;
            }

            FontSetup.Run();   // makes sure the menu fonts exist

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Creating a scene unloads unused assets, so load everything after it (see RegisterSceneBuilder).
            var database = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");
            var titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontSetup.TitleFontPath);
            var handFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontSetup.HandFontPath);

            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cam.tag = "MainCamera";
            cam.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            cam.GetComponent<Camera>().backgroundColor = new Color(0.02f, 0.03f, 0.05f);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var gmGO = new GameObject("GameManager", typeof(GameManager));
            RegisterSceneBuilder.SetRef(gmGO.GetComponent<GameManager>(), "database", database);

            var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = RegisterSceneBuilder.NewRect("MenuUI", canvasGO.transform, 0, 0, 1, 1);
            var menu = root.gameObject.AddComponent<MenuController>();

            BuildBackground(root);
            // ---- the title, on the left (the moon in the video is on the right): the single word SARI ----
            TMP_Text title = LocBind.Bind(RegisterSceneBuilder.NewText("Title", root, "", 300, 0.02f, 0.50f, 0.50f, 0.92f), K.MenuTitle);
            Style(title, titleFont, TitleWhite);

            // ---- the buttons, under the title ----
            RectTransform buttons = RegisterSceneBuilder.NewRect("Buttons", root, 0.10f, 0.06f, 0.42f, 0.44f);
            var column = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 6; column.childForceExpandWidth = true; column.childControlWidth = true; column.childControlHeight = true; column.childForceExpandHeight = true;
            column.childAlignment = TextAnchor.MiddleCenter;

            Button cont = MenuButton(buttons, "Continue", handFont, menu.OnContinuePressed);   // text set by MenuController
            LocBind.Bind(MenuButton(buttons, "NewGame", handFont, menu.OnNewGamePressed), K.MenuNewGame);
            LocBind.Bind(MenuButton(buttons, "Options", handFont, menu.OnOptionsPressed), K.MenuOptions);
            LocBind.Bind(MenuButton(buttons, "Quit", handFont, menu.OnQuitPressed), K.MenuQuit);

            // Appears after the story is finished: Endless Night.
            Button endless = LocBind.Bind(MenuButton(buttons, "Endless", handFont, menu.OnEndlessPressed), K.MenuEndless);
            endless.gameObject.SetActive(false);

            TMP_Text info = RegisterSceneBuilder.NewText("Info", root, "", 30, 0.5f, 0.02f, 0.96f, 0.08f);
            info.alignment = TextAlignmentOptions.Right;
            info.color = new Color(0.75f, 0.75f, 0.7f);
            info.font = handFont;
            info.raycastTarget = false;

            // ---- options: language and the bestiary ----
            RectTransform options = RegisterSceneBuilder.NewPanel("OptionsPanel", root, 0.30f, 0.2f, 0.70f, 0.8f);
            options.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.96f);
            Style(LocBind.Bind(RegisterSceneBuilder.NewText("Title", options, "", 80, 0.05f, 0.76f, 0.95f, 0.96f), K.MenuOptions), handFont, TitleWhite);
            RectTransform optionButtons = RegisterSceneBuilder.NewRect("OptionButtons", options, 0.08f, 0.08f, 0.92f, 0.74f);
            var optionColumn = optionButtons.gameObject.AddComponent<VerticalLayoutGroup>();
            optionColumn.spacing = 6; optionColumn.childForceExpandWidth = true; optionColumn.childControlWidth = true; optionColumn.childControlHeight = true; optionColumn.childForceExpandHeight = true;
            MenuButton(optionButtons, "Language", handFont, menu.OnLanguagePressed);
            Button bestiaryButton = LocBind.Bind(MenuButton(optionButtons, "Bestiary", handFont, null), K.MenuBestiary);
            LocBind.Bind(MenuButton(optionButtons, "Back", handFont, menu.OnOptionsBack), K.MenuBack);
            options.gameObject.SetActive(false);

            // ---- asks before throwing away a run in progress ----
            RectTransform confirm = RegisterSceneBuilder.NewPanel("ConfirmPanel", root, 0.25f, 0.3f, 0.75f, 0.7f);
            confirm.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.98f);
            Style(LocBind.Bind(RegisterSceneBuilder.NewText("Question", confirm, "", 64, 0.05f, 0.4f, 0.95f, 0.95f), K.MenuConfirmNew), handFont, TitleWhite);
            RectTransform answers = RegisterSceneBuilder.NewRect("Answers", confirm, 0.1f, 0.06f, 0.9f, 0.36f);
            var answerRow = answers.gameObject.AddComponent<HorizontalLayoutGroup>();
            answerRow.spacing = 40; answerRow.childForceExpandWidth = true; answerRow.childControlWidth = true; answerRow.childControlHeight = true; answerRow.childForceExpandHeight = true;
            LocBind.Bind(MenuButton(answers, "Yes", handFont, menu.OnConfirmNewGame), K.MenuYes);
            LocBind.Bind(MenuButton(answers, "No", handFont, menu.OnCancelNewGame), K.MenuNo);
            confirm.gameObject.SetActive(false);

            // The bestiary draws above everything else.
            Tindahan.Bestiary.BestiaryScreen bestiary = BestiaryUiBuilder.Build(root);
            UnityEventTools.AddPersistentListener(bestiaryButton.onClick, bestiary.Open);

            RegisterSceneBuilder.SetRef(menu, "continueButton", cont);
            RegisterSceneBuilder.SetRef(menu, "continueLabel", cont.GetComponentInChildren<TMP_Text>());
            RegisterSceneBuilder.SetRef(menu, "infoText", info);
            RegisterSceneBuilder.SetRef(menu, "confirmPanel", confirm.gameObject);
            RegisterSceneBuilder.SetRef(menu, "optionsPanel", options.gameObject);
            RegisterSceneBuilder.SetRef(menu, "endlessEntry", endless.gameObject);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterSceneBuilder.RegisterBuildScenes();
            Debug.Log("Main menu scene saved to " + ScenePath + ". Build Settings: MainMenu first, then Game.");
        }

        /// <summary>Builds the menu and the game scene, and registers both in Build Settings.</summary>
        [MenuItem("Tindahan/Build All Scenes (Menu + Game)")]
        public static void BuildAll()
        {
            RegisterSceneBuilder.BuildNight();   // the Game scene
            Build();                             // the menu (also writes Build Settings, MainMenu first)
        }

        // The night video, scaled to cover the screen without stretching, with a light dark layer so text stays
        // readable. The same object plays the music and the wind.
        private static void BuildBackground(RectTransform root)
        {
            RectTransform picture = RegisterSceneBuilder.NewRect("Background", root, 0.5f, 0.5f, 0.5f, 0.5f);
            var screen = picture.gameObject.AddComponent<RawImage>();
            screen.color = Color.black;
            screen.raycastTarget = false;
            picture.sizeDelta = new Vector2(1920, 1080);
            var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 16f / 9f;

            var ambience = picture.gameObject.AddComponent<MenuAmbience>();
            RegisterSceneBuilder.SetRef(ambience, "screen", screen);
            RegisterSceneBuilder.SetRef(ambience, "video", Load<UnityEngine.Video.VideoClip>(VideoPath));
            RegisterSceneBuilder.SetRef(ambience, "music", LoadStreamingAudio(MusicPath));
            RegisterSceneBuilder.SetRef(ambience, "wind", LoadStreamingAudio(WindPath));

            RectTransform shade = RegisterSceneBuilder.NewRect("Shade", root, 0, 0, 1, 1);
            var shadeImage = shade.gameObject.AddComponent<Image>();
            shadeImage.color = new Color(0f, 0f, 0f, 0.15f);
            shadeImage.raycastTarget = false;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) Debug.LogWarning("Main menu file not found: " + path);
            return asset;
        }

        // Long sounds are streamed from disk instead of being held in memory (kinder to phones).
        private static AudioClip LoadStreamingAudio(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer != null && importer.defaultSampleSettings.loadType != AudioClipLoadType.Streaming)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.Streaming;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            return Load<AudioClip>(path);
        }

        private static void Style(TMP_Text text, TMP_FontAsset font, Color color)
        {
            text.font = font;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
        }

        // A hand-lettered menu entry: no box, just text. It brightens when the pointer is over it.
        private static Button MenuButton(Transform parent, string name, TMP_FontAsset font, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject("Button_" + name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            // An invisible image still catches the pointer, so the whole row is clickable.
            go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);

            TMP_Text label = RegisterSceneBuilder.NewText("Label", (RectTransform)go.transform, "", 78, 0, 0, 1, 1);
            Style(label, font, Color.white);

            var button = go.GetComponent<Button>();
            button.targetGraphic = label;   // the colour change applies to the text
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonText;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f);
            colors.disabledColor = new Color(0.4f, 0.4f, 0.4f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }
    }
}
