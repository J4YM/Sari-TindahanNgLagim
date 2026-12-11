using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tindahan.Data;
using Tindahan.Loc;
using Tindahan.Register;
using UnityEngine;

namespace Tindahan.Tests
{
    /// <summary>
    /// Tests for the change-making rules from the ERD plan (business rules 1-3).
    /// Run in Window > General > Test Runner > EditMode.
    /// </summary>
    public class RegisterTests
    {
        private readonly List<ScriptableObject> created = new List<ScriptableObject>();

        [TearDown]
        public void Cleanup()
        {
            foreach (ScriptableObject so in created) UnityEngine.Object.DestroyImmediate(so);
            created.Clear();
        }

        // ---- helpers to build content without any assets ----

        private ProductSO Product(int price, int deposit = 0)
        {
            var p = ScriptableObject.CreateInstance<ProductSO>();
            p.priceCentavos = price;
            p.depositCentavos = deposit;
            p.productName = "Test";
            created.Add(p);
            return p;
        }

        private DenominationSO Denom(int value, bool legal = true)
        {
            var d = ScriptableObject.CreateInstance<DenominationSO>();
            d.valueCentavos = value;
            d.isLegal = legal;
            d.label = Money.Format(value);
            created.Add(d);
            return d;
        }

        private static MoneyTray Tray(params DenominationSO[] pieces)
        {
            var t = new MoneyTray();
            foreach (DenominationSO d in pieces) t.Add(d);
            return t;
        }

        // ---- what the receipt shows ----

        [Test]
        public void TotalEntered_IsWhatThePlayerTyped_EvenWhenWrong()
        {
            var order = new Order();
            order.Add(Product(300), 3);    // the real total is P9.00
            var session = new RegisterSession(order, Tray(Denom(2000)));

            session.SubmitTotal(800);      // the player's mistake

            Assert.AreEqual(800, session.TotalEntered);
        }

        // ---- rule 1: totals ----

        [Test]
        public void TotalDue_MultipliesQtyByPrice_AndSumsLines()
        {
            var order = new Order();
            order.Add(Product(300), 3);    // 3 x P3.00 = P9.00
            order.Add(Product(750), 2);    // 2 x P7.50 = P15.00
            Assert.AreEqual(2400, order.TotalDue);
        }

        [Test]
        public void TotalDue_AddsDeposit_OnlyWhenBottleLeavesStore()
        {
            ProductSO softdrink = Product(1500, 500);

            var takeOut = new Order();
            takeOut.Add(softdrink, 2, takeOutBottle: true);   // 2 x (15 + 5)
            Assert.AreEqual(4000, takeOut.TotalDue);

            var drinkHere = new Order();
            drinkHere.Add(softdrink, 2, takeOutBottle: false); // bottle stays, no deposit
            Assert.AreEqual(3000, drinkHere.TotalDue);
        }

        [Test]
        public void OrderLine_RejectsZeroQuantity()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new Order().Add(Product(100), 0));
        }

        // ---- rule 2: change ----

        [Test]
        public void ChangeExpected_IsTenderedMinusTotalDue()
        {
            var order = new Order();
            order.Add(Product(750), 5); // P37.50
            var session = new RegisterSession(order, Tray(Denom(10000))); // pays P100
            Assert.AreEqual(6250, session.ChangeExpected);
        }

        [Test]
        public void Sale_IsCorrect_WhenChangeMatchesExactly()
        {
            var order = new Order();
            order.Add(Product(750), 5);
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(3750);
            // P62.50 = P50 + P10 + P2 + P0.50 (the test denominations are made-up values)
            SaleResult result = session.GiveChange(Tray(Denom(5000), Denom(1000), Denom(200), Denom(50)), 4.2f);

            Assert.IsTrue(result.TotalCorrect);
            Assert.IsTrue(result.ChangeCorrect);
            Assert.IsTrue(result.IsCorrect);
            Assert.AreEqual(0, result.ChangeDifference);
            Assert.AreEqual(4.2f, result.SecondsTaken);
        }

        [Test]
        public void Sale_WrongChange_ReportsDifference_AndWrongStep()
        {
            var order = new Order();
            order.Add(Product(750), 5);
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(3750);
            SaleResult result = session.GiveChange(Tray(Denom(5000), Denom(2000)), 3f); // gave P70, owed P62.50

            Assert.IsTrue(result.TotalCorrect);
            Assert.IsFalse(result.ChangeCorrect);
            Assert.IsFalse(result.IsCorrect);
            Assert.AreEqual(750, result.ChangeDifference); // gave P7.50 too much
            using (UiText.UseLanguage("fil")) StringAssert.Contains("sukli", result.GetFeedback());
            using (UiText.UseLanguage("en")) StringAssert.Contains("change", result.GetFeedback());
        }

        [Test]
        public void Sale_WrongTotal_IsFlagged_ButChangeUsesRealTotal()
        {
            var order = new Order();
            order.Add(Product(750), 5);
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(3500); // player added wrong
            SaleResult result = session.GiveChange(Tray(Denom(5000), Denom(1000), Denom(200), Denom(50)), 5f);

            Assert.IsFalse(result.TotalCorrect);
            Assert.IsTrue(result.ChangeCorrect);   // the customer still pays for the real price
            using (UiText.UseLanguage("en")) StringAssert.Contains("total", result.GetFeedback());
        }

        [Test]
        public void Feedback_NamesBothSteps_WhenBothWrong()
        {
            var order = new Order();
            order.Add(Product(1000), 1);
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(900);
            SaleResult result = session.GiveChange(Tray(Denom(100)), 1f);

            string en;
            using (UiText.UseLanguage("en")) en = result.GetFeedback();
            StringAssert.Contains("Wrong total", en);
            StringAssert.Contains("Wrong change", en);
        }

        [Test]
        public void TypedChange_Correct_WhenAmountMatches()
        {
            var order = new Order();
            order.Add(Product(750), 5); // P37.50, paid P100 -> change P62.50
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(3750);
            SaleResult result = session.GiveChange(6250, 6f);

            Assert.IsTrue(result.TotalCorrect);
            Assert.IsTrue(result.ChangeCorrect);
            Assert.AreEqual(RegisterPhase.Done, session.Phase);
        }

        [Test]
        public void TypedChange_Wrong_ReportsDifference()
        {
            var order = new Order();
            order.Add(Product(750), 5);
            var session = new RegisterSession(order, Tray(Denom(10000)));

            session.SubmitTotal(3750);
            SaleResult result = session.GiveChange(6000, 6f); // P2.50 short

            Assert.IsFalse(result.ChangeCorrect);
            Assert.AreEqual(-250, result.ChangeDifference);
        }

        [Test]
        public void TypedChange_BeforeTotal_Throws()
        {
            var order = new Order();
            order.Add(Product(100), 1);
            var session = new RegisterSession(order, Tray(Denom(100)));
            Assert.Throws<InvalidOperationException>(() => session.GiveChange(0, 1f));
        }

        [Test]
        public void ExactPayment_ExpectsZeroChange()
        {
            var order = new Order();
            order.Add(Product(500), 1);
            var session = new RegisterSession(order, Tray(Denom(500)));

            session.SubmitTotal(500);
            SaleResult result = session.GiveChange(new MoneyTray(), 2f); // empty sukli tray

            Assert.AreEqual(0, result.ChangeExpected);
            Assert.IsTrue(result.IsCorrect);
        }

        // ---- rule 3: illegal money ----

        [Test]
        public void IllegalTender_IsFlagged()
        {
            var order = new Order();
            order.Add(Product(100), 1);
            var session = new RegisterSession(order, Tray(Denom(100, legal: false)));

            session.SubmitTotal(100);
            SaleResult result = session.GiveChange(new MoneyTray(), 1f);

            Assert.IsTrue(result.PaidWithIllegalMoney);
        }

        [Test]
        public void LegalTender_IsNotFlagged()
        {
            var order = new Order();
            order.Add(Product(100), 1);
            var session = new RegisterSession(order, Tray(Denom(100)));
            session.SubmitTotal(100);
            Assert.IsFalse(session.GiveChange(new MoneyTray(), 1f).PaidWithIllegalMoney);
        }

        // ---- flow guards ----

        [Test]
        public void Session_RejectsPaymentBelowTotal()
        {
            var order = new Order();
            order.Add(Product(1000), 1);
            Assert.Throws<ArgumentException>(() => new RegisterSession(order, Tray(Denom(500))));
        }

        [Test]
        public void Session_RejectsEmptyOrder()
        {
            Assert.Throws<ArgumentException>(() => new RegisterSession(new Order(), Tray(Denom(500))));
        }

        [Test]
        public void GiveChange_BeforeTotal_Throws()
        {
            var order = new Order();
            order.Add(Product(100), 1);
            var session = new RegisterSession(order, Tray(Denom(100)));
            Assert.Throws<InvalidOperationException>(() => session.GiveChange(new MoneyTray(), 1f));
        }

        [Test]
        public void SubmitTotal_Twice_Throws()
        {
            var order = new Order();
            order.Add(Product(100), 1);
            var session = new RegisterSession(order, Tray(Denom(100)));
            session.SubmitTotal(100);
            Assert.Throws<InvalidOperationException>(() => session.SubmitTotal(100));
        }

        // ---- MoneyTray ----

        [Test]
        public void MoneyTray_TracksTotal_WhenAddingAndRemoving()
        {
            DenominationSO peso5 = Denom(500);
            DenominationSO peso1 = Denom(100);
            MoneyTray tray = Tray(peso5, peso5, peso1);
            Assert.AreEqual(1100, tray.TotalCentavos);
            Assert.AreEqual(2, tray.Counts[peso5]);

            Assert.IsTrue(tray.RemoveOne(peso5));
            Assert.AreEqual(600, tray.TotalCentavos);
            Assert.IsTrue(tray.RemoveOne(peso5));
            Assert.IsFalse(tray.Counts.ContainsKey(peso5));
            Assert.IsFalse(tray.RemoveOne(peso5)); // none left
            Assert.AreEqual(100, tray.TotalCentavos);

            tray.Clear();
            Assert.IsTrue(tray.IsEmpty);
            Assert.AreEqual(0, tray.TotalCentavos);
        }

        // ---- Money formatting and keypad parsing ----

        [TestCase(750, "₱7.50")]
        [TestCase(0, "₱0")]
        [TestCase(5, "₱0.05")]
        [TestCase(100000, "₱1000")]
        [TestCase(-1250, "-₱12.50")]
        public void Money_Format(int centavos, string expected)
        {
            Assert.AreEqual(expected, Money.Format(centavos));
        }

        [TestCase("37.5", 3750)]
        [TestCase("37.50", 3750)]
        [TestCase("12", 1200)]
        [TestCase("12.", 1200)]
        [TestCase(".5", 50)]
        [TestCase("0.05", 5)]
        [TestCase("7.05", 705)]
        public void Money_TryParse_Valid(string text, int expected)
        {
            Assert.IsTrue(Money.TryParse(text, out int centavos));
            Assert.AreEqual(expected, centavos);
        }

        [TestCase("")]
        [TestCase(".")]
        [TestCase("1.234")]
        [TestCase("1.2.3")]
        [TestCase("abc")]
        [TestCase("1234567")]
        public void Money_TryParse_Invalid(string text)
        {
            Assert.IsFalse(Money.TryParse(text, out _));
        }
    }
}
