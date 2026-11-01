using System;
using UnityEngine;

namespace Tindahan.Register
{
    /// <summary>
    /// The scene-side owner of the current sale. It wraps a RegisterSession, times the player,
    /// and tells the UI what happened through events. All the math rules live in RegisterSession.
    /// </summary>
    public class CashRegister : MonoBehaviour
    {
        /// <summary>A new sale started (show the items).</summary>
        public event Action<Order> SaleStarted;
        /// <summary>The phase changed (e.g. total entered, show the customer's money).</summary>
        public event Action<RegisterPhase> PhaseChanged;
        /// <summary>The sale ended; the result says what was right or wrong.</summary>
        public event Action<SaleResult> SaleCompleted;

        public RegisterSession Current { get; private set; }

        private float startTime;

        /// <summary>Call when a customer places an order and will pay with `tendered`.</summary>
        public void BeginSale(Order order, MoneyTray tendered)
        {
            Current = new RegisterSession(order, tendered);
            startTime = Time.unscaledTime; // unscaled: keeps counting even if time scale changes
            SaleStarted?.Invoke(order);
            PhaseChanged?.Invoke(Current.Phase);
        }

        /// <summary>Called by the keypad when the player presses OK.</summary>
        public void SubmitTotal(int centavos)
        {
            if (Current == null || Current.Phase != RegisterPhase.EnteringTotal) return;
            Current.SubmitTotal(centavos);
            PhaseChanged?.Invoke(Current.Phase);
        }

        /// <summary>Called by the keypad when the player types the sukli and presses OK.</summary>
        public void GiveChange(int changeCentavos)
        {
            if (Current == null || Current.Phase != RegisterPhase.MakingChange) return;
            SaleResult result = Current.GiveChange(changeCentavos, Time.unscaledTime - startTime);
            PhaseChanged?.Invoke(Current.Phase);
            SaleCompleted?.Invoke(result);
        }

        /// <summary>Called with a coin-and-bill tray (the drag-and-drop version).</summary>
        public void GiveChange(MoneyTray given)
        {
            if (Current == null || Current.Phase != RegisterPhase.MakingChange) return;
            SaleResult result = Current.GiveChange(given, Time.unscaledTime - startTime);
            PhaseChanged?.Invoke(Current.Phase);
            SaleCompleted?.Invoke(result);
        }
    }
}
