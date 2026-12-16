using System;
using System.Reflection;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>
    /// Behavior tests for <c>LobbyState</c> — the persistent player-progress
    /// model. Verifies mark-completed idempotency, ending-lookup by case,
    /// shard dedupe, and initial-state defaults. Purely reflection-based
    /// so the test asmdef stays runtime-independent.
    /// </summary>
    public class LobbyStateTests
    {
        [Test]
        public void FreshState_HasEmptyProgress()
        {
            object state = New();
            Assert.AreEqual(0, GetList(state, "completedCaseIds").Count);
            Assert.AreEqual(0, GetList(state, "discoveredShardIds").Count);
            Assert.AreEqual("", GetString(state, "lastActiveCaseId"));
            Assert.AreEqual(3, GetInt(state, "schemaVersion"));
            Assert.AreEqual(0, GetList(state, "equippedShardIds").Count);
            Assert.AreEqual("Hard", StateType().GetField("interrogationDifficulty").GetValue(state).ToString());
        }

        [Test]
        public void Migrate_V2SaveWithoutDifficulty_KeepsFreeChat()
        {
            object state = UnityEngine.JsonUtility.FromJson(
                "{\"schemaVersion\":2,\"interrogationDifficulty\":0}", StateType());
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Runtime.LobbySaveService")
                .GetMethod("MigrateIfNeeded", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { state });
            Assert.AreEqual(3, GetInt(state, "schemaVersion"));
            Assert.AreEqual("Hard", StateType().GetField("interrogationDifficulty").GetValue(state).ToString());
        }

        [Test]
        public void Migrate_V3Save_KeepsChosenDifficulty()
        {
            object state = UnityEngine.JsonUtility.FromJson(
                "{\"schemaVersion\":3,\"interrogationDifficulty\":0}", StateType());
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Runtime.LobbySaveService")
                .GetMethod("MigrateIfNeeded", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new[] { state });
            Assert.AreEqual("Easy", StateType().GetField("interrogationDifficulty").GetValue(state).ToString());
        }

        [Test]
        public void MarkCompleted_RecordsCaseAndEnding()
        {
            object state = New();
            MarkCompleted(state, "case01", "loyal_to_chaos");

            Assert.IsTrue(HasCompleted(state, "case01"));
            Assert.AreEqual("loyal_to_chaos", EndingFor(state, "case01"));
        }

        [Test]
        public void MarkCompleted_IsIdempotent_UpdatesEnding()
        {
            object state = New();
            MarkCompleted(state, "case01", "loyal_to_chaos");
            MarkCompleted(state, "case01", "metal_heart");   // replay with a different ending

            var completed = GetList(state, "completedCaseIds");
            Assert.AreEqual(1, completed.Count, "Completing the same case twice should not duplicate the entry.");
            Assert.AreEqual("metal_heart", EndingFor(state, "case01"));
        }

        [Test]
        public void MarkCompleted_TwoDifferentCases_KeepsBoth()
        {
            object state = New();
            MarkCompleted(state, "case01", "metal_heart");
            MarkCompleted(state, "case02", "clinic_burned");

            Assert.IsTrue(HasCompleted(state, "case01"));
            Assert.IsTrue(HasCompleted(state, "case02"));
            Assert.AreEqual("metal_heart",  EndingFor(state, "case01"));
            Assert.AreEqual("clinic_burned", EndingFor(state, "case02"));
        }

        [Test]
        public void AddDiscoveredShard_DedupesById()
        {
            object state = New();
            AddShard(state, "case01_room");
            AddShard(state, "case01_wine");
            AddShard(state, "case01_room");   // dupe

            var list = GetList(state, "discoveredShardIds");
            Assert.AreEqual(2, list.Count);
        }

        [Test]
        public void AddDiscoveredShard_IgnoresNullAndEmpty()
        {
            object state = New();
            AddShard(state, null);
            AddShard(state, "");
            Assert.AreEqual(0, GetList(state, "discoveredShardIds").Count);
        }

        [Test]
        public void EndingFor_ReturnsEmptyForUnknownCase()
        {
            object state = New();
            Assert.AreEqual("", EndingFor(state, "case_never_played"));
        }

        [Test]
        public void HasDiscovered_TrueOnlyForRegisteredShard()
        {
            object state = New();
            AddShard(state, "case01_room");
            Assert.IsTrue(HasDiscovered(state, "case01_room"));
            Assert.IsFalse(HasDiscovered(state, "case02_scalpel"));
        }

        [Test]
        public void SetEquippedShards_KeepsOnlyDiscoveredIds_InOrder_WithoutRepeats()
        {
            object state = New();
            AddShard(state, "case02_scalpel");
            AddShard(state, "case02_waiver");

            SetEquipped(state, new[] { "case02_waiver", "never_found", "case02_scalpel", "case02_waiver", "" });

            var equipped = GetList(state, "equippedShardIds");
            Assert.AreEqual(2, equipped.Count);
            Assert.AreEqual("case02_waiver", equipped[0]);
            Assert.AreEqual("case02_scalpel", equipped[1]);
        }

        [Test]
        public void SetEquippedShards_Null_ClearsLoadout()
        {
            object state = New();
            AddShard(state, "case02_scalpel");
            SetEquipped(state, new[] { "case02_scalpel" });

            SetEquipped(state, null);

            Assert.AreEqual(0, GetList(state, "equippedShardIds").Count);
        }

        // ── Reflection helpers ───────────────────────────────────────────

        private static Type StateType() =>
            TestTypeLookup.Find("G3MM4.Gameplay.Lobby.Data.LobbyState");

        private static object New() => Activator.CreateInstance(StateType());

        private static System.Collections.IList GetList(object state, string field) =>
            (System.Collections.IList)StateType().GetField(field).GetValue(state);

        private static string GetString(object state, string field) =>
            (string)StateType().GetField(field).GetValue(state);

        private static int GetInt(object state, string field) =>
            (int)StateType().GetField(field).GetValue(state);

        private static void MarkCompleted(object state, string caseId, string endingId)
        {
            MethodInfo m = StateType().GetMethod("MarkCompleted",
                BindingFlags.Public | BindingFlags.Instance);
            m.Invoke(state, new object[] { caseId, endingId });
        }

        private static bool HasCompleted(object state, string caseId) =>
            (bool)StateType().GetMethod("HasCompleted",
                BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { caseId });

        private static bool HasDiscovered(object state, string shardId) =>
            (bool)StateType().GetMethod("HasDiscovered",
                BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { shardId });

        private static string EndingFor(object state, string caseId) =>
            (string)StateType().GetMethod("EndingFor",
                BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { caseId });

        private static void SetEquipped(object state, string[] ids) =>
            StateType().GetMethod("SetEquippedShards",
                BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { ids });

        private static void AddShard(object state, string shardId) =>
            StateType().GetMethod("AddDiscoveredShard",
                BindingFlags.Public | BindingFlags.Instance)
                .Invoke(state, new object[] { shardId });
    }
}
