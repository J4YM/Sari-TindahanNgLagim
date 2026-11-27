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
        [SerializeField] private Color correctColor = new Color(0.4f, 0.9f, 0.4f);
        [SerializeField] private Color wrongColor = new Color(1f, 0.4f, 0.4f);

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
        }
    }
}
