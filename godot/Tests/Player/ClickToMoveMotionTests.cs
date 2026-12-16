using System.Numerics;
using G3MM4.Player;
using NUnit.Framework;

namespace G3MM4.Tests.Player
{
    public class ClickToMoveMotionTests
    {
        private const float Dt = 0.02f;

        private static ClickToMoveMotion Horizontal(bool flip = true) =>
            new ClickToMoveMotion(MovementMode.HorizontalPlatform, 196f, 8f, flip);

        [Test]
        public void NoTarget_StopsXAndKeepsGravity()
        {
            bool hasTarget = false;
            var step = Horizontal().Tick(ref hasTarget, Vector2.Zero, new Vector2(50f, 300f), Vector2.Zero, Dt);
            Assert.IsFalse(step.IsMoving);
            Assert.AreEqual(new Vector2(0f, 300f), step.Velocity);
            Assert.IsNull(step.FlipX);
        }

        [Test]
        public void Horizontal_DrivesXAtMoveSpeedAndFacesTarget()
        {
            bool hasTarget = true;
            var step = Horizontal().Tick(ref hasTarget, Vector2.Zero, new Vector2(0f, 12f), new Vector2(-500f, -90f), Dt);
            Assert.IsTrue(step.IsMoving);
            Assert.IsTrue(hasTarget);
            Assert.AreEqual(-196f, step.Velocity.X, 1e-4f);
            Assert.AreEqual(12f, step.Velocity.Y, "Y is left to physics");
            Assert.AreEqual(true, step.FlipX);
        }

        [Test]
        public void Horizontal_SlowsSoItDoesNotOvershootInOneStep()
        {
            bool hasTarget = true;
            var step = Horizontal().Tick(ref hasTarget, Vector2.Zero, Vector2.Zero, new Vector2(10f, 0f), 0.1f);
            Assert.AreEqual(100f, step.Velocity.X, 1e-3f);
            Assert.AreEqual(false, step.FlipX);
        }

        [Test]
        public void Horizontal_InsideStoppingDistance_ClearsTarget()
        {
            bool hasTarget = true;
            var step = Horizontal().Tick(ref hasTarget, new Vector2(100f, 0f), new Vector2(196f, 5f), new Vector2(107f, 999f), Dt);
            Assert.IsFalse(hasTarget);
            Assert.IsFalse(step.IsMoving);
            Assert.AreEqual(new Vector2(0f, 5f), step.Velocity);
        }

        [Test]
        public void FlipDisabled_NeverReportsFacing()
        {
            bool hasTarget = true;
            var step = Horizontal(flip: false).Tick(ref hasTarget, Vector2.Zero, Vector2.Zero, new Vector2(-500f, 0f), Dt);
            Assert.IsNull(step.FlipX);
        }

        [Test]
        public void Free2D_StepsTowardTargetWithoutPassingStoppingDistance()
        {
            var motion = new ClickToMoveMotion(MovementMode.Free2D, 100f, 8f, true);
            bool hasTarget = true;
            var far = motion.Tick(ref hasTarget, Vector2.Zero, Vector2.Zero, new Vector2(0f, 100f), Dt);
            Assert.AreEqual(new Vector2(0f, 2f), far.MoveTo);
            Assert.AreEqual(new Vector2(0f, 100f), far.Velocity, "the step is a velocity, so the solver sweeps it");
            Assert.IsNull(far.FlipX, "straight down has no horizontal facing");

            var near = motion.Tick(ref hasTarget, Vector2.Zero, Vector2.Zero, new Vector2(9f, 0f), Dt);
            Assert.AreEqual(1f, near.MoveTo.Value.X, 1e-4f);
            Assert.AreEqual(1f / Dt, near.Velocity.X, 1e-3f);
        }

        [Test]
        public void Free2D_Arrived_ZeroesVelocity()
        {
            var motion = new ClickToMoveMotion(MovementMode.Free2D, 100f, 8f, true);
            bool hasTarget = true;
            var step = motion.Tick(ref hasTarget, Vector2.Zero, new Vector2(3f, 4f), new Vector2(3f, 3f), Dt);
            Assert.IsFalse(hasTarget);
            Assert.AreEqual(Vector2.Zero, step.Velocity);
            Assert.IsNull(step.MoveTo);
        }

        [Test]
        public void SpeedAndStoppingDistance_AreClampedLikeUnity()
        {
            var motion = new ClickToMoveMotion(MovementMode.HorizontalPlatform, 0f, -5f, true);
            bool hasTarget = true;
            var step = motion.Tick(ref hasTarget, Vector2.Zero, Vector2.Zero, new Vector2(100f, 0f), Dt);
            // Unity's 0.1 units/s floor is 10 px/s.
            Assert.AreEqual(10f, step.Velocity.X, 1e-6f);
        }
    }
}
