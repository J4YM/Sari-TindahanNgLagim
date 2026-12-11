using System.Collections.Generic;
using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>
    /// One asset that lists all static content, so code can find anything by GUID.
    /// Create it once (Assets > Create > Tindahan > Content Database), then use
    /// "Collect All Content" in its Inspector menu (the three dots) to fill the lists.
    /// </summary>
    [CreateAssetMenu(menuName = "Tindahan/Content Database", fileName = "ContentDatabase")]
    public class ContentDatabase : ScriptableObject
    {
        public List<CategorySO> categories = new List<CategorySO>();
        public List<ProductSO> products = new List<ProductSO>();
        public List<DenominationSO> denominations = new List<DenominationSO>();
        public List<NightSO> nights = new List<NightSO>();
        public List<EndingSO> endings = new List<EndingSO>();
        public List<TellSO> tells = new List<TellSO>();
        public List<CreatureSO> creatures = new List<CreatureSO>();
        public List<ArchetypeSO> archetypes = new List<ArchetypeSO>();
        public List<CustomerTemplateSO> customerTemplates = new List<CustomerTemplateSO>();
        public List<DialogueLineSO> dialogueLines = new List<DialogueLineSO>();
        public List<SupplySO> supplies = new List<SupplySO>();

        // Built on first lookup. Not saved.
        private Dictionary<string, ContentSO> byGuid;

        /// <summary>Find content by GUID. Returns null if missing or the wrong type.</summary>
        public T Get<T>(string guid) where T : ContentSO
        {
            if (string.IsNullOrEmpty(guid)) return null;
            if (byGuid == null) BuildLookup();
            byGuid.TryGetValue(guid, out ContentSO found);
            return found as T;
        }

        /// <summary>Call after changing the lists at runtime or in tests.</summary>
        public void BuildLookup()
        {
            byGuid = new Dictionary<string, ContentSO>();
            Add(categories); Add(products); Add(denominations); Add(nights); Add(endings);
            Add(tells); Add(creatures); Add(archetypes); Add(customerTemplates); Add(dialogueLines); Add(supplies);
        }

        private void Add<T>(List<T> list) where T : ContentSO
        {
            foreach (T item in list)
            {
                if (item == null) continue;
                if (string.IsNullOrEmpty(item.Guid))
                {
                    Debug.LogWarning($"{item.name} has no GUID yet. Select it in the Editor once.", item);
                    continue;
                }
                if (byGuid.ContainsKey(item.Guid))
                {
                    // Happens when an asset was duplicated: the copy keeps the old GUID.
                    Debug.LogWarning($"Duplicate GUID on {item.name}. Delete and re-create it.", item);
                    continue;
                }
                byGuid.Add(item.Guid, item);
            }
        }

        private void OnEnable() => byGuid = null;

#if UNITY_EDITOR
        /// <summary>Editor helper: scans the project and fills every list.</summary>
        [ContextMenu("Collect All Content")]
        private void CollectAll()
        {
            Collect(categories); Collect(products); Collect(denominations); Collect(nights);
            Collect(endings); Collect(tells); Collect(creatures); Collect(archetypes);
            Collect(customerTemplates); Collect(dialogueLines); Collect(supplies);
            byGuid = null;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log("ContentDatabase: collected all content.", this);
        }

        private static void Collect<T>(List<T> list) where T : ContentSO
        {
            list.Clear();
            foreach (string id in UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(id);
                T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(asset);
            }
        }
#endif
    }
}
