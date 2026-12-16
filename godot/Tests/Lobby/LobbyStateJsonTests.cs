using G3MM4.Interrogation;
using G3MM4.Lobby;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>The save file keeps Unity's JsonUtility schema, so old saves still load.</summary>
    public class LobbyStateJsonTests
    {
        [Test]
        public void RoundTrip_KeepsEveryField()
        {
            var state = new LobbyState { lastActiveCaseId = "case02", npcsInterrogated = 4, translationPuzzlesSolved = 2,
                interrogationDifficulty = InterrogationDifficulty.Medium };
            state.MarkCompleted("case01", "metal_heart");
            state.AddDiscoveredShard("case01_room");
            state.SetEquippedShards(new[] { "case01_room" });

            var back = LobbyStateJson.FromJson(LobbyStateJson.ToJson(state));

            CollectionAssert.AreEqual(state.completedCaseIds, back.completedCaseIds);
            CollectionAssert.AreEqual(state.selectedEndingIdsByCase, back.selectedEndingIdsByCase);
            CollectionAssert.AreEqual(state.discoveredShardIds, back.discoveredShardIds);
            CollectionAssert.AreEqual(state.equippedShardIds, back.equippedShardIds);
            Assert.AreEqual("case02", back.lastActiveCaseId);
            Assert.AreEqual(4, back.npcsInterrogated);
            Assert.AreEqual(2, back.translationPuzzlesSolved);
            Assert.AreEqual(InterrogationDifficulty.Medium, back.interrogationDifficulty);
        }

        [Test]
        public void ToJson_UsesUnityFieldNames_AndEnumNumbers()
        {
            string json = LobbyStateJson.ToJson(new LobbyState());
            StringAssert.Contains("\"completedCaseIds\"", json);
            StringAssert.Contains("\"interrogationDifficulty\": 2", json);
            StringAssert.Contains("\"schemaVersion\": 3", json);
        }

        [Test]
        public void Migrate_V0SaveWithMissingLists_FillsThemAndStampsV3()
        {
            var state = LobbyStateJson.FromJson("{\"completedCaseIds\":null,\"equippedShardIds\":null,\"schemaVersion\":0}");
            LobbyStateJson.MigrateIfNeeded(state);
            Assert.NotNull(state.completedCaseIds);
            Assert.NotNull(state.equippedShardIds);
            Assert.AreEqual(3, state.schemaVersion);
        }
    }
}
