using Tindahan.Customers;
using Tindahan.Data;
using Tindahan.Loc;
using UnityEngine;

namespace Tindahan.Game
{
    /// <summary>
    /// The small "buy more?" box shown when the player taps a tool that has run out during a night.
    /// The game is paused while it is open. The rules are in NightRestock.
    /// </summary>
    public class RestockPrompt : OverlayScreen
    {
        /// <summary>
        /// Opens the box if this tool is a supply that has run out and can still be bought tonight.
        /// False means there is nothing to offer, and the tool behaves as usual.
        /// </summary>
        public static bool TryOffer(DetectTool tool)
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.State.Restock.CanOffer(gm.Supplies, tool)) return false;

            SupplySO supply = gm.Database.supplies.Find(s => s != null && s.tool == tool);
            if (supply == null) return false;

            var screen = Create<RestockPrompt>(null, () => Time.timeScale = 1f);
            screen.Build(gm, supply);
            Time.timeScale = 0f;
            return true;
        }

        private void Build(GameManager gm, SupplySO supply)
        {
            int cash = gm.State.CashCentavos;
            Label(page, UiText.Get(K.RestockTitle, supply.Name(Filipino)), 0.05f, 0.76f, 0.95f, 0.92f, 70f);
            Label(page, UiText.Get(K.RestockOffer, Money.Format(supply.priceCentavos), supply.usesPerPurchase),
                  0.05f, 0.6f, 0.95f, 0.72f, 52f);
            Label(page, UiText.Get(K.ShopCash, Money.Format(cash)), 0.05f, 0.48f, 0.95f, 0.57f, 44f);
            Label(page, UiText.Get(K.RestockLeft, gm.State.Restock.Left(supply.tool), NightRestock.PurchasesPerItem),
                  0.05f, 0.37f, 0.95f, 0.46f, 40f);

            var buy = WoodButton(page, UiText.Get(K.RestockBuy), 0.12f, 0.1f, 0.47f, 0.28f, () =>
            {
                gm.State.Restock.TryBuy(gm.State, gm.Supplies, supply);
                Close();
            });
            buy.interactable = cash >= supply.priceCentavos;
            WoodButton(page, UiText.Get(K.RestockNo), 0.53f, 0.1f, 0.88f, 0.28f, Close);
        }
    }
}
