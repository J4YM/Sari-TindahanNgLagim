using NUnit.Framework;
using Tindahan.Data;
using UnityEditor;

namespace Tindahan.Tests
{
    /// <summary>Tests for the supply shop: the supply assets, buying, using up and saving.</summary>
    public class SupplyTests
    {
        // ---- the assets in the project ----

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
    }
}
