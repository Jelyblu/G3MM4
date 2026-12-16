using G3MM4.Detective;
using NUnit.Framework;

namespace G3MM4.Tests.Detective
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
            var budget = new DetectiveHintBudget(3);
            Assert.AreEqual(3, budget.Remaining);
            Assert.AreEqual(3, budget.Capacity);
            Assert.IsTrue(budget.HasHints);
        }

        [Test]
        public void TryConsume_SpendsUntilEmptyThenRefuses()
        {
            var budget = new DetectiveHintBudget(2);
            Assert.IsTrue(budget.TryConsume());
            Assert.IsTrue(budget.TryConsume());
            Assert.IsFalse(budget.TryConsume());
            Assert.AreEqual(0, budget.Remaining);
            Assert.IsFalse(budget.HasHints);
        }

        [Test]
        public void Reset_RefillsWithNewCapacity()
        {
            var budget = new DetectiveHintBudget(1);
            budget.TryConsume();
            budget.Reset(4);
            Assert.AreEqual(4, budget.Remaining);
        }

        [Test]
        public void NegativeCapacity_IsTreatedAsZero()
        {
            var budget = new DetectiveHintBudget(-2);
            Assert.AreEqual(0, budget.Remaining);
            Assert.IsFalse(budget.TryConsume());
        }
    }
}
