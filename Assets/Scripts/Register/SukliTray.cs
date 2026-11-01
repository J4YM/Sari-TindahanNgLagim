using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Tindahan.Data;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Tindahan.Register
{
    /// <summary>
    /// The "sukli" (change) tray. Drop coins and bills here. It keeps a MoneyTray with what the
    /// player gave and shows a text summary. Undo and Clear buttons fix mistakes before pressing Give.
    /// </summary>
    public class SukliTray : MonoBehaviour, IDropHandler
    {
        [SerializeField] private TMP_Text summaryText;
        [SerializeField, Tooltip("Show the running total? Turn off on harder nights so the player must add it up.")]
        private bool showRunningTotal = true;

        /// <summary>What the player has put in the tray so far.</summary>
        public MoneyTray Tray { get; } = new MoneyTray();

        public event Action Changed;

        // Order the pieces were dropped, so Undo removes the newest first.
        private readonly List<DenominationSO> history = new List<DenominationSO>();

        private void OnEnable() => Refresh();

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null) return;
            CashTrayItem item = eventData.pointerDrag.GetComponent<CashTrayItem>();
            if (item == null || item.Denomination == null) return;

            Tray.Add(item.Denomination);
            history.Add(item.Denomination);
            Refresh();
        }

        /// <summary>Button: remove the last piece dropped.</summary>
        public void UndoLast()
        {
            if (history.Count == 0) return;
            Tray.RemoveOne(history[history.Count - 1]);
            history.RemoveAt(history.Count - 1);
            Refresh();
        }

        /// <summary>Button, and called when a new sale starts: empty the tray.</summary>
        public void Clear()
        {
            Tray.Clear();
            history.Clear();
            Refresh();
        }

        private void Refresh()
        {
            if (summaryText != null)
            {
                var sb = new StringBuilder();
                foreach (KeyValuePair<DenominationSO, int> pair in Tray.Counts)
                    sb.AppendLine($"{pair.Key.label} x{pair.Value}");
                if (showRunningTotal)
                    sb.Append(Money.Format(Tray.TotalCentavos));
                summaryText.text = sb.ToString();
            }
            Changed?.Invoke();
        }
    }
}
