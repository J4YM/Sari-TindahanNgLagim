using System;
using System.Collections.Generic;
using TMPro;
using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine.UI;

namespace Tindahan.Game
{
    /// <summary>
    /// The shop before a night: buy flashlight batteries, garlic and salt with the store's cash.
    /// Choosing with - and + only fills a basket; nothing is paid until the store is opened.
    /// Built from code like the Settings page, so no scene setup is needed. The rules are in SupplyRules.
    /// </summary>
    public class SupplyShopScreen : OverlayScreen
    {
        private GameManager gm;
        private readonly Dictionary<SupplySO, int> basket = new Dictionary<SupplySO, int>();

        // The only way out is the button, so a stray Escape / back press cannot skip the shop.
        protected override bool ClosesWithEscape => false;

        public static void Open(GameManager gm, Action onDone)
        {
            var screen = Create<SupplyShopScreen>(null, onDone);
            screen.gm = gm;
            screen.Build();
        }

        // Redraws the page after every press, so the numbers are always current.
        private void Build()
        {
            for (int i = page.childCount - 1; i >= 0; i--)
            {
                page.GetChild(i).gameObject.SetActive(false);
                Destroy(page.GetChild(i).gameObject);
            }

            int cash = gm.State.CashCentavos;
            int total = SupplyRules.BasketTotal(basket);

            Label(page, UiText.Get(K.ShopTitle), 0.05f, 0.86f, 0.95f, 0.98f, 70f);
            Label(page, UiText.Get(K.ShopCash, Money.Format(cash)), 0.05f, 0.77f, 0.95f, 0.85f, 52f);

            // One row for each supply, from the top down.
            float y = 0.59f;
            foreach (SupplySO supply in gm.Database.supplies)
            {
                if (supply == null) continue;
                Row(supply, y, canAddMore: total + supply.priceCentavos <= cash);
                y -= 0.17f;
            }

            Label(page, UiText.Get(K.ShopTotal, Money.Format(total), Money.Format(cash - total)),
                  0.05f, 0.16f, 0.95f, 0.23f, 44f);
            WoodButton(page, UiText.Get(K.ShopOpen), 0.25f, 0.03f, 0.75f, 0.14f, () =>
            {
                gm.BuySupplies(basket);
                Close();   // runs onDone: the night goes on
            });
        }

        // Name, price and what you have on the left; - quantity + on the right.
        private void Row(SupplySO supply, float y, bool canAddMore)
        {
            basket.TryGetValue(supply, out int count);

            Label(page, UiText.Get(K.ShopItem, supply.Name(Filipino), Money.Format(supply.priceCentavos), supply.usesPerPurchase),
                  0.05f, y + 0.07f, 0.58f, y + 0.15f, 46f, TextAlignmentOptions.MidlineLeft);
            Label(page, UiText.Get(K.ShopHave, gm.Supplies.Uses(supply.tool)),
                  0.05f, y, 0.58f, y + 0.065f, 32f, TextAlignmentOptions.MidlineLeft);

            Button less = WoodButton(page, "-", 0.60f, y, 0.72f, y + 0.15f, () => Change(supply, count - 1));
            less.interactable = count > 0;
            Label(page, count.ToString(), 0.73f, y, 0.81f, y + 0.15f, 56f);
            Button more = WoodButton(page, "+", 0.82f, y, 0.94f, y + 0.15f, () => Change(supply, count + 1));
            more.interactable = canAddMore;
        }

        private void Change(SupplySO supply, int count)
        {
            basket[supply] = count;
            Build();
        }
    }
}
