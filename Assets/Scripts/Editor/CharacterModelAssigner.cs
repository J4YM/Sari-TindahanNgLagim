using UnityEditor;
using UnityEngine;
using Tindahan.Data;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// One-click tool: finds the imported character .glb files and assigns them
    /// to the matching ArchetypeSO (humans) and CreatureSO (monsters).
    /// Run it AFTER the glTFast package has installed and the .glb files have imported.
    /// </summary>
    public static class CharacterModelAssigner
    {
        private const string HumanFolder = "Assets/Art/Characters/";
        private const string MonsterFolder = "Assets/Art/FolkloreCharacters/";

        [MenuItem("Tindahan/Assign Character Models")]
        public static void Assign()
        {
            int count = 0;
            // Archetype asset name -> glb file name (without .glb)
            count += AssignArchetype("AlingNena", "AlingNena3d");
            count += AssignArchetype("CallCenter", "CallCenterWorker3d");
            count += AssignArchetype("Lola", "Lola3d");
            count += AssignArchetype("Student", "Student3d");
            count += AssignArchetype("Tambay", "Tambay3d");
            count += AssignArchetype("TricycleDriver", "TricycleDriver3d");
            // The kid look is shared by the errand kid, the scared kid and the Tiyanak's disguise.
            count += AssignArchetype("KidErrand", "KidStudent3d");

            count += AssignCreature("Aswang", "Aswang3d");
            count += AssignCreature("Manananggal", "Manananggal3d");
            count += AssignCreature("Tikbalang", "Tikbalang3d");
            count += AssignCreature("Duwende", "Duwende3d");
            count += AssignCreature("WhiteLady", "WhiteLady3d");
            count += AssignCreature("Mangkukulam", "Witch3d");
            count += AssignCreature("Kapre", "Kapre3d");
            count += AssignCreature("Tiyanak", "Tyanak3d");

            // Money pictures -> DenominationSO.sprite (used by the cash tray).
            int money = 0;
            money += AssignMoney("Coin1", "Coin1");
            money += AssignMoney("Coin5", "Coin5");
            money += AssignMoney("Coin10", "Coin10");
            money += AssignMoney("Bill20", "Bill20");
            money += AssignMoney("Bill50", "Bill50");
            money += AssignMoney("Bill100", "Bill100");
            money += AssignMoney("Bill200", "Bill200");
            money += AssignMoney("Bill500", "Bill500");
            money += AssignMoney("Bill1000", "Bill1000");

            AssetDatabase.SaveAssets();
            Debug.Log("[CharacterModelAssigner] Assigned " + count + " models and " + money + " money sprites.");
        }

        private const string MoneyFolder = "Assets/Art/Money/";

        private static int AssignMoney(string denomKey, string file)
        {
            string path = MoneyFolder + file + ".png";
            ArtImport.MakeSprite(path);
            var so = AssetDatabase.LoadAssetAtPath<DenominationSO>("Assets/Data/Denominations/Denom_" + denomKey + ".asset");
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (so == null || sprite == null) { Debug.LogWarning("Missing denomination or sprite for " + denomKey); return 0; }
            so.sprite = sprite;
            EditorUtility.SetDirty(so);
            return 1;
        }

        private static int AssignArchetype(string key, string glb)
        {
            var so = AssetDatabase.LoadAssetAtPath<ArchetypeSO>("Assets/Data/Archetypes/Archetype_" + key + ".asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(HumanFolder + glb + ".glb");
            if (so == null || model == null) { Debug.LogWarning("Missing archetype or model for " + key); return 0; }
            so.model = model;
            EditorUtility.SetDirty(so);
            return 1;
        }

        private static int AssignCreature(string key, string glb)
        {
            var so = AssetDatabase.LoadAssetAtPath<CreatureSO>("Assets/Data/Creatures/Creature_" + key + ".asset");
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MonsterFolder + glb + ".glb");
            if (so == null || model == null) { Debug.LogWarning("Missing creature or model for " + key); return 0; }
            so.model = model;
            // Sizes: Tikbalang is tall; the Manananggal is only a floating torso, so it hovers at eye level.
            // The Duwende is tiny, so it is lifted until its face shows in the window.
            so.modelHeight = key == "Tikbalang" ? 2.4f : key == "Manananggal" ? 1f : key == "Duwende" ? 0.9f
                           : key == "WhiteLady" ? 1.8f : key == "Mangkukulam" ? 1.6f : key == "Kapre" ? 2.7f
                           : key == "Tiyanak" ? 0.7f : 2f;
            // The small ones are lifted until their face shows in the window.
            so.modelFloatHeight = key == "Manananggal" ? 0.9f : key == "Duwende" ? 0.7f : key == "Tiyanak" ? 0.8f : 0f;
            EditorUtility.SetDirty(so);
            return 1;
        }
    }
}
