using TMPro;
using Tindahan.Customers;
using Tindahan.Player;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Builds the sari-sari store the player walks around in (called by NightSceneBuilder):
    ///   - a long, narrow room (7 m wide, 3 m deep) with shelves and furniture along the back wall (see StoreProps)
    ///   - the front wall with the wire grille window (Assets/Art/Props/Tindahan2d.png) and a counter under it
    ///   - snacks hanging on strings inside the grille, like a real tindahan
    ///   - the street outside, where customers stand
    ///   - the first-person player and the walk / serve HUD
    ///
    /// Layout (top view, meters). The window is on the +Z side; customers stand outside at z = 1.8.
    ///
    ///      z = 1.8      customer (outside, on the street)
    ///      z = 0.65  ===[ grille window x -1.5..1.5 ]===  front wall
    ///      z = 0.42      counter
    ///      z = -0.1      counter spot (where Berto stands to serve)
    ///      z = -2.2      shelves
    ///      z = -2.45 ======================================  back wall
    ///               x = -3.5                      x = 3.5
    /// </summary>
    public static class StoreBuilder
    {
        // Room size.
        private const float HalfLength = 3.5f;   // along X: the long side
        private const float Back = -2.45f;
        private const float Front = 0.65f;
        private const float Height = 2.8f;

        // The grille window, sized to the picture's shape (662 x 377 px).
        private const float WindowHalfWidth = 1.5f;
        // Counter height. Chosen so the pass-through opening in the picture (from 0.145 m to 0.603 m up the
        // grille) sits at 1.22-1.68 m: the faces of adults (eyes ~1.58 m), teens, elders and kids on tiptoe.
        private const float WindowBottom = 1.075f;
        private const float WindowHeight = 3f * 377f / 662f;   // keeps the picture's proportions

        public const string WallTexture = "Assets/Art/Textures/WoodenWallTexture.jpg";
        public const string GrilleTexture = "Assets/Art/Props/Tindahan2d.png";
        public const string ProductFolder = "Assets/Art/Products";
        public const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        public class Refs
        {
            public FirstPersonController Player;
            public Transform CounterSpot;
            public Transform SpawnPoint;
        }

        // ------------------------------------------------------------------ 3D store

        public static Refs BuildStore(Camera cam)
        {
            var store = new GameObject("Store").transform;

            Material wall = ArtImport.MakeMaterial("Store_Wall", new Color(0.55f, 0.6f, 0.5f));      // faded green paint
            Material floor = ArtImport.MakeMaterial("Store_Floor", new Color(0.35f, 0.3f, 0.25f));   // worn concrete
            Material wood = ArtImport.MakeMaterial("Store_Wood", new Color(0.36f, 0.24f, 0.15f));
            Material street = ArtImport.MakeMaterial("Store_Street", new Color(0.12f, 0.12f, 0.13f));
            Material wire = ArtImport.MakeMaterial("Store_Wire", new Color(0.7f, 0.7f, 0.7f));

            // The wooden wall picture. If it is missing, the plain colour above stays.
            Texture2D planks = ArtImport.MakeQuadTexture(WallTexture, 1024);
            if (planks != null)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(WallTexture);
                if (importer.wrapMode != TextureWrapMode.Repeat) { importer.wrapMode = TextureWrapMode.Repeat; importer.SaveAndReimport(); }
                wall = ArtImport.MakeMaterial("Store_Wall", Color.white, planks);
            }

            // --- shell. It casts no shadows: the moonlight outside must still reach the customer. ---
            float roomCenterZ = (Front + Back) / 2f;
            float roomDepth = Front - Back + 0.1f;
            Box("Floor", store, new Vector3(0f, -0.05f, roomCenterZ), new Vector3(HalfLength * 2f + 0.2f, 0.1f, roomDepth), floor);
            Box("Ceiling", store, new Vector3(0f, Height + 0.05f, roomCenterZ), new Vector3(HalfLength * 2f + 0.2f, 0.1f, roomDepth), wood);
            Box("BackWall", store, new Vector3(0f, Height / 2f, Back), new Vector3(HalfLength * 2f + 0.2f, Height, 0.1f), wall);
            Box("LeftWall", store, new Vector3(-HalfLength - 0.05f, Height / 2f, roomCenterZ), new Vector3(0.1f, Height, roomDepth), wall);
            Box("RightWall", store, new Vector3(HalfLength + 0.05f, Height / 2f, roomCenterZ), new Vector3(0.1f, Height, roomDepth), wall);

            // Front wall: solid below the window, beside it and above it.
            float windowTop = WindowBottom + WindowHeight;
            float sideWidth = HalfLength + 0.1f - WindowHalfWidth;
            float sideX = WindowHalfWidth + sideWidth / 2f;
            Box("FrontWall_Below", store, new Vector3(0f, WindowBottom / 2f, Front), new Vector3(HalfLength * 2f + 0.2f, WindowBottom, 0.1f), wall);
            Box("FrontWall_Left", store, new Vector3(-sideX, (WindowBottom + Height) / 2f, Front), new Vector3(sideWidth, Height - WindowBottom, 0.1f), wall);
            Box("FrontWall_Right", store, new Vector3(sideX, (WindowBottom + Height) / 2f, Front), new Vector3(sideWidth, Height - WindowBottom, 0.1f), wall);
            Box("FrontWall_Above", store, new Vector3(0f, (windowTop + Height) / 2f, Front), new Vector3(WindowHalfWidth * 2f, Height - windowTop, 0.1f), wall);

            if (planks != null)
                foreach (Transform piece in store)
                    if (piece.name.Contains("Wall")) TileWall(piece);

            // --- the grille: the 2D picture on a see-through quad, seen from both sides ---
            // Cutout (not blended): the holes are thrown away completely so the street shows through clearly.
            // The wires in the picture are faint (alpha about 0.1-0.7), so the cutoff is low to keep them.
            const float wireCutoff = 0.12f;
            Texture2D grilleTex = ArtImport.MakeQuadTexture(GrilleTexture, 1024, wireCutoff);
            Material grilleMat = ArtImport.MakeMaterial("Store_Grille", Color.white, grilleTex, cutout: true, twoSided: true, cutoff: wireCutoff);
            GameObject grille = Quad("Grille", store, new Vector3(0f, WindowBottom + WindowHeight / 2f, Front - 0.02f),
                                     new Vector2(WindowHalfWidth * 2f, WindowHeight), grilleMat);
            var grilleCollider = grille.AddComponent<BoxCollider>();   // the player cannot walk through it
            grilleCollider.size = new Vector3(1f, 1f, 0.05f);

            // --- counter under the window ---
            GameObject counter = Box("Counter", store, new Vector3(0f, WindowBottom / 2f, 0.42f), new Vector3(WindowHalfWidth * 2f, WindowBottom, 0.36f), wood, shadows: true);
            GameObject top = Box("CounterTop", store, new Vector3(0f, WindowBottom + 0.02f, 0.42f), new Vector3(WindowHalfWidth * 2f + 0.1f, 0.04f, 0.42f), wood, shadows: true);
            float counterTop = WindowBottom + 0.04f;
            // The counter model replaces the look of the two boxes; they stay as invisible walls.
            if (StoreProps.Stretched(store, "counter3d.glb", new Vector3(0f, 0f, 0.42f),
                                     new Vector3(WindowHalfWidth * 2f + 0.1f, counterTop, 0.42f), quarterTurn: true))
            {
                counter.GetComponent<Renderer>().enabled = false;
                top.GetComponent<Renderer>().enabled = false;
            }

            HangProducts(store, wire, wood);
            StoreSky.Build(store, cam);            // night sky, moon and stars outside
            StoreProps.Place(store, counterTop);   // shelves, furniture, counter items and the street outside

            // --- outside: the street the customers stand on ---
            StoreGround.Build(store, street);   // apron, road, soil and the distant treeline

            // --- the bulb: a warm point light in the middle of the store (no shadows: cheap on phones) ---
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "StoreBulb";
            bulb.transform.SetParent(store, false);
            bulb.transform.position = new Vector3(0f, Height - 0.3f, -0.7f);
            bulb.transform.localScale = Vector3.one * 0.1f;
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.GetComponent<Renderer>().sharedMaterial = ArtImport.MakeMaterial("Store_Bulb", new Color(1f, 0.9f, 0.6f));
            bulb.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var bulbLight = bulb.AddComponent<Light>();
            bulbLight.type = LightType.Point;
            bulbLight.range = 6f;
            bulbLight.intensity = 2.2f;
            bulbLight.color = new Color(1f, 0.82f, 0.55f);
            bulbLight.shadows = LightShadows.None;

            // --- where things stand ---
            var counterSpot = new GameObject("CounterSpot").transform;
            counterSpot.position = new Vector3(0f, 0f, -0.1f);
            counterSpot.rotation = Quaternion.identity;   // facing +Z, the window

            var spawnPoint = new GameObject("SpawnPoint").transform;
            spawnPoint.position = new Vector3(0f, 0f, 1.8f);                 // just outside the grille
            spawnPoint.rotation = Quaternion.LookRotation(Vector3.back);    // customers face the window

            FirstPersonController player = BuildPlayer(cam, counterSpot);
            return new Refs { Player = player, CounterSpot = counterSpot, SpawnPoint = spawnPoint };
        }

        /// <summary>Metres of wall covered by one copy of the wall picture.</summary>
        private const float WallTileSize = 1.4f;

        // Gives a wall box its own copy of the cube mesh with texture coordinates measured in metres.
        private static void TileWall(Transform wallPiece)
        {
            var filter = wallPiece.GetComponent<MeshFilter>();
            Mesh mesh = Object.Instantiate(filter.sharedMesh);
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = wallPiece.TransformPoint(vertices[i]);   // world position, so pieces line up
                float across = Mathf.Abs(normals[i].x) > 0.5f ? p.z : p.x;
                uv[i] = new Vector2(across, p.y) / WallTileSize;
            }
            mesh.uv = uv;
            filter.sharedMesh = mesh;
        }

        private static FirstPersonController BuildPlayer(Camera cam, Transform counterSpot)
        {
            var playerGO = new GameObject("Player");
            playerGO.transform.SetPositionAndRotation(counterSpot.position, counterSpot.rotation);

            var body = playerGO.AddComponent<CharacterController>();
            body.height = 1.7f;
            body.radius = 0.28f;
            body.center = new Vector3(0f, 0.85f, 0f);
            body.stepOffset = 0.3f;

            // The camera rides on the player at eye height.
            cam.transform.SetParent(playerGO.transform, false);
            cam.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            cam.transform.localRotation = Quaternion.Euler(2f, 0f, 0f);   // nearly level: eye to eye with the customer
            cam.nearClipPlane = 0.05f;   // the grille and products are close to the face
            StoreProps.BuildTray(cam.transform);   // flashlight and mirror Berto can pick up

            var fpc = playerGO.AddComponent<FirstPersonController>();
            RegisterSceneBuilder.SetRef(fpc, "actions", LoadActions());
            RegisterSceneBuilder.SetRef(fpc, "cameraPivot", cam.transform);
            return fpc;
        }

        /// <summary>
        /// Product pictures that are bottles or cans. They stand on the counter instead of hanging.
        /// File names (without .png) in Assets/Art/Products. Add new bottles / cans here.
        /// </summary>
        private static readonly string[] StandingProducts = { "PUKE" };

        /// <summary>Pictures not shown in the store because a 3D model replaces them (see StoreProps.Place).</summary>
        private static readonly string[] ReplacedBy3D = { "YOUNG STUNNA" };

        // A tilted string: its height at a given x.
        private struct HangString
        {
            public float y, slope, xMin, xMax;
            public float YAt(float x) => y + slope * x;
        }

        /// <summary>
        /// Snacks clipped by hand to three uneven strings inside the grille, like a real tindahan:
        /// uneven gaps, different tilts and sizes, and some sachets hanging in strips of 2-3.
        /// Nothing hangs below 1.75 m, so the pass-through hole and the customer's face stay clear.
        /// Bottles and cans (StandingProducts) are set on the counter instead.
        /// </summary>
        private static void HangProducts(Transform store, Material wireMat, Material pegMat)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { ProductFolder });
            if (guids.Length == 0) { Debug.LogWarning("No product pictures in " + ProductFolder); return; }

            var rack = new GameObject("HangingProducts").transform;
            rack.SetParent(store, false);
            var counterItems = new GameObject("CounterProducts").transform;
            counterItems.SetParent(store, false);

            var rng = new System.Random(11);   // fixed seed: the same "messy" look every build
            float z = Front - 0.07f;
            const float lowestBottom = 1.75f;   // just above the top of the pass-through opening

            // Three strings at different heights, lengths and tilts (not a neat grid).
            var strings = new[]
            {
                new HangString { y = 2.52f, slope = -0.015f, xMin = -1.42f, xMax = 1.42f },
                new HangString { y = 2.27f, slope = 0.03f,  xMin = -1.42f, xMax = 0.85f },
                new HangString { y = 2.08f, slope = -0.04f, xMin = -0.55f, xMax = 1.42f },
            };
            foreach (HangString s in strings)
            {
                float len = s.xMax - s.xMin, mid = (s.xMin + s.xMax) / 2f;
                GameObject str = Box("String", rack, new Vector3(mid, s.YAt(mid), z), new Vector3(len, 0.008f, 0.008f), wireMat, collider: false);
                str.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan(s.slope) * Mathf.Rad2Deg);
            }

            // Split the pictures: standing ones go on the counter, the rest hang (in a shuffled order).
            var hanging = new System.Collections.Generic.List<Material>();
            var standing = new System.Collections.Generic.List<Material>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (System.Array.IndexOf(ReplacedBy3D, name) >= 0) continue;
                Texture2D tex = ArtImport.MakeQuadTexture(path, 256);
                Material mat = ArtImport.MakeMaterial("Product_" + name.Replace(" ", ""), Color.white, tex, cutout: true, twoSided: true);
                if (System.Array.IndexOf(StandingProducts, name) >= 0) standing.Add(mat); else hanging.Add(mat);
            }
            for (int i = hanging.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (hanging[i], hanging[j]) = (hanging[j], hanging[i]);
            }

            // Walk along each string, clipping products on with uneven gaps.
            int next = 0;
            for (int si = 0; si < strings.Length && next < hanging.Count; si++)
            {
                HangString s = strings[si];
                float x = s.xMin + Range(rng, 0.05f, 0.18f);
                while (next < hanging.Count)
                {
                    float size = 0.24f * Range(rng, 0.8f, 1.15f);
                    if (x + size / 2f > s.xMax) break;   // string is full, go to the next one

                    float top = s.YAt(x) - Range(rng, 0f, 0.04f);   // some clipped higher, some lower
                    // Strips of the same sachet, if there is room above the 1.7 m line.
                    int copies = rng.NextDouble() < 0.35 ? 2 + rng.Next(2) : 1;
                    while (copies > 1 && top - copies * size * 0.92f < lowestBottom) copies--;

                    Peg(rack, new Vector3(x, top + 0.01f, z - 0.005f), pegMat);
                    for (int c = 0; c < copies; c++)
                    {
                        float y = top - size / 2f - c * size * 0.92f;
                        GameObject q = Quad("Hanging", rack, new Vector3(x + Range(rng, -0.01f, 0.01f), y, z), new Vector2(size, size), hanging[next]);
                        q.transform.rotation = Quaternion.Euler(0f, Range(rng, -20f, 20f), Range(rng, -14f, 14f));
                    }

                    next++;
                    x += size * 0.85f + Range(rng, 0.03f, 0.22f);
                }
            }
            if (next < hanging.Count) Debug.LogWarning((hanging.Count - next) + " product pictures did not fit on the strings.");

            PlaceOnCounter(counterItems, standing, rng);
        }

        // Bottles and cans standing on the counter top, left and right of the pass-through hole.
        private static void PlaceOnCounter(Transform parent, System.Collections.Generic.List<Material> items, System.Random rng)
        {
            float counterTop = WindowBottom + 0.04f;
            float z = 0.36f;
            float[] spots = { 1.15f, -1.1f, 0.95f, -0.9f };   // away from the hole in the middle
            for (int i = 0; i < items.Count; i++)
            {
                float baseX = spots[i % spots.Length];
                // A small group of 2-3 of the same item, like stock set out to sell.
                int count = 2 + rng.Next(2);
                for (int c = 0; c < count; c++)
                {
                    float h = 0.24f;
                    float x = baseX + (c - (count - 1) / 2f) * 0.11f;
                    GameObject q = Quad("Standing", parent, new Vector3(x, counterTop + h / 2f, z + Range(rng, -0.04f, 0.04f)), new Vector2(h, h), items[i]);
                    q.transform.rotation = Quaternion.Euler(0f, Range(rng, -12f, 12f), 0f);
                }
            }
        }

        // A tiny clothes peg holding a product on the string.
        private static void Peg(Transform parent, Vector3 at, Material mat) =>
            Box("Peg", parent, at, new Vector3(0.018f, 0.045f, 0.018f), mat, collider: false);

        private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);

        private static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material mat,
                                      bool collider = true, bool shadows = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.isStatic = true;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        // A flat picture facing the inside of the store (-Z).
        private static GameObject Quad(string name, Transform parent, Vector3 center, Vector2 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static InputActionAsset LoadActions()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (asset == null) Debug.LogError("Input actions not found at " + InputActionsPath);
            return asset;
        }

        // ------------------------------------------------------------------ HUD

        /// <summary>
        /// The walk / serve layer of the HUD: prompt text, the Walk / Tend-the-counter button,
        /// and (phones only) the joystick and the look area.
        /// </summary>
        public static PlayerModeController BuildPlayerHud(RectTransform root, Refs store, RectTransform servingHud,
                                                          CustomerSpawner spawner, DecisionController decisions)
        {
            var hudGroup = servingHud.gameObject.AddComponent<CanvasGroup>();

            RectTransform layer = RegisterSceneBuilder.NewRect("PlayerHud", root, 0, 0, 1, 1);

            // --- touch controls (drawn first, under the button) ---
            RectTransform touch = RegisterSceneBuilder.NewRect("TouchControls", layer, 0, 0, 1, 1);

            RectTransform lookArea = RegisterSceneBuilder.NewRect("LookArea", touch, 0.45f, 0f, 1f, 1f);
            var lookImage = lookArea.gameObject.AddComponent<Image>();
            lookImage.color = new Color(0f, 0f, 0f, 0f);   // invisible, but still catches the finger
            lookArea.gameObject.AddComponent<TouchLookArea>();

            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            RectTransform stickBase = RegisterSceneBuilder.NewRect("StickBase", touch, 0.13f, 0.25f, 0.13f, 0.25f);
            stickBase.sizeDelta = new Vector2(300f, 300f);
            var baseImage = stickBase.gameObject.AddComponent<Image>();
            baseImage.sprite = knob;
            baseImage.color = new Color(1f, 1f, 1f, 0.15f);
            baseImage.raycastTarget = false;

            RectTransform stick = RegisterSceneBuilder.NewRect("Stick", stickBase, 0.5f, 0.5f, 0.5f, 0.5f);
            stick.sizeDelta = new Vector2(130f, 130f);
            var stickImage = stick.gameObject.AddComponent<Image>();
            stickImage.sprite = knob;
            stickImage.color = new Color(1f, 1f, 1f, 0.45f);
            var onScreen = stick.gameObject.AddComponent<OnScreenStick>();
            var so = new SerializedObject(onScreen);
            so.FindProperty("m_ControlPath").stringValue = "<Gamepad>/leftStick";   // the Move action reads this
            so.FindProperty("m_MovementRange").floatValue = 110f;
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- prompt in the middle of the screen ---
            TMP_Text prompt = RegisterSceneBuilder.NewText("Prompt", layer, "", 40, 0.2f, 0.36f, 0.8f, 0.46f);
            prompt.alignment = TextAlignmentOptions.Center;
            prompt.raycastTarget = false;
            prompt.color = new Color(1f, 0.92f, 0.6f);

            // A small dot in the centre helps aim while walking.
            TMP_Text dot = RegisterSceneBuilder.NewText("Crosshair", layer, "•", 28, 0.48f, 0.48f, 0.52f, 0.52f);
            dot.alignment = TextAlignmentOptions.Center;
            dot.raycastTarget = false;
            dot.color = new Color(1f, 1f, 1f, 0.5f);

            // --- the mode button (Walk / Tend the counter), right side above the tool bar ---
            Button modeButton = RegisterSceneBuilder.NewButton("ModeButton", layer, "");
            var rt = (RectTransform)modeButton.transform;
            rt.anchorMin = new Vector2(0.84f, 0.15f);
            rt.anchorMax = new Vector2(0.99f, 0.23f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            TMP_Text modeLabel = modeButton.GetComponentInChildren<TMP_Text>();
            modeLabel.fontSize = 30;
            ButtonStyle.Apply(modeButton);

            var modeGO = new GameObject("PlayerMode", typeof(PlayerModeController));
            var mode = modeGO.GetComponent<PlayerModeController>();
            RegisterSceneBuilder.SetRef(mode, "actions", LoadActions());
            RegisterSceneBuilder.SetRef(mode, "player", store.Player);
            RegisterSceneBuilder.SetRef(mode, "counterSpot", store.CounterSpot);
            RegisterSceneBuilder.SetRef(mode, "servingHud", hudGroup);
            RegisterSceneBuilder.SetRef(mode, "touchControls", touch.gameObject);
            RegisterSceneBuilder.SetRef(mode, "promptText", prompt);
            RegisterSceneBuilder.SetRef(mode, "crosshair", dot.gameObject);
            RegisterSceneBuilder.SetRef(mode, "modeButtonLabel", modeLabel);
            RegisterSceneBuilder.SetRef(mode, "spawner", spawner);
            RegisterSceneBuilder.SetRef(mode, "decisions", decisions);
            UnityEventTools.AddPersistentListener(modeButton.onClick, mode.Toggle);

            touch.gameObject.SetActive(false);
            return mode;
        }
    }
}
