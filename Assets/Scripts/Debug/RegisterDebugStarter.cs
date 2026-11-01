using System.Collections.Generic;
using Tindahan.Data;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Debugging
{
    /// <summary>
    /// Test helper so you can try the cash register before the real OrderGenerator exists.
    /// Builds a random order from the ContentDatabase and pays with the smallest legal bill that covers it.
    /// Put it in the scene and call NewSale() from a button (or it runs once at Start).
    /// </summary>
    public class RegisterDebugStarter : MonoBehaviour
    {
        [SerializeField] private ContentDatabase database;
        [SerializeField] private CashRegister register;
        [SerializeField, Min(1)] private int night = 1;
        [SerializeField, Min(1)] private int maxItems = 3;
        [SerializeField] private bool startOnPlay = true;

        private void Start()
        {
            if (startOnPlay) NewSale();
        }

        public void NewSale()
        {
            Order order = BuildOrder();
            if (order == null) return;
            register.BeginSale(order, BuildPayment(order.TotalDue));
        }

        private Order BuildOrder()
        {
            if (database == null || register == null)
            {
                Debug.LogError("RegisterDebugStarter needs its Database and Register fields assigned in the Inspector.", this);
                return null;
            }

            var available = new List<ProductSO>();
            foreach (ProductSO p in database.products)
                if (p != null && p.IsAvailableOnNight(night)) available.Add(p);

            if (available.Count == 0)
            {
                Debug.LogWarning("No products available. Run Tindahan > Generate Seed Data.");
                return null;
            }

            var order = new Order();
            int lineCount = Random.Range(1, maxItems + 1);
            for (int i = 0; i < lineCount; i++)
            {
                ProductSO product = available[Random.Range(0, available.Count)];
                int qty = product.isTingi ? Random.Range(1, 6) : Random.Range(1, 3);
                bool takeOut = product.depositCentavos > 0 && Random.value < 0.5f;
                order.Add(product, qty, takeOut);
            }
            return order;
        }

        /// <summary>Smallest single legal bill that covers the total; stack the biggest bill if none does.</summary>
        private MoneyTray BuildPayment(int totalDue)
        {
            var bills = new List<DenominationSO>();
            foreach (DenominationSO d in database.denominations)
                if (d != null && d.isLegal && d.kind == DenominationKind.Bill) bills.Add(d);
            bills.Sort((a, b) => a.valueCentavos.CompareTo(b.valueCentavos));

            var tray = new MoneyTray();
            foreach (DenominationSO bill in bills)
            {
                if (bill.valueCentavos >= totalDue) { tray.Add(bill); return tray; }
            }

            DenominationSO biggest = bills[bills.Count - 1];
            while (tray.TotalCentavos < totalDue) tray.Add(biggest);
            return tray;
        }
    }
}
