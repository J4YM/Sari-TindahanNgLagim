using UnityEngine;

namespace Tindahan.Data
{
    /// <summary>
    /// Base class for every static-content ScriptableObject.
    /// It owns a GUID so save files can point to content without caring about asset names or paths.
    /// </summary>
    public abstract class ContentSO : ScriptableObject
    {
        [SerializeField, HideInInspector] private string guid;

        /// <summary>Stable unique id. Save rows store this value.</summary>
        public string Guid => guid;

        // Runs in the Editor whenever the asset is created or edited.
        protected virtual void OnValidate() => EnsureGuid();

        /// <summary>Generate the id once. It never changes afterwards, even if you rename the asset.</summary>
        public void EnsureGuid()
        {
            if (!string.IsNullOrEmpty(guid)) return;
            guid = System.Guid.NewGuid().ToString("N");
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }
}
