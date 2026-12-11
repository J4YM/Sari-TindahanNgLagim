using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.UI;

namespace Tindahan.Register
{
    /// <summary>One receipt row: quantity and name on the left, price of each on the right. The player does the math.</summary>
    public class OrderItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text priceLabel;
        [SerializeField] private LayoutElement layout;
        [SerializeField, Tooltip("Row height for one line of text.")] private float rowHeight = 60f;
        [SerializeField, Tooltip("Row height when a deposit line is added.")] private float depositRowHeight = 96f;

        public void Setup(OrderLine line)
        {
            if (line == null || label == null || priceLabel == null) return;

            label.text = UiText.Get(K.RegItem, line.Qty, line.Product.productName);

            // The deposit sits under the price, so all the money on the receipt is in one column.
            string price = UiText.Get(K.RegEach, Money.Format(line.UnitPrice));
            bool deposit = line.TakeOutBottle && line.Product.depositCentavos > 0;
            if (deposit) price += "\n" + UiText.Get(K.RegDeposit, Money.Format(line.Product.depositCentavos));
            priceLabel.text = price;

            if (layout != null) layout.preferredHeight = deposit ? depositRowHeight : rowHeight;
        }
    }
}
