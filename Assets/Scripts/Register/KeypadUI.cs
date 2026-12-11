using System.Text;
using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Register
{
    /// <summary>
    /// The one number pad the player uses for the whole sale.
    ///   1) type the TOTAL, press OK
    ///   2) type the SUKLI (change), press OK  -> the sale is done
    /// Works with mouse and touch because it only uses normal UI Buttons.
    /// Hook each button's OnClick to Press() with its text:
    /// "0".."9", ".", "C" (clear), "<" (backspace), "OK" (submit).
    /// </summary>
    public class KeypadUI : MonoBehaviour
    {
        [SerializeField] private CashRegister register;
        [SerializeField] private TMP_Text display;
        [SerializeField, Tooltip("Says what the player is typing now: Total or Sukli.")]
        private TMP_Text promptText;
        [SerializeField, Tooltip("Longest text the player can type, e.g. 1234.50")]
        private int maxLength = 8;

        private readonly StringBuilder buffer = new StringBuilder();

        private void OnEnable()
        {
            register.PhaseChanged += OnPhaseChanged;
            Clear();
        }

        private void OnDisable() => register.PhaseChanged -= OnPhaseChanged;

        /// <summary>Each step starts with an empty display and a new prompt.</summary>
        private void OnPhaseChanged(RegisterPhase phase)
        {
            Clear();
            if (promptText == null) return;
            switch (phase)
            {
                case RegisterPhase.EnteringTotal: promptText.text = "1. " + UiText.Get(K.RegPromptTotal); break;
                case RegisterPhase.MakingChange: promptText.text = "2. " + UiText.Get(K.RegPromptChange); break;
                default: promptText.text = ""; break;
            }
        }

        /// <summary>Wire this to every key button, passing the key as the string argument.</summary>
        public void Press(string key)
        {
            switch (key)
            {
                case "C": Clear(); return;
                case "<": Backspace(); return;
                case "OK": Submit(); return;
                case ".":
                    if (buffer.ToString().Contains(".")) return; // only one decimal point
                    break;
            }

            bool isDigit = key.Length == 1 && key[0] >= '0' && key[0] <= '9';
            if ((isDigit || key == ".") && buffer.Length < maxLength)
            {
                buffer.Append(key);
                Refresh();
            }
        }

        private void Backspace()
        {
            if (buffer.Length > 0) buffer.Length -= 1;
            Refresh();
        }

        private void Clear()
        {
            buffer.Clear();
            Refresh();
        }

        private void Submit()
        {
            // Money.TryParse turns "37.5" into 3750 centavos (no floats).
            if (register.Current == null || !Money.TryParse(buffer.ToString(), out int centavos)) return;

            // The register ignores input at the wrong time, so only the matching call does anything.
            if (register.Current.Phase == RegisterPhase.EnteringTotal) register.SubmitTotal(centavos);
            else if (register.Current.Phase == RegisterPhase.MakingChange) register.GiveChange(centavos);
        }

        private void Refresh()
        {
            if (display != null)
                display.text = Money.PesoSign + (buffer.Length == 0 ? "0" : buffer.ToString());
        }
    }
}
