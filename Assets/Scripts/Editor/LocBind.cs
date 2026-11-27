using System;
using Tindahan.Loc;
using TMPro;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace Tindahan.EditorTools
{
    /// <summary>
    /// Makes a label in a generated scene follow the language: adds Unity's LocalizeStringEvent, points it at
    /// a key in the "UI" table, and connects it to the text. Change language at runtime and the label updates.
    /// The label's text is also set to the Filipino version, so the saved scene looks right in the Editor.
    /// </summary>
    public static class LocBind
    {
        public static TMP_Text Bind(TMP_Text text, string key)
        {
            var lse = text.GetComponent<LocalizeStringEvent>();
            if (lse == null) lse = text.gameObject.AddComponent<LocalizeStringEvent>();
            lse.StringReference = new LocalizedString(K.TableName, key);

            // Clear old connections so running a builder twice never stacks listeners.
            for (int i = lse.OnUpdateString.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(lse.OnUpdateString, i);

            // The text setter has no C# method-group name, so the delegate is built by name.
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(lse.OnUpdateString, setText);

            // Without this the connection only works in Play mode.
            lse.OnUpdateString.SetPersistentListenerState(
                lse.OnUpdateString.GetPersistentEventCount() - 1, UnityEventCallState.EditorAndRuntime);

            UiText.Initialize();
            text.text = UiText.GetIn(UiText.Filipino, key);
            return text;
        }

        /// <summary>Binds the label inside a button.</summary>
        public static Button Bind(Button button, string key)
        {
            Bind(button.GetComponentInChildren<TMP_Text>(), key);
            return button;
        }
    }
}
