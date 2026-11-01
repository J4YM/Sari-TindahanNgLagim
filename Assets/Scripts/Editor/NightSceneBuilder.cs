using TMPro;
using Tindahan.Customers;
using Tindahan.Data;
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
        public static void Build(Camera cam, RectTransform root, ContentDatabase database, CashRegister register)
        {
            // --- 3D stage: the customer stands 3 m in front of the camera ---
            cam.transform.position = new Vector3(0f, 1.5f, 0f);
            cam.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.3f, 3f));

            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = new Vector3(0f, 0f, 3f);
            floor.transform.localScale = new Vector3(1f, 1f, 1f);

            // A single light stands in for the store's bare bulb. Shadows from it drive the shadow tells.
            var lightGO = new GameObject("BulbLight", typeof(Light));
            lightGO.transform.rotation = Quaternion.Euler(60f, 20f, 0f);
            var light = lightGO.GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            light.color = new Color(1f, 0.85f, 0.55f);
            light.intensity = 1.2f;

            var spawnPoint = new GameObject("SpawnPoint").transform;
            spawnPoint.position = new Vector3(0f, 0f, 3f);

            // --- logic objects ---
            var spawnerGO = new GameObject("CustomerSpawner", typeof(CustomerSpawner));
            var spawner = spawnerGO.GetComponent<CustomerSpawner>();
            RegisterSceneBuilder.SetRef(spawner, "database", database);
            RegisterSceneBuilder.SetRef(spawner, "spawnPoint", spawnPoint);

            var toolsGO = new GameObject("InspectionTools", typeof(InspectionTools));
            var tools = toolsGO.GetComponent<InspectionTools>();
            RegisterSceneBuilder.SetRef(tools, "spawner", spawner);

            var decisionGO = new GameObject("DecisionController", typeof(DecisionController));
            var decisions = decisionGO.GetComponent<DecisionController>();
            RegisterSceneBuilder.SetRef(decisions, "spawner", spawner);
            RegisterSceneBuilder.SetRef(decisions, "register", register);

            // --- HUD ---
            RectTransform hud = RegisterSceneBuilder.NewRect("NightHud", root, 0, 0, 1, 1);
            var nightHud = hud.gameObject.AddComponent<NightHudView>();

            TMP_Text status = Text("Status", hud, 34, 0.02f, 0.93f, 0.98f, 0.99f, TextAlignmentOptions.Left);
            TMP_Text customer = Text("Customer", hud, 40, 0.02f, 0.80f, 0.55f, 0.92f, TextAlignmentOptions.Left);
            TMP_Text supplies = Text("Supplies", hud, 30, 0.58f, 0.80f, 0.98f, 0.92f, TextAlignmentOptions.Right);
            TMP_Text log = Text("Log", hud, 30, 0.02f, 0.30f, 0.48f, 0.79f, TextAlignmentOptions.TopLeft);
            TMP_Text end = Text("EndText", hud, 56, 0.1f, 0.4f, 0.9f, 0.7f, TextAlignmentOptions.Center);
            end.color = new Color(1f, 0.9f, 0.4f);

            // Tool buttons.
            RectTransform toolBar = RegisterSceneBuilder.NewRect("ToolBar", hud, 0.02f, 0.14f, 0.98f, 0.27f);
            var toolRow = toolBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            toolRow.spacing = 12; toolRow.childForceExpandWidth = true; toolRow.childForceExpandHeight = true;
            AddButton(toolBar, "Salamin\nMirror", tools.UseMirror);
            AddButton(toolBar, "Flashlight", tools.UseFlashlight);
            AddButton(toolBar, "Bombilya\nBulb", tools.UseShadow);
            AddButton(toolBar, "Bawang\nGarlic", tools.UseGarlic);
            AddButton(toolBar, "Asin\nSalt", tools.UseSalt);
            AddButton(toolBar, "Pera\nMoney", tools.UseMoneyCheck);

            // Serve / refuse.
            RectTransform decideBar = RegisterSceneBuilder.NewRect("DecideBar", hud, 0.02f, 0.02f, 0.98f, 0.12f);
            var decideRow = decideBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            decideRow.spacing = 30; decideRow.childForceExpandWidth = true; decideRow.childForceExpandHeight = true;
            AddButton(decideBar, "Ibenta / Serve", decisions.Serve);
            AddButton(decideBar, "Wala po / Refuse", decisions.Refuse);

            RegisterSceneBuilder.SetRef(nightHud, "spawner", spawner);
            RegisterSceneBuilder.SetRef(nightHud, "decisions", decisions);
            RegisterSceneBuilder.SetRef(nightHud, "tools", tools);
            RegisterSceneBuilder.SetRef(nightHud, "statusText", status);
            RegisterSceneBuilder.SetRef(nightHud, "customerText", customer);
            RegisterSceneBuilder.SetRef(nightHud, "suppliesText", supplies);
            RegisterSceneBuilder.SetRef(nightHud, "logText", log);
            RegisterSceneBuilder.SetRef(nightHud, "endText", end);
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
            UnityEventTools.AddPersistentListener(b.onClick, action);
        }
    }
}
