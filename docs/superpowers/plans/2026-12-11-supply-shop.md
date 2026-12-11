# Supply Shop (Phase 1) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Before a night, the player spends the store's cash on flashlight batteries, garlic and salt, which run out as they are used and carry over between nights.

**Architecture:** Prices and amounts live in three `SupplySO` assets. A plain C# `SupplyStock` holds uses left, shared across nights by `GameManager` like `NightState`, and saved in the existing `inventory` table. The shop is an `OverlayScreen` built from code, so no scene is rebuilt.

**Tech Stack:** Unity 6 (URP), C#, ScriptableObjects, sqlite-net, Unity Localization, NUnit edit-mode tests.

**Spec:** `docs/superpowers/specs/2026-12-11-supply-shop-design.md` (Phase 1 only; extra goods get their own plan).

## Global Constraints

- Money is `int` centavos. Code is beginner-readable with comments and runs on mid-range Android.
- All shop text is in Filipino and English.
- Supplies (price / uses per purchase / free minimum / new run starts with):
  Battery 1500 / 2 / 2 / 2; Garlic 500 / 1 / 1 / 2; Salt 1000 / 2 / 1 / 2.
- A new run starts with 10000 centavos (₱100).
- No shop before story Night 1; a shop before every Endless night.
- Mirror, bulb shadow, money check and shirt stay free and unlimited.
- Do not rebuild or edit scenes.

**Before Task 1:** the working tree holds uncommitted work (Night 2-5 assets, `SeedDataGenerator.cs`, `StoreBuilder.cs`, `StoreProps.cs`, `StoreDecor.prefab`). Ask the owner to commit it, then `git switch -c feature/supply-shop`. Commit only the files each task lists.

**Running tests** (Editor open): `unity command script recompile`, then `unity command test run --mode EditMode`. Run them as separate commands with a timeout.

## Review Focus

- A save made before this feature (no supply rows): loads, and the free minimums apply (Task 2).
- Cash is zero or negative (too much change given): nothing can be bought, the store can still open (Task 2).
- Supply assets missing from `ContentDatabase`: every tool would read 0, so a test must fail (Task 1).
- Quit to menu mid-night, then Continue: supplies and cash are as they were after shopping (Task 3).
- App closed right after buying: the purchase and the cash are both saved, never only one (Task 3).

## Files

| File | Responsibility |
|---|---|
| `Assets/Scripts/Data/SupplySO.cs` (new) | One supply's prices and amounts |
| `Assets/Scripts/Customers/SupplyStock.cs` (new) | Uses left per tool |
| `Assets/Scripts/Customers/SupplyRules.cs` (new) | Starting kit, top-up, basket, buying, save mapping |
| `Assets/Scripts/Game/SupplyShopScreen.cs` (new) | Shop UI only |
| `Assets/Tests/EditMode/SupplyTests.cs` (new) | All tests for the above |

---

### Task 1: Supply content

**Files:**
- Create: `Assets/Scripts/Data/SupplySO.cs`, `Assets/Tests/EditMode/SupplyTests.cs`, `Assets/Data/Supplies/` (generated)
- Modify: `Assets/Scripts/Data/ContentDatabase.cs`, `Assets/Scripts/Editor/SeedDataGenerator.cs`, `Assets/Data/ContentDatabase.asset` (generated)

**Interfaces:**
- Produces: `SupplySO : ContentSO` with `DetectTool tool; string nameFil, nameEn; int priceCentavos, usesPerPurchase, freeMinimumUses, startingUses; string Name(bool filipino)`.
- Produces: `ContentDatabase.supplies` (`List<SupplySO>`).

- [ ] **Step 1: Write the failing test**

```csharp
[TestCase(DetectTool.Flashlight, 1500, 2, 2, 2)]
[TestCase(DetectTool.Garlic, 500, 1, 1, 2)]
[TestCase(DetectTool.Salt, 1000, 2, 1, 2)]
public void ProjectDatabase_HasTheSupply(DetectTool tool, int price, int uses, int minimum, int starting)
{
    var db = AssetDatabase.LoadAssetAtPath<ContentDatabase>("Assets/Data/ContentDatabase.asset");
    SupplySO s = db.supplies.Find(x => x != null && x.tool == tool);
    Assert.IsNotNull(s, "Run Tindahan > Generate Seed Data");
    Assert.AreEqual(price, s.priceCentavos);
    Assert.AreEqual(uses, s.usesPerPurchase);
    Assert.AreEqual(minimum, s.freeMinimumUses);
    Assert.AreEqual(starting, s.startingUses);
    Assert.IsNotEmpty(s.Guid);
}
```

- [ ] **Step 2:** Run tests. Expected: compile error, `SupplySO` not found.
- [ ] **Step 3:** Add `SupplySO` (`[CreateAssetMenu(menuName = "Tindahan/Supply", fileName = "Supply_")]`). Add `supplies` to `ContentDatabase`, including `BuildLookup` and `CollectAll`.
- [ ] **Step 4:** In `SeedDataGenerator` add `MakeSupplies()` (keys `Battery`, `Garlic`, `Salt`; names Baterya/Battery, Bawang/Garlic, Asin/Salt), following `AddDenom`, and `Fill(db.supplies)` in `BuildDatabase`. Run Tindahan > Generate Seed Data.
- [ ] **Step 5:** Run tests. Expected: PASS.
- [ ] **Step 6:** Commit the files above with their `.meta` files: `feat: add supply content assets`.

---

### Task 2: Stock and buying rules

**Files:**
- Create: `Assets/Scripts/Customers/SupplyStock.cs`, `Assets/Scripts/Customers/SupplyRules.cs`
- Modify: `Assets/Scripts/Customers/NightState.cs`
- Test: `Assets/Tests/EditMode/SupplyTests.cs`

**Interfaces:**
- Consumes: `SupplySO`.
- Produces:
  - `SupplyStock`: `static bool IsSupply(DetectTool)`; `int Uses(DetectTool)`; `bool Has(DetectTool)` and `bool Consume(DetectTool)` (both true for non-supply tools); `void Set(DetectTool, int uses)`; `void Add(DetectTool, int uses)`.
  - `SupplyRules` (static): `const int StartingCapitalCentavos = 10000`; `bool ShopOpensBefore(int nightNo, bool endless)`; `void GiveStarting(SupplyStock, IEnumerable<SupplySO>)`; `void TopUp(SupplyStock, IEnumerable<SupplySO>)`; `int BasketTotal(IReadOnlyDictionary<SupplySO,int>)`; `bool TryBuy(NightState, SupplyStock, IReadOnlyDictionary<SupplySO,int>)`; `Dictionary<string,int> ToSave(SupplyStock, IEnumerable<SupplySO>)` (key = supply GUID); `void Load(SupplyStock, IEnumerable<SupplySO>, Func<string,int> usesByGuid)`.
  - `NightState.TrySpend(int centavos)` returns bool.

- [ ] **Step 1: Write the failing tests** (`battery`, `salt` are `SupplySO`s built in memory with `EnsureGuid()` and the values above; `state.Restore(3, 5, cash)` sets cash)

```csharp
[Test] public void Consume_AtZero_ReturnsFalseAndStaysZero()
{
    var stock = new SupplyStock();
    Assert.IsFalse(stock.Consume(DetectTool.Flashlight));
    Assert.AreEqual(0, stock.Uses(DetectTool.Flashlight));
    Assert.IsTrue(stock.Consume(DetectTool.Mirror));   // free tools never run out
}

[Test] public void TopUp_RaisesToTheMinimum_AndNeverAddsOnTop()
{
    var stock = new SupplyStock();
    stock.Set(DetectTool.Salt, 5);
    SupplyRules.TopUp(stock, new[] { battery, salt });   // empty battery = an old save
    Assert.AreEqual(2, stock.Uses(DetectTool.Flashlight));
    Assert.AreEqual(5, stock.Uses(DetectTool.Salt));
}

[Test] public void TryBuy_TakesCashAndAddsUses()
{
    state.Restore(3, 5, 10000);
    Assert.IsTrue(SupplyRules.TryBuy(state, stock, new Dictionary<SupplySO, int> { { battery, 2 }, { salt, 1 } }));
    Assert.AreEqual(6000, state.CashCentavos);
    Assert.AreEqual(4, stock.Uses(DetectTool.Flashlight));
    Assert.AreEqual(2, stock.Uses(DetectTool.Salt));
}

[TestCase(1499)] [TestCase(0)] [TestCase(-500)]
public void TryBuy_WithoutEnoughCash_ChangesNothing(int cash)
{
    state.Restore(3, 5, cash);
    Assert.IsFalse(SupplyRules.TryBuy(state, stock, new Dictionary<SupplySO, int> { { battery, 1 } }));
    Assert.AreEqual(cash, state.CashCentavos);
    Assert.AreEqual(0, stock.Uses(DetectTool.Flashlight));
    Assert.IsTrue(SupplyRules.TryBuy(state, stock, new Dictionary<SupplySO, int>()));   // buying nothing is fine
}

[TestCase(1, false, false)] [TestCase(2, false, true)] [TestCase(1, true, true)]
public void ShopOpensBefore(int night, bool endless, bool expected) =>
    Assert.AreEqual(expected, SupplyRules.ShopOpensBefore(night, endless));
```

- [ ] **Step 2:** Run tests. Expected: compile errors for the missing types.
- [ ] **Step 3:** Implement the two classes and `TrySpend`. An empty basket costs 0 and succeeds even with negative cash; a basket with a total above 0 needs `cash >= total`. Negative quantities count as 0.
- [ ] **Step 4:** Run tests. Expected: PASS.
- [ ] **Step 5:** Commit: `feat: add supply stock and buying rules`.

---

### Task 3: Saving and loading supplies

**Files:**
- Modify: `Assets/Scripts/Save/SaveService.cs`, `Assets/Scripts/Save/SaveCoordinator.cs`, `Assets/Scripts/Game/GameManager.cs`, `Assets/Scripts/Game/MenuController.cs`
- Test: `Assets/Tests/EditMode/SupplyTests.cs`

**Interfaces:**
- Consumes: `SupplyStock`, `SupplyRules`.
- Produces:
  - `SaveService.SavePurchase(RunRow run, IReadOnlyDictionary<string,int> usesByGuid)` (run row and stocks in one transaction).
  - `SaveService.EndNight(NightResultRow result, RunRow run, IReadOnlyDictionary<string,int> usesByGuid = null)`.
  - `GameManager.Supplies` (`SupplyStock`), `bool BuySupplies(IReadOnlyDictionary<SupplySO,int> basket)`, `void ReloadRun()`.

- [ ] **Step 1: Write the failing tests** (in-memory service, as in `SaveTests`)

```csharp
[Test] public void SavePurchase_StoresCashAndUsesTogether()
{
    run.cash_centavos = 6000;
    service.SavePurchase(run, new Dictionary<string, int> { { battery.Guid, 4 } });
    Assert.AreEqual(6000, service.GetRun(run.run_id).cash_centavos);
    Assert.AreEqual(4, service.GetStock(run.run_id, battery.Guid));
}

[Test] public void EndNight_SavesUsesLeft_AndTheyReload()
{
    NightResultRow night = service.StartNight(run.run_id, "night");
    stock.Set(DetectTool.Flashlight, 3);
    service.EndNight(night, run, SupplyRules.ToSave(stock, new[] { battery }));
    var loaded = new SupplyStock();
    SupplyRules.Load(loaded, new[] { battery }, guid => service.GetStock(run.run_id, guid));
    Assert.AreEqual(3, loaded.Uses(DetectTool.Flashlight));
}
```

- [ ] **Step 2:** Run tests. Expected: compile error, `SavePurchase` not found.
- [ ] **Step 3:** Implement both `SaveService` methods with `db.RunInTransaction` and the existing `SetStock`.
- [ ] **Step 4:** `GameManager`: `LoadStateFromRun` also calls `SupplyRules.Load`. `StartNewRun` sets `Run.cash_centavos = SupplyRules.StartingCapitalCentavos`, calls `GiveStarting`, then `SavePurchase`, then `LoadStateFromRun`. `BuySupplies` calls `TryBuy` and, on success, copies the cash to `Run` and calls `SavePurchase`. `ReloadRun` re-reads `LoadLatestRun` and calls `LoadStateFromRun`.
- [ ] **Step 5:** `MenuController.OnContinuePressed` calls `ReloadRun()` before loading the scene. `SaveCoordinator.CloseNight` passes `ToSave(...)` when a `GameManager` exists, otherwise null.
- [ ] **Step 6:** Run tests. Expected: PASS, including the existing `SaveTests` and `GameManagerTests`.
- [ ] **Step 7:** Commit: `feat: save supplies with the run`.

---

### Task 4: Tools use up supplies

**Files:**
- Modify: `Assets/Scripts/Customers/InspectionTools.cs`, `ToolHand.cs`, `NightHudView.cs`, `Assets/Scripts/Game/GameFlowController.cs`, `Assets/Scripts/Localization/K.cs`, `Assets/Scripts/Editor/UiStrings.cs`, `Assets/Localization/` (generated)
- Test: `Assets/Tests/EditMode/SupplyTests.cs`

**Interfaces:**
- Consumes: `GameManager.Supplies`, `SupplyStock`, `SupplyRules`.
- Produces: `InspectionTools.Stock` (`SupplyStock`). It replaces `FlashlightBattery`, `GarlicStock`, `SaltStock` and `Restock`. It is created on first read (not in `Awake`, which edit-mode tests do not run): the `GameManager`'s, or without one a new stock with the starting uses from `spawner.Database`.
- Produces: `K.LogBatteryEmpty` = "Ubos na ang baterya ng flashlight." / "The flashlight battery is empty."

- [ ] **Step 1: Write the failing test.** Build a `CustomerSpawner`, an `InspectionTools` (set its private `spawner` field by reflection) and a `Customer` in state `Waiting`, set as `spawner.Current` by reflection.

```csharp
[Test] public void Flashlight_WithNoCharge_IsNotUsed_ThenWorksTwiceWithOneBattery()
{
    tools.Stock.Set(DetectTool.Flashlight, 0);
    Assert.IsFalse(tools.Use(DetectTool.Flashlight).WasUsed);
    tools.Stock.Set(DetectTool.Flashlight, 2);
    Assert.IsTrue(tools.Use(DetectTool.Flashlight).WasUsed);
    Assert.IsTrue(tools.Use(DetectTool.Flashlight).WasUsed);
    Assert.IsFalse(tools.Use(DetectTool.Flashlight).WasUsed);
}
```

- [ ] **Step 2:** Run tests. Expected: compile error, `Stock` not found.
- [ ] **Step 3:** `InspectionTools`: `CanUse` is `Stock.Has`, `Consume` is `Stock.Consume`; delete the old fields and update the class comment. `GameFlowController`: delete the "Supplies at the start of each night" fields and the `Restock` call, and call `SupplyRules.TopUp(gm.Supplies, gm.Database.supplies)` at the top of `BeginNight`.
- [ ] **Step 4:** `ToolHand.UseHeld`: for the flashlight with `!tools.Stock.Has(...)`, play the click, call `tools.Use` (reports empty, no patience cost), `PutBack()`, and show no beam.
- [ ] **Step 5:** `NightHudView`: show `UiText.Get(K.HudSupplies, ...)` with all three uses and delete the lines that cut off the battery part. Change `K.HudSupplies` to "Flashlight {0}   Bawang {1}   Asin {2}" / "Flashlight {0}   Garlic {1}   Salt {2}". An unused flashlight result logs `K.LogBatteryEmpty`.
- [ ] **Step 6:** Run Tindahan > Setup Localization, then tests. Expected: PASS, including `LocalizationTests`.
- [ ] **Step 7:** Commit: `feat: tools use up supplies`.

---

### Task 5: Shop screen

**Files:**
- Create: `Assets/Scripts/Game/SupplyShopScreen.cs`
- Modify: `Assets/Scripts/Game/GameFlowController.cs`, `Assets/Scripts/Localization/K.cs`, `Assets/Scripts/Editor/UiStrings.cs`, `Assets/Localization/` (generated)

**Interfaces:**
- Consumes: `GameManager.BuySupplies`, `GameManager.Supplies`, `ContentDatabase.supplies`, `SupplyRules`, `OverlayScreen`.
- Produces: `static void SupplyShopScreen.Open(GameManager gm, Action onDone)`.

Text keys (Filipino / English):

| Key | Text |
|---|---|
| `ShopTitle` | Bumili ng pangontra / Buy supplies |
| `ShopCash` | Pera: {0} / Cash: {0} |
| `ShopItem` | {0}  {1}  ({2} gamit) / {0}  {1}  ({2} uses) |
| `ShopHave` | Meron: {0} gamit / You have: {0} uses |
| `ShopTotal` | Kabuuan: {0}   Matitira: {1} / Total: {0}   Left: {1} |
| `ShopOpen` | Buksan ang tindahan / Open the store |

- [ ] **Step 1:** Add the keys and entries, run Setup Localization, run tests. Expected: `LocalizationTests` PASS.
- [ ] **Step 2:** Implement `SupplyShopScreen : OverlayScreen` following `SettingsScreen`: `ClosesWithEscape => false`; title, cash, one row per supply (name, price, uses per purchase, uses owned, **-**, quantity, **+**), total line, one wide button. Rebuild the page after each press. **+** is not interactable when `BasketTotal` plus this price exceeds cash. The wide button calls `gm.BuySupplies(basket)` then `Close()`.
- [ ] **Step 3:** `GameFlowController.BeginNight`: after the top-up, if `ShopOpensBefore(nightNo, gm.IsEndless)`, set `Time.timeScale = 0` (this also stops `ToolHand` reacting to taps), open the shop, and on done set it back to 1 and continue. Move the rest of `BeginNight` into `StartAfterShop(int nightNo)`.
- [ ] **Step 4:** Run tests. Expected: PASS.
- [ ] **Step 5: Play check** in the Editor, and capture the game view at 16:9 and 4:3:
  - New game: no shop on Night 1; HUD shows Flashlight 2, Bawang 2, Asin 2; cash ₱100.00.
  - After Night 1: shop appears after the fade, **-** undoes **+**, nothing is spent until the button.
  - Night results "Earned" does not subtract the shopping.
  - Mid-night, Pause > Menu > Continue: cash and supplies are as after shopping.
  - Escape on the shop does nothing; tapping the dimmed area picks up no tool.
- [ ] **Step 6:** Commit: `feat: add the supply shop before each night`.

---

### Task 6: Help texts

**Files:** Modify `Assets/Scripts/Game/GameText.cs`, `Tutorial.cs`, `NightGuide.cs`

- [ ] **Step 1:** In both languages: the flashlight tip and walkthrough step say a battery gives 2 uses; garlic and salt texts replace "limited each night" with "buy more before the night; leftovers carry over"; How to Play gets one line about the shop.
- [ ] **Step 2:** Run tests (`StoryTests`, `SettingsTests` still PASS) and read each changed page in game.
- [ ] **Step 3:** Commit: `docs: explain supplies and the shop in game`.
- [ ] **Step 4:** Build to an Android phone and check that the shop buttons are easy to tap.
