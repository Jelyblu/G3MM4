using G3MM4.Player;
using NUnit.Framework;

namespace G3MM4.Tests.Player
{
    public class CharacterAnimatorStateMachineTests
    {
        [Test]
        public void StartsInIdle()
        {
            Assert.AreEqual(CharacterAnimationState.Idle, new CharacterAnimatorStateMachine().State);
        }

        [Test]
        public void IsMoving_SwitchesIdleAndWalk()
        {
            var sm = new CharacterAnimatorStateMachine();
            Assert.IsFalse(sm.Update(false, false));
            Assert.IsTrue(sm.Update(true, false));
            Assert.AreEqual(CharacterAnimationState.Walk, sm.State);
            Assert.IsFalse(sm.Update(true, true), "Walk loops while moving");
            Assert.IsTrue(sm.Update(false, false));
            Assert.AreEqual(CharacterAnimationState.Idle, sm.State);
        }

        [Test]
        public void Dance_FromAnyState_ThenIdleAfterOneLoop()
        {
            var sm = new CharacterAnimatorStateMachine();
            sm.Update(true, false);
            sm.TriggerDance();
            Assert.IsTrue(sm.Update(true, false));
            Assert.AreEqual(CharacterAnimationState.Dance, sm.State);
            Assert.IsFalse(sm.Update(true, false), "moving does not cut the dance short");
            Assert.IsTrue(sm.Update(true, true));
            Assert.AreEqual(CharacterAnimationState.Idle, sm.State);
        }

        [Test]
        public void Dance_RetriggeredWhileDancing_RestartsIt()
        {
            var sm = new CharacterAnimatorStateMachine();
            sm.TriggerDance();
            sm.Update(false, false);
            sm.TriggerDance();
            Assert.IsTrue(sm.Update(false, false));
            Assert.AreEqual(CharacterAnimationState.Dance, sm.State);
            Assert.IsFalse(sm.Update(false, false), "the trigger is consumed once");
        }
    }
}
