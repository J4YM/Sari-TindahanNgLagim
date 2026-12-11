using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Register
{
    /// <summary>
    /// Shows the customer's items and money, and the result at the end.
    /// The keypad (KeypadUI) handles all typing. This class only listens to CashRegister
    /// events; it contains no math.
    /// </summary>
    public class CashRegisterUI : MonoBehaviour
    {
        [Header("Logic")]
        [SerializeField] private CashRegister register;

        [Header("Panels")]
        [SerializeField, Tooltip("Optional: shown when a sale starts (the night scene hides the register between customers).")]
        private GameObject registerPanel;
        [SerializeField] private GameObject feedbackPanel;  // shown after the sale

        [Header("Order items")]
        [SerializeField] private Transform itemContainer;
        [SerializeField] private OrderItemView itemPrefab;

        [Header("Text")]
        [SerializeField, Tooltip("The customer's bayad, shown from the start of the sale.")]
        private TMP_Text tenderedText;
        [SerializeField] private TMP_Text feedbackText;

        [Header("Pictures of the money (optional)")]
        [SerializeField, Tooltip("The coins and bills the customer paid with.")] private MoneyRowView tenderedMoney;
        [SerializeField, Tooltip("The correct change, shown after the sale.")] private MoneyRowView changeMoney;
        [SerializeField] private TMP_Text changeLabel;
        [SerializeField] private Color correctColor = new Color(0.4f, 0.9f, 0.4f);
        [SerializeField] private Color wrongColor = new Color(1f, 0.4f, 0.4f);

        /// <summary>True while the register screen covers the view of the store.</summary>
        public bool IsOpen => registerPanel != null && registerPanel.activeSelf;

        private void OnEnable()
        {
            register.SaleStarted += OnSaleStarted;
            register.SaleCompleted += OnSaleCompleted;
        }

        private void OnDisable()
        {
            register.SaleStarted -= OnSaleStarted;
            register.SaleCompleted -= OnSaleCompleted;
        }

        private void OnSaleStarted(Order order)
        {
            if (registerPanel != null) registerPanel.SetActive(true);
            feedbackPanel.SetActive(false);

            // The customer drops their money on the counter right away.
            if (tenderedText != null)
                tenderedText.text = UiText.Get(K.RegPaid, Money.Format(register.Current.Tendered.TotalCentavos));

            if (tenderedMoney != null) tenderedMoney.Show(register.Current.Tendered);
            Tindahan.Game.Tutorial.ShowNow("register");   // the first sale ever explains the register

            // Replace last customer's items with this order's items.
            foreach (Transform child in itemContainer) Destroy(child.gameObject);
            foreach (OrderLine line in order.Lines)
                Instantiate(itemPrefab, itemContainer).Setup(line);
        }

        private void OnSaleCompleted(SaleResult result)
        {
            string message = result.GetFeedback();
            feedbackText.text = message;
            feedbackText.color = result.TotalCorrect && result.ChangeCorrect ? correctColor : wrongColor;
            feedbackPanel.SetActive(true);
            ShowCorrectChange(result);
        }

        // Draws the right change as real coins and bills (the fewest pieces), so the player sees what it should have been.
        private void ShowCorrectChange(SaleResult result)
        {
            if (changeMoney == null) return;
            changeMoney.Clear();
            if (changeLabel != null) changeLabel.text = "";

            var gm = Tindahan.Game.GameManager.Instance;
            if (gm == null || gm.Database == null || result.ChangeExpected <= 0) return;

            var legal = new System.Collections.Generic.List<DenominationSO>();
            foreach (DenominationSO d in gm.Database.denominations)
                if (d != null && d.isLegal && d.valueCentavos > 0) legal.Add(d);
            legal.Sort((a, b) => b.valueCentavos.CompareTo(a.valueCentavos));

            var tray = new MoneyTray();
            int left = result.ChangeExpected;
            foreach (DenominationSO d in legal)
                while (left >= d.valueCentavos && tray.Counts.Count < 40) { tray.Add(d); left -= d.valueCentavos; }

            changeMoney.Show(tray);
            if (changeLabel != null)
                changeLabel.text = (UiText.CurrentLanguage == UiText.Filipino ? "Tamang sukli: " : "Correct change: ") + Money.Format(result.ChangeExpected);
        }
    }
}
