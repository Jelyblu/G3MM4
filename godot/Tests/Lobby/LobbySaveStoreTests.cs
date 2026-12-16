using System.Collections.Generic;
using System.IO;
using G3MM4.Interrogation;
using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>LobbySaveService's file handling, which Unity had no EditMode test for (it wrote to persistentDataPath).</summary>
    public class LobbySaveStoreTests
    {
        private string _dir;
        private List<string> _warnings;
        private LobbySaveStore _store;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "g3mm4_lobby_tests_" + System.Guid.NewGuid().ToString("N"));
            _warnings = new List<string>();
            _store = new LobbySaveStore(_dir, _warnings.Add, _warnings.Add);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void FileName_KeepsTheUnitySchema() =>
            Assert.AreEqual("g3mm4_lobby_slot2.json", Path.GetFileName(_store.PathForSlot(2)));

        [Test]
        public void MissingFile_LoadsFreshState()
        {
            var state = _store.Load(0);
            Assert.AreEqual(0, state.completedCaseIds.Count);
            Assert.AreEqual(0, _warnings.Count);
        }

        [Test]
        public void SaveThenLoad_RoundTrips()
        {
            var state = new LobbyState { lastActiveCaseId = "case_01", interrogationDifficulty = InterrogationDifficulty.Medium };
            state.MarkCompleted("case_01", "metal_heart");
            state.AddDiscoveredShard("case01_room");
            _store.Save(state, 0);

            var loaded = _store.Load(0);
            Assert.AreEqual("case_01", loaded.lastActiveCaseId);
            Assert.AreEqual("metal_heart", loaded.EndingFor("case_01"));
            Assert.IsTrue(loaded.HasDiscovered("case01_room"));
            Assert.AreEqual(InterrogationDifficulty.Medium, loaded.interrogationDifficulty);
        }

        [Test]
        public void SecondSave_ReplacesAndKeepsBackup()
        {
            _store.Save(new LobbyState { npcsInterrogated = 1 }, 0);
            _store.Save(new LobbyState { npcsInterrogated = 2 }, 0);

            string path = _store.PathForSlot(0);
            Assert.AreEqual(2, _store.Load(0).npcsInterrogated);
            Assert.IsTrue(File.Exists(path + ".bak"));
            Assert.IsFalse(File.Exists(path + ".tmp"));
            Assert.That(File.ReadAllText(path + ".bak"), Does.Contain("\"npcsInterrogated\": 1"));
        }

        [Test]
        public void Difficulty_IsSavedAsANumber()
        {
            _store.Save(new LobbyState { interrogationDifficulty = InterrogationDifficulty.Easy }, 0);
            Assert.That(File.ReadAllText(_store.PathForSlot(0)), Does.Contain("\"interrogationDifficulty\": 0"));
        }

        [Test]
        public void CorruptedFile_IsPreservedAndFreshStateReturned()
        {
            Directory.CreateDirectory(_dir);
            string path = _store.PathForSlot(0);
            File.WriteAllText(path, "{ not json");

            var state = _store.Load(0);
            Assert.AreEqual(0, state.completedCaseIds.Count);
            Assert.IsFalse(File.Exists(path));
            Assert.AreEqual("{ not json", File.ReadAllText(path + ".corrupted"));
            Assert.AreEqual(1, _warnings.Count);
        }

        [Test]
        public void OldSave_IsMigratedOnLoad()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_store.PathForSlot(0), "{\"schemaVersion\":1,\"completedCaseIds\":[\"case_01\"]}");
            var state = _store.Load(0);
            Assert.AreEqual(3, state.schemaVersion);
            Assert.AreEqual(InterrogationDifficulty.Hard, state.interrogationDifficulty);
            Assert.IsNotNull(state.equippedShardIds);
        }

        [Test]
        public void Clear_DeletesTheSlotAndIgnoresAMissingFile()
        {
            _store.Save(new LobbyState(), 1);
            _store.Clear(1);
            Assert.IsFalse(File.Exists(_store.PathForSlot(1)));
            _store.Clear(1);
            Assert.AreEqual(0, _warnings.Count);
        }
    }
}
