# Design: Supply Shop and Extra Goods

Date: 2026-12-11. Status: waiting for approval.

## Why

Cash is only a number on screen. This gives it a use: before a night, the player spends the store's earnings on
protection (like the shop in Phasmophobia) or invests it in extra goods to earn more. It also brings back the
flashlight battery.

**Goals:** a real "safety or profit?" choice; more mental-math context (puhunan and tubo); no night that is
impossible because the player is broke.

**Not goals:** full inventory for every product, items selling out, spoilage, discounts or haggling.

## Approaches considered

| Approach | Trade-off | Result |
|---|---|---|
| A. Full inventory: buy every product, it can sell out | Realistic, but much more work, a bad purchase can ruin a night, and restocking would eat the supply money | Rejected |
| B. Basics never run out; optional extra goods can be bought | Gives the choice without breaking orders or the math curriculum | **Chosen** |
| C. Supplies only | Smallest, but no stock buying | Becomes phase 1 of B |

## Phase 1: Supply shop

### Supplies

| Supply | Price | One purchase gives | Free minimum each night | New run starts with |
|---|---|---|---|---|
| Battery (flashlight) | ₱15 | 2 uses | 2 uses | 2 uses |
| Garlic | ₱5 | 1 use | 1 use | 2 uses |
| Salt | ₱10 | 2 uses | 1 use | 2 uses |

Mirror, bulb shadow, money check and the inside-out shirt stay free and unlimited.

### Rules

- A new run starts with **₱100** from Lola Sari's tin, and the starting supplies above.
- Unused uses carry over to the next night.
- When a night starts, any supply below its free minimum is topped up to it (Lola Sari's cupboard). It never adds
  on top of what the player already has.
- A flash with 0 uses left does nothing: the switch clicks, no beam appears, no patience is lost, and a message says
  the battery is empty.
- Using salt or garlic as a counter costs one use, the same as using it to detect (one use does both, as now).
- Running out **during** a night is allowed and is the risk the player takes. The HUD shows what is left.

### When the shop appears

- Story: before Nights 2 to 5. Night 1 has no shop, so the first night stays focused on learning.
- Endless Night: before every night, including the first.
- Order: results screen, fade, **shop**, Lola Sari's note, night.

### Shop screen

One panel: cash at the top; one row per supply showing price, what it gives, how many you have, and **- / +**
buttons; the basket total and cash left at the bottom; one button, **Buksan ang tindahan** (open the store).
Nothing is spent until that button is pressed, so a mis-tap can be undone. **+** is disabled when the player cannot
afford it. Large buttons for phones.

### Saving

- Supply uses are stored in the existing `inventory` table (`run_id`, `product_guid` = the supply's GUID,
  `qty_on_hand` = uses left).
- Buying saves cash and inventory together in one transaction.
- Uses left are saved when the night ends, like cash. Quitting mid-night and pressing Continue replays the night
  with the supplies and cash the player had after shopping.
- Shop spending does not count against the night's earnings on the results screen.
- Saves made before this feature have no supply rows; the free minimums cover them.

### Code

| Part | Change |
|---|---|
| `SupplySO` (new) | Tool, name, price in centavos, uses per purchase, free minimum, starting uses. Listed in `ContentDatabase`, created by `SeedDataGenerator`. |
| `SupplyStock` (new, plain C#) | Uses left per tool; buy, consume, top up. Unit tested. |
| `SupplyShopScreen` (new) | Builds its own UI from code, like the Settings screen, so the Game scene does not need rebuilding. |
| `InspectionTools` | Reads `SupplyStock`; the flashlight is consumed again. |
| `ToolHand` | Checks for charge before showing the beam. |
| `GameFlowController` | Shows the shop before the note; removes the fixed 5 / 3 / 3 restock. |
| `NightState` / `GameManager` | Spend money; give starting capital; load supplies with the run. |
| `SaveService` / `SaveCoordinator` | Save a purchase in one transaction; save uses left at night end. |
| `NightHudView` | Show flashlight uses again (the code that hides it is removed). |
| `UiStrings`, `K`, `Tutorial`, `GameText` | Filipino and English shop text; update the flashlight and How to Play text. |

## Buying more during a night

Tapping a flashlight, garlic or salt that has run out opens a "buy more?" box, and the game pauses. One purchase
costs the shop price and may use money earned that night. Each item can be bought 3 times per night.

If a creature is waiting for garlic or salt that has run out and the player can still pay, they have about 10
seconds to buy before it attacks. Without money or purchases left it attacks as before.

Purchases are saved only when the night ends, so quitting mid-night returns the money. The results screen does
not subtract them from "Earned".

## Phase 2: Extra goods

Built after phase 1 works. Added as a second section of the same shop screen.

| Extra | Buy a bundle | Sells at | Profit if all sold |
|---|---|---|---|
| Yelo (ice) | 10 for ₱20 | ₱3 each | ₱10 |
| Ice candy | 10 for ₱30 | ₱5 each | ₱20 |
| Balut | 6 for ₱78 | ₱18 each | ₱30 |

- The shop shows bundle cost and selling price, not the profit, so the player works it out.
- An extra is only ordered while the player has it in stock. A human order includes one in stock about 60% of the
  time: added as a line if the order is below the night's item limit, otherwise replacing one line. The quantity
  follows the night's math mode and never exceeds the stock left.
- All extras are sold per piece (tingi), so they work on the tingi night.
- Stock goes down when a sale is completed. Leftovers carry over. Nothing spoils.
- Existing products stay always available.

**Code:** `ProductSO` gains `isExtra`, `bundleQty` and `bundlePriceCentavos`; `OrderGenerator` leaves out extras that
are not in stock; stock uses the same `inventory` table.

## Testing

Edit-mode tests: buying (including not enough cash), consuming at zero, free minimum top-up, carry-over through a
save and reload, and in phase 2 that orders never include or exceed unstocked extras. Then one play-through on PC
and one on an Android phone to check the shop buttons.

## Tuning

All prices and amounts are first guesses. A rough estimate from product prices puts total sales across the five
nights near ₱1,000 with 4, 6, 8, 10 and 12 customers per night; check it by playing and adjust the assets. No code
change is needed.
