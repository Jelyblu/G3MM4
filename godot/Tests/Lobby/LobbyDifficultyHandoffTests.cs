using G3MM4.Interrogation;
using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests.Lobby
{
    /// <summary>New in Godot: the difficulty LobbyController.EnterCase passes to the case scene.</summary>
    public class LobbyDifficultyHandoffTests
    {
        [TearDown]
        public void TearDown() => InterrogationDifficultySession.Clear();

        [TestCase(InterrogationDifficulty.Easy)]
        [TestCase(InterrogationDifficulty.Medium)]
        [TestCase(InterrogationDifficulty.Hard)]
        public void Apply_SetsTheSavedDifficulty(InterrogationDifficulty difficulty)
        {
            InterrogationDifficultySession.Clear();
            var state = new LobbyState { interrogationDifficulty = difficulty };

            LobbyDifficultyHandoff.Apply(state);

            Assert.AreEqual(difficulty, InterrogationDifficultySession.Current);
            // The case's own fallback no longer applies once the Lobby chose.
            var other = difficulty == InterrogationDifficulty.Hard ? InterrogationDifficulty.Easy : InterrogationDifficulty.Hard;
            Assert.AreEqual(difficulty, InterrogationDifficultySession.Resolve(other));
        }

        [Test]
        public void Apply_NullState_LeavesSessionUntouched()
        {
            InterrogationDifficultySession.Set(InterrogationDifficulty.Medium);
            LobbyDifficultyHandoff.Apply(null);
            Assert.AreEqual(InterrogationDifficulty.Medium, InterrogationDifficultySession.Current);
        }

        [Test]
        public void Apply_DefaultState_IsHard()
        {
            InterrogationDifficultySession.Clear();
            LobbyDifficultyHandoff.Apply(new LobbyState());
            Assert.AreEqual(InterrogationDifficulty.Hard, InterrogationDifficultySession.Current);
        }
    }
}
