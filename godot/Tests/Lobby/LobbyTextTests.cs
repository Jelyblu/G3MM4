using G3MM4.Cases;
using G3MM4.Lobby;
using NUnit.Framework;

namespace G3MM4.Tests
{
    /// <summary>The Lobby view texts (CaseSelectionButton, LobbyCaseFileView, LobbyStatsPanel), moved to Core with the Godot port.</summary>
    public class LobbyTextTests
    {
        [TestCase(CaseAvailability.Locked, "BLOQUEADO")]
        [TestCase(CaseAvailability.Completed, "RESUELTO · metal_heart")]
        [TestCase(CaseAvailability.InProgress, "EN CURSO")]
        [TestCase(CaseAvailability.Available, "LISTO")]
        public void CardStatus(CaseAvailability availability, string expected) =>
            Assert.AreEqual(expected, LobbyCaseFileText.CardStatus(availability, "metal_heart"));

        [TestCase(CaseAvailability.Locked, "BLOQUEADO")]
        [TestCase(CaseAvailability.Completed, "REPETIR")]
        [TestCase(CaseAvailability.InProgress, "CONTINUAR")]
        [TestCase(CaseAvailability.Available, "ENTRAR")]
        public void EnterLabel(CaseAvailability availability, string expected) =>
            Assert.AreEqual(expected, LobbyCaseFileText.EnterLabel(availability));

        [Test]
        public void LockedStatus_NamesTheMissingCases()
        {
            Assert.AreEqual("BLOQUEADO — antes resuelve: Crystal Vows.", LobbyCaseFileText.Status(CaseAvailability.Locked, "Crystal Vows", ""));
            Assert.AreEqual("BLOQUEADO — resuelve antes los casos anteriores.", LobbyCaseFileText.Status(CaseAvailability.Locked, "", ""));
        }

        [Test]
        public void Teaser_FallsBackToMariusLine()
        {
            Assert.AreEqual("[i]Marius aún no ha abierto este expediente.[/i]", LobbyCaseFileText.Teaser("  "));
            Assert.AreEqual("[i]Smoke.[/i]", LobbyCaseFileText.Teaser("Smoke."));
        }

        [Test]
        public void OutOf_ShowsTheTotalOnlyWhenThereIsOne()
        {
            Assert.AreEqual("1/3", LobbyStats.OutOf(1, 3));
            Assert.AreEqual("4", LobbyStats.OutOf(4, 0));
        }

        [Test]
        public void FormatCaseId_ReadsLikeAPlayer()
        {
            Assert.AreEqual("Caso 01", LobbyStats.FormatCaseId("case_01"));
            Assert.AreEqual("case02_ecos", LobbyStats.FormatCaseId("case02_ecos"));
            Assert.AreEqual("—", LobbyStats.FormatCaseId(""));
        }

        [Test]
        public void CountVocabulary_OnlyCountsOfferedShardsOnce()
        {
            var state = new LobbyState();
            state.AddDiscoveredShard("a");
            state.AddDiscoveredShard("stray");
            LobbyStats.CountVocabulary(new[] { "a", "b", "a", "", null }, state, out int found, out int offered);
            Assert.AreEqual(1, found);
            Assert.AreEqual(2, offered);
        }

        [Test]
        public void ScenePath_UsesWorldSceneNameOrTheIdFormat()
        {
            Assert.AreEqual("res://Scenes/Cases/Case01Test.tscn",
                LobbyCaseScenes.ScenePath(LobbyCaseScenes.SceneName("Case01Test", "case_01", "{0}Test"), LobbyCaseScenes.DefaultPathFormat));
            Assert.AreEqual("case_01Test", LobbyCaseScenes.SceneName(" ", "case_01", "{0}Test"));
            Assert.AreEqual("res://Scenes/Test/X.tscn", LobbyCaseScenes.ScenePath("X", "res://Scenes/Test/{0}.tscn"));
        }
    }
}
