using System.Collections.Generic;
using G3MM4.Gameplay.Lobby.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// Renders global player-progress stats on the Lobby side panel.
    /// Purely a view — called by <see cref="LobbyUI"/> whenever the
    /// <see cref="LobbyController.State"/> changes.
    /// </summary>
    public class LobbyStatsPanel : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _shardsCountLabel;
        [SerializeField] private TextMeshProUGUI _casesCompletedLabel;
        [SerializeField] private TextMeshProUGUI _interrogationsLabel;
        [SerializeField] private TextMeshProUGUI _translationsLabel;
        [SerializeField] private TextMeshProUGUI _lastActiveLabel;
        [Tooltip("Filled image showing discovered vocabulary over everything the registered cases offer.")]
        [SerializeField] private Image _vocabularyBar;

        public void Render(LobbyState state)
        {
            if (state == null) return;

            var registry = LobbyController.Active != null ? LobbyController.Active.Registry : null;
            int totalCases = registry != null ? registry.Cases.Count : 0;
            CountVocabulary(registry, state, out int found, out int offered);

            Set(_casesCompletedLabel, "Casos resueltos", OutOf(state.completedCaseIds.Count, totalCases));
            Set(_shardsCountLabel, "Vocabulario", OutOf(found, offered));
            Set(_interrogationsLabel, "Interrogatorios ganados", state.npcsInterrogated.ToString());
            Set(_translationsLabel, "Traducciones", state.translationPuzzlesSolved.ToString());
            Set(_lastActiveLabel, "Último caso", FormatCaseId(state.lastActiveCaseId));
            if (_vocabularyBar != null) _vocabularyBar.fillAmount = offered > 0 ? (float)found / offered : 0f;
        }

        private static string OutOf(int value, int total) => total > 0 ? $"{value}/{total}" : value.ToString();

        // Only shards some registered case offers count, so the bar can actually reach full.
        private static void CountVocabulary(LobbyCaseRegistry registry, LobbyState state, out int found, out int offered)
        {
            var ids = new HashSet<string>();
            if (registry != null)
                foreach (var entry in registry.Cases)
                {
                    if (entry.CaseData == null || entry.CaseData.AvailableShards == null) continue;
                    foreach (var shard in entry.CaseData.AvailableShards)
                        if (shard != null && !string.IsNullOrEmpty(shard.RuneId)) ids.Add(shard.RuneId);
                }
            offered = ids.Count;
            found = 0;
            foreach (var id in ids) if (state.HasDiscovered(id)) found++;
        }

        // Label on the left, value on the right of the same line: a zero-height line break
        // lets one TMP label hold both alignments.
        private static void Set(TextMeshProUGUI label, string name, string value)
        {
            if (label == null) return;
            label.text = $"{name}<line-height=0>\n<align=right><color=#FFC85C>{value}</color>";
        }

        // Save files store ids ("case_01"); the panel shows them the way a player would say them.
        private static string FormatCaseId(string caseId)
        {
            if (string.IsNullOrEmpty(caseId)) return "—";
            return caseId.StartsWith("case_") ? "Caso " + caseId.Substring(5) : caseId;
        }
    }
}
