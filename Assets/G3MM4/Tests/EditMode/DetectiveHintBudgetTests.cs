using System;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>DetectiveHintBudget</c>: the per-case question
    /// budget of the detective communicator.
    /// </summary>
    public class DetectiveHintBudgetTests
    {
        [Test]
        public void NewBudget_StartsFull()
        {
            object budget = Create(3);
            Assert.AreEqual(3, Remaining(budget));
            Assert.AreEqual(3, Get<int>(budget, "Capacity"));
            Assert.IsTrue(Get<bool>(budget, "HasHints"));
        }

        [Test]
        public void TryConsume_SpendsUntilEmptyThenRefuses()
        {
            object budget = Create(2);
            Assert.IsTrue(Consume(budget));
            Assert.IsTrue(Consume(budget));
            Assert.IsFalse(Consume(budget));
            Assert.AreEqual(0, Remaining(budget));
            Assert.IsFalse(Get<bool>(budget, "HasHints"));
        }

        [Test]
        public void Reset_RefillsWithNewCapacity()
        {
            object budget = Create(1);
            Consume(budget);
            Invoke(budget, "Reset", 4);
            Assert.AreEqual(4, Remaining(budget));
        }

        [Test]
        public void NegativeCapacity_IsTreatedAsZero()
        {
            object budget = Create(-2);
            Assert.AreEqual(0, Remaining(budget));
            Assert.IsFalse(Consume(budget));
        }

        private static Type BudgetType() => TestTypeLookup.Find("G3MM4.Gameplay.Detective.Runtime.DetectiveHintBudget");

        private static object Create(int capacity) => Activator.CreateInstance(BudgetType(), capacity);

        private static int Remaining(object budget) => Get<int>(budget, "Remaining");

        private static bool Consume(object budget) => (bool)Invoke(budget, "TryConsume");

        private static T Get<T>(object target, string property) =>
            (T)BudgetType().GetProperty(property).GetValue(target);

        private static object Invoke(object target, string method, params object[] args) =>
            BudgetType().GetMethod(method).Invoke(target, args);
    }
}
