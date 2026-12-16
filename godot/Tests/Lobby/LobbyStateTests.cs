using G3MM4.Interrogation;
using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>LobbyState</c>, the persistent player-progress
    /// model: mark-completed idempotency, ending lookup, shard dedupe,
    /// defaults and save migration. Ported from Unity; the migration tests
    /// parse with <see cref="LobbyStateJson"/> instead of JsonUtility.
    /// </summary>
    public class LobbyStateTests
    {
        [Test]
        public void FreshState_HasEmptyProgress()
        {
            var state = new LobbyState();
            Assert.AreEqual(0, state.completedCaseIds.Count);
            Assert.AreEqual(0, state.discoveredShardIds.Count);
            Assert.AreEqual("", state.lastActiveCaseId);
            Assert.AreEqual(3, state.schemaVersion);
            Assert.AreEqual(0, state.equippedShardIds.Count);
            Assert.AreEqual(InterrogationDifficulty.Hard, state.interrogationDifficulty);
        }

        [Test]
        public void Migrate_V2SaveWithoutDifficulty_KeepsFreeChat()
        {
            var state = LobbyStateJson.FromJson("{\"schemaVersion\":2,\"interrogationDifficulty\":0}");
            LobbyStateJson.MigrateIfNeeded(state);
            Assert.AreEqual(3, state.schemaVersion);
            Assert.AreEqual(InterrogationDifficulty.Hard, state.interrogationDifficulty);
        }

        [Test]
        public void Migrate_V3Save_KeepsChosenDifficulty()
        {
            var state = LobbyStateJson.FromJson("{\"schemaVersion\":3,\"interrogationDifficulty\":0}");
            LobbyStateJson.MigrateIfNeeded(state);
            Assert.AreEqual(InterrogationDifficulty.Easy, state.interrogationDifficulty);
        }

        [Test]
        public void MarkCompleted_RecordsCaseAndEnding()
        {
            var state = new LobbyState();
            state.MarkCompleted("case01", "loyal_to_chaos");

            Assert.IsTrue(state.HasCompleted("case01"));
            Assert.AreEqual("loyal_to_chaos", state.EndingFor("case01"));
        }

        [Test]
        public void MarkCompleted_IsIdempotent_UpdatesEnding()
        {
            var state = new LobbyState();
            state.MarkCompleted("case01", "loyal_to_chaos");
            state.MarkCompleted("case01", "metal_heart");   // replay with a different ending

            Assert.AreEqual(1, state.completedCaseIds.Count, "Completing the same case twice should not duplicate the entry.");
            Assert.AreEqual("metal_heart", state.EndingFor("case01"));
        }

        [Test]
        public void MarkCompleted_TwoDifferentCases_KeepsBoth()
        {
            var state = new LobbyState();
            state.MarkCompleted("case01", "metal_heart");
            state.MarkCompleted("case02", "clinic_burned");

            Assert.IsTrue(state.HasCompleted("case01"));
            Assert.IsTrue(state.HasCompleted("case02"));
            Assert.AreEqual("metal_heart", state.EndingFor("case01"));
            Assert.AreEqual("clinic_burned", state.EndingFor("case02"));
        }

        [Test]
        public void AddDiscoveredShard_DedupesById()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard("case01_room");
            state.AddDiscoveredShard("case01_wine");
            state.AddDiscoveredShard("case01_room");   // dupe

            Assert.AreEqual(2, state.discoveredShardIds.Count);
        }

        [Test]
        public void AddDiscoveredShard_IgnoresNullAndEmpty()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard(null);
            state.AddDiscoveredShard("");
            Assert.AreEqual(0, state.discoveredShardIds.Count);
        }

        [Test]
        public void EndingFor_ReturnsEmptyForUnknownCase()
        {
            Assert.AreEqual("", new LobbyState().EndingFor("case_never_played"));
        }

        [Test]
        public void HasDiscovered_TrueOnlyForRegisteredShard()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard("case01_room");
            Assert.IsTrue(state.HasDiscovered("case01_room"));
            Assert.IsFalse(state.HasDiscovered("case02_scalpel"));
        }

        [Test]
        public void SetEquippedShards_KeepsOnlyDiscoveredIds_InOrder_WithoutRepeats()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard("case02_scalpel");
            state.AddDiscoveredShard("case02_waiver");

            state.SetEquippedShards(new[] { "case02_waiver", "never_found", "case02_scalpel", "case02_waiver", "" });

            Assert.AreEqual(2, state.equippedShardIds.Count);
            Assert.AreEqual("case02_waiver", state.equippedShardIds[0]);
            Assert.AreEqual("case02_scalpel", state.equippedShardIds[1]);
        }

        [Test]
        public void SetEquippedShards_Null_ClearsLoadout()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard("case02_scalpel");
            state.SetEquippedShards(new[] { "case02_scalpel" });

            state.SetEquippedShards(null);

            Assert.AreEqual(0, state.equippedShardIds.Count);
        }
    }
}
