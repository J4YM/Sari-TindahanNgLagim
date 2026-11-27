using TMPro;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Tindahan.Register
{
    /// <summary>
    /// One item on the counter. It always shows the name and quantity; tapping it reveals
    /// the unit price, so the player has to look each price up and do the math.
    /// </summary>
    public class OrderItemView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private TMP_Text label;

        private OrderLine line;
        private bool priceShown;

        public void Setup(OrderLine orderLine)
        {
            line = orderLine;
            priceShown = false;
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            priceShown = true;
            Refresh();
        }

        private void Refresh()
        {
            if (line == null || label == null) return;

            string text = UiText.Get(K.RegItem, line.Qty, line.Product.productName);
            if (priceShown)
            {
                text += "\n" + UiText.Get(K.RegEach, Money.Format(line.UnitPrice));
                if (line.TakeOutBottle && line.Product.depositCentavos > 0)
                    text += "\n" + UiText.Get(K.RegDeposit, Money.Format(line.Product.depositCentavos));
            }
            else
            {
                text += "\n" + UiText.Get(K.RegTapForPrice);
            }
            label.text = text;
        }
    }
}
