using System.Collections.Generic;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// Global player progress on the Lobby's "Cristal de Memoria" panel. Purely a view, rendered by
    /// <see cref="LobbyUI"/> whenever the <see cref="LobbyController.State"/> changes.
    /// </summary>
    [GlobalClass]
    public partial class LobbyStatsPanel : Node
    {
        [Export] public LobbyStatRow ShardsCountLabel { get; set; }
        [Export] public LobbyStatRow CasesCompletedLabel { get; set; }
        [Export] public LobbyStatRow InterrogationsLabel { get; set; }
        [Export] public LobbyStatRow TranslationsLabel { get; set; }
        [Export] public LobbyStatRow LastActiveLabel { get; set; }
        /// <summary>Discovered vocabulary over everything the registered cases offer.</summary>
        [Export] public Range VocabularyBar { get; set; }

        public void Render(LobbyState state)
        {
            if (state == null) return;

            var registry = LobbyController.Resolve(this)?.Registry;
            int totalCases = registry?.Cases?.Count ?? 0;
            LobbyStats.CountVocabulary(OfferedShardIds(registry), state, out int found, out int offered);

            CasesCompletedLabel?.Set("Casos resueltos", LobbyStats.OutOf(state.completedCaseIds.Count, totalCases));
            ShardsCountLabel?.Set("Vocabulario", LobbyStats.OutOf(found, offered));
            InterrogationsLabel?.Set("Interrogatorios ganados", state.npcsInterrogated.ToString());
            TranslationsLabel?.Set("Traducciones", state.translationPuzzlesSolved.ToString());
            LastActiveLabel?.Set("Último caso", LobbyStats.FormatCaseId(state.lastActiveCaseId));
            if (VocabularyBar != null) VocabularyBar.Value = offered > 0 ? (double)found / offered : 0d;
        }

        private static IEnumerable<string> OfferedShardIds(LobbyCaseRegistry registry)
        {
            if (registry?.Cases == null) yield break;
            foreach (var entry in registry.Cases)
            {
                if (entry?.CaseData?.AvailableShards == null) continue;
                foreach (var shard in entry.CaseData.AvailableShards)
                    if (shard != null) yield return shard.RuneId;
            }
        }
    }
}
