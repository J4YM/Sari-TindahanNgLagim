using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Register
{
    /// <summary>One item on the counter: name, quantity and the price of each. The player does the math.</summary>
    public class OrderItemView : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;

        public void Setup(OrderLine line)
        {
            if (line == null || label == null) return;

            string text = UiText.Get(K.RegItem, line.Qty, line.Product.productName);
            text += "\n" + UiText.Get(K.RegEach, Money.Format(line.UnitPrice));
            if (line.TakeOutBottle && line.Product.depositCentavos > 0)
                text += "\n" + UiText.Get(K.RegDeposit, Money.Format(line.Product.depositCentavos));
            label.text = text;
        }
    }
}
