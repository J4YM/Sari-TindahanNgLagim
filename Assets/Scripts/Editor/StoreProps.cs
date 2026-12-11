using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Game;
using Tindahan.Loc;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Places the decorations in and around the store, and builds Berto's tool tray. Called by StoreBuilder.
    ///
    /// The decorations (furniture, counter items, street, palm trees, signs) are one prefab:
    /// Assets/Prefabs/StoreDecor.prefab. To change them, either open the prefab, or edit "Store/StoreDecor"
    /// in the Game scene and choose Overrides > Apply All. Changes that are not applied to the prefab
    /// (including new objects placed outside StoreDecor) are lost on the next Tindahan > Build Game Scene.
    /// </summary>
    public static class StoreProps
    {
        private const string Env = "Assets/Art/Environment/";
        private const string Goods = "Assets/Art/Products3D/";
        private const string DecorPrefab = "Assets/Prefabs/StoreDecor.prefab";

        public static void Place(Transform store)
        {
            SecretBox(store);

            var decor = AssetDatabase.LoadAssetAtPath<GameObject>(DecorPrefab);
            if (decor == null) { Debug.LogWarning("Store decorations not found: " + DecorPrefab); return; }
            // InstantiatePrefab (not Instantiate) keeps the link to the prefab, so edits can be applied back.
            PrefabUtility.InstantiatePrefab(decor, store);
        }

        // The easter egg: a locked cashbox on top of the fridge (the fridge is 1.7 m tall).
        private static void SecretBox(Transform store)
        {
            GameObject root = Load(store, Env + "cashbox3d.glb", out Bounds b);
            if (root == null) return;
            root.name = "SecretCashbox";
            root.transform.localScale = Vector3.one * (0.34f / Mathf.Max(b.size.x, b.size.y, b.size.z));
            root.transform.SetPositionAndRotation(new Vector3(-3.0f, 1.7f, -2.05f), Quaternion.Euler(0f, 180f, 0f));
            root.AddComponent<SecretCashbox>();
        }

        /// <summary>
        /// The tool tray: a row of small tools with their names, along the bottom of Berto's view, above
        /// the Serve / Wala po buttons. Click one to pick it up (see ToolHand). The shirt is a button, not here.
        /// Positions: x = right, y = up, z = forward, in meters from the camera. TrayY sets the row height.
        /// </summary>
        public static void BuildTray(Transform camera)
        {
            const float Z = 0.6f;
            var tray = new GameObject("ToolTray").transform;
            tray.SetParent(camera, false);

            // One wide row along the bottom, right of the Serve / Refuse buttons: easy to tap on a phone.
            // Columns are camera-local meters; the Y is the row height.
            const float step = 0.0767f, startX = -0.04f, y = -0.25f;
            float X(int i) => startX + i * step;

            // A dark wooden shelf behind the tools so they read clearly against the street.
            var plate = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plate.name = "TrayPlate";
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(tray, false);
            plate.transform.localPosition = new Vector3(X(2) + step / 2f, y - 0.015f, Z + 0.02f);
            plate.transform.localScale = new Vector3(step * 6.2f, 0.115f, 1f);
            var pr = plate.GetComponent<Renderer>();
            pr.sharedMaterial = ArtImport.MakeMaterial("Tray_Plate", new Color(0.12f, 0.07f, 0.035f, 0.82f), transparent: true);
            pr.shadowCastingMode = ShadowCastingMode.Off;

            TrayItem(tray, Env + "flashlight3d.glb",       DetectTool.Flashlight, new Vector3(X(0), y, Z), 0.065f, Quaternion.Euler(0f, 90f, 0f), K.ToolFlashlight, "Flashlight");
            TrayItem(tray, Env + "handheldmirror3d.glb",   DetectTool.Mirror,     new Vector3(X(1), y, Z), 0.075f, Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(-65f, 0f, 0f), K.ToolMirror, "Salamin");
            TrayItem(tray, Goods + "garlic3d.glb",         DetectTool.Garlic,     new Vector3(X(2), y, Z), 0.045f, Quaternion.identity, K.ToolGarlic, "Bawang");
            Primitive(tray, "Tool_Salt",      DetectTool.Salt,       new Vector3(X(3), y, Z), Quaternion.Euler(0f, 90f, 0f), K.ToolSalt, "Asin");
            Primitive(tray, "Tool_MoneyLens", DetectTool.MoneyCheck, new Vector3(X(4), y, Z), Quaternion.Euler(0f, 35f, 0f), K.ToolMoney, "Pera");
            Primitive(tray, "Tool_BulbCord",  DetectTool.Shadow,     new Vector3(X(5), y, Z), Quaternion.identity, K.ToolShadow, "Bumbilya", instant: true);
            // (Lola Sari's journal is no longer on the shelf: it has its own button under pause.)
        }

        // Tools with no 3D model yet: simple shapes. Replace with a .glb by using TrayItem like the others.
        private static void Primitive(Transform tray, string name, DetectTool tool, Vector3 pos, Quaternion rot, string labelKey, string fallback, bool instant = false)
        {
            var root = new GameObject(name);
            root.transform.SetParent(tray, false);
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;
            root.transform.localScale = Vector3.one * 0.42f;

            switch (name)
            {
                case "Tool_Salt":   // a white shaker with a silver cap, lying along Z like the flashlight
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f),      new Vector3(0.05f, 0.05f, 0.05f), new Color(0.95f, 0.95f, 0.95f));
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.06f),   new Vector3(0.052f, 0.052f, 0.015f), new Color(0.6f, 0.6f, 0.65f));
                    foreach (Transform t in root.transform) t.localRotation = Quaternion.Euler(90f, 0f, 0f);   // cylinders stand on Y: lay them on Z
                    break;
                case "Tool_MoneyLens":   // a magnifying glass: round lens and a handle
                    Part(root, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.07f),   new Vector3(0.09f, 0.09f, 0.008f), new Color(0.6f, 0.8f, 0.9f));
                    Part(root, PrimitiveType.Cube,     new Vector3(0f, 0f, -0.01f),  new Vector3(0.012f, 0.012f, 0.1f), new Color(0.35f, 0.2f, 0.1f));
                    root.transform.GetChild(0).localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;
                case "Tool_Diary":   // Lola Sari's diary: a worn red-brown book with cream pages
                    Part(root, PrimitiveType.Cube, Vector3.zero,                       new Vector3(0.10f, 0.13f, 0.02f), new Color(0.35f, 0.08f, 0.06f));
                    Part(root, PrimitiveType.Cube, new Vector3(0.004f, 0f, 0.012f),     new Vector3(0.088f, 0.118f, 0.012f), new Color(0.9f, 0.85f, 0.7f));
                    Part(root, PrimitiveType.Cube, new Vector3(-0.052f, 0f, 0f),        new Vector3(0.012f, 0.13f, 0.024f), new Color(0.22f, 0.04f, 0.03f));
                    break;
                default:   // the bulb cord: a pull cord with a knob
                    Part(root, PrimitiveType.Cube,   Vector3.zero,                   new Vector3(0.006f, 0.1f, 0.006f), new Color(0.9f, 0.9f, 0.8f));
                    Part(root, PrimitiveType.Sphere, new Vector3(0f, -0.06f, 0f),    Vector3.one * 0.03f, new Color(0.9f, 0.75f, 0.3f));
                    break;
            }

            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.2f, 0.2f, 0.2f);
            AddPickup(root, tool, instant, false, name == "Tool_Diary");
            AddLabel(tray, pos, labelKey, fallback);
        }

        private static void Part(GameObject root, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
        {
            GameObject p = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(p.GetComponent<Collider>());
            p.transform.SetParent(root.transform, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            Renderer r = p.GetComponent<Renderer>();
            r.sharedMaterial = ArtImport.MakeMaterial("Tool_" + ColorUtility.ToHtmlStringRGB(color), color);
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        // A small name under the tool, in 3D text so it moves with the tray.
        private static void AddLabel(Transform tray, Vector3 toolPos, string key, string fallback)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(tray, false);
            go.transform.localPosition = toolPos + new Vector3(0f, -0.04f, -0.005f);
            var text = go.AddComponent<TextMeshPro>();
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.07f; text.fontSizeMax = 0.14f;   // shrinks long names to fit under the tool
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.95f, 0.9f, 0.75f);
            text.text = fallback;   // replaced by the translated name when the game runs (ToolLabel)
            text.rectTransform.sizeDelta = new Vector2(0.074f, 0.02f);
            var label = go.AddComponent<ToolLabel>();
            var so = new SerializedObject(label);
            so.FindProperty("key").stringValue = key;
            so.FindProperty("fallback").stringValue = fallback;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddPickup(GameObject root, DetectTool tool, bool instant, bool shirt, bool diary = false)
        {
            var pickup = root.AddComponent<ToolPickup>();
            var so = new SerializedObject(pickup);
            so.FindProperty("tool").enumValueIndex = (int)tool;
            so.FindProperty("instant").boolValue = instant;
            so.FindProperty("isShirt").boolValue = shirt;
            so.FindProperty("isDiary").boolValue = diary;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void TrayItem(Transform tray, string path, DetectTool tool, Vector3 pos, float length, Quaternion rot, string labelKey, string fallback)
        {
            GameObject root = Load(tray, path, out Bounds b);
            if (root == null) return;
            root.name = "Tool_" + tool;
            // Load() puts the model's bottom at the origin; move it so the middle is the origin (it turns around its middle).
            root.transform.GetChild(0).localPosition -= new Vector3(0f, b.size.y / 2f, 0f);
            float s = length / Mathf.Max(b.size.x, b.size.y, b.size.z);
            root.transform.localScale = Vector3.one * s;
            root.transform.localPosition = pos;
            root.transform.localRotation = rot;

            var box = root.AddComponent<BoxCollider>();   // so the click can find it
            box.size = Vector3.Max(b.size * 1.4f, Vector3.one * (0.075f / s));   // at least 7.5 cm: easy to hit with a thumb
            AddPickup(root, tool, false, false);
            AddLabel(tray, pos, labelKey, fallback);
        }

        /// <summary>
        /// Adds a model stretched to fill an exact box (width, height, depth). Used for the counter.
        /// `quarterTurn` is for models whose long side runs front-to-back.
        /// </summary>
        public static bool Stretched(Transform parent, string file, Vector3 bottom, Vector3 size, bool quarterTurn)
        {
            GameObject root = Load(parent, Env + file, out Bounds b);
            if (root == null) return false;
            Vector3 want = quarterTurn ? new Vector3(size.z, size.y, size.x) : size;
            root.transform.localScale = new Vector3(want.x / b.size.x, want.y / b.size.y, want.z / b.size.z);
            root.transform.SetPositionAndRotation(bottom, Quaternion.Euler(0f, quarterTurn ? 90f : 0f, 0f));
            return true;
        }

        // A root object whose origin is the bottom centre of the model inside it.
        private static GameObject Load(Transform parent, string path, out Bounds bounds)
        {
            bounds = default;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.LogWarning("Prop model not found: " + path); return null; }

            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            var model = Object.Instantiate(prefab, root.transform);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Object.DestroyImmediate(root); return null; }

            bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) { bounds.Encapsulate(r.bounds); r.shadowCastingMode = ShadowCastingMode.Off; }
            model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            root.transform.SetParent(parent, false);
            return root;
        }
    }
}
