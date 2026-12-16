using System.Collections;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Cases.Runtime;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Shards.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace G3MM4.Gameplay.Lobby.Runtime
{
    /// <summary>
    /// Drop-in bridge that connects a case scene (Case01Test / Case02Test)
    /// back to <see cref="LobbyController"/>. On enable it looks up the
    /// active <see cref="CaseController"/> and forwards its progression
    /// events (shards, interrogations, translation puzzles) plus the final
    /// <c>CaseCompleted</c> callback into the Lobby's persisted state.
    ///
    /// When the case ends, it optionally waits for a scripted "outro" delay
    /// so a UI can show the ending summary before the scene loads back to
    /// the Lobby.
    /// </summary>
    [DisallowMultipleComponent]
    public class LobbyReturnBridge : MonoBehaviour
    {
        [Header("Return")]
        [Tooltip("Scene name to load after the case ends. Leave empty to disable auto-return.")]
        [SerializeField] private string _lobbySceneName = "Lobby";

        [Tooltip("Seconds to wait before loading the Lobby scene so the ending panel can be read.")]
        [Min(0f)]
        [SerializeField] private float _returnDelaySeconds = 4f;

        [Header("Forwarding")]
        [Tooltip("Also report ShardDiscovered events to the Lobby so global vocabulary tracks correctly.")]
        [SerializeField] private bool _forwardShards = true;

        [Tooltip("Also report NpcInterrogated events to the Lobby.")]
        [SerializeField] private bool _forwardInterrogations = true;

        private CaseController _caseController;

        private void OnEnable()
        {
            _caseController = CaseController.Active;
            if (_caseController == null)
            {
                Debug.LogWarning("[LobbyReturnBridge] No active CaseController found; disabling.");
                enabled = false;
                return;
            }

            _caseController.CaseCompleted += HandleCaseCompleted;
            if (_forwardShards) _caseController.ShardDiscovered += HandleShardDiscovered;
            if (_forwardInterrogations) _caseController.NpcInterrogated += HandleNpcInterrogated;
        }

        private void OnDisable()
        {
            if (_caseController == null) return;
            _caseController.CaseCompleted -= HandleCaseCompleted;
            _caseController.ShardDiscovered -= HandleShardDiscovered;
            _caseController.NpcInterrogated -= HandleNpcInterrogated;
        }

        private void HandleShardDiscovered(RuneShard shard)
        {
            if (shard == null) return;
            LobbyController.Active?.ReportShardDiscovered(shard.RuneId);
        }

        private void HandleNpcInterrogated(NPCProfile npc)
        {
            _ = npc;
            LobbyController.Active?.ReportNpcInterrogated();
        }

        private void HandleCaseCompleted(CaseData caseData)
        {
            var lobby = LobbyController.Active;
            if (lobby == null || caseData == null)
            {
                Debug.LogWarning("[LobbyReturnBridge] No LobbyController active — case completion not persisted.");
                return;
            }

            string endingId = _caseController != null && _caseController.State != null
                ? _caseController.State.SelectedEndingId
                : "";
            lobby.ReportCaseCompleted(caseData, endingId);

            if (!string.IsNullOrWhiteSpace(_lobbySceneName))
                StartCoroutine(ReturnAfterDelay());
        }

        private IEnumerator ReturnAfterDelay()
        {
            if (_returnDelaySeconds > 0f)
                yield return new WaitForSeconds(_returnDelaySeconds);
            if (!string.IsNullOrWhiteSpace(_lobbySceneName))
                SceneManager.LoadScene(_lobbySceneName, LoadSceneMode.Single);
        }
    }
}
