using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Cases.Data;
using G3MM4.Gameplay.Interrogation.Runtime.UI;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime
{
    public class CaseInterrogationBinder : MonoBehaviour
    {
        [SerializeField] private CaseController _caseController;
        [SerializeField] private InterrogationGameUI _interrogationUI;
        [SerializeField] private bool _advanceObjectiveOnSuccess = true;

        private void Awake()
        {
            if (_caseController == null)
                _caseController = FindFirstObjectByType<CaseController>();
            if (_interrogationUI == null)
                _interrogationUI = FindFirstObjectByType<InterrogationGameUI>();
        }

        private void OnEnable()
        {
            if (_interrogationUI == null)
                return;

            _interrogationUI.InterrogationSucceeded += HandleSuccess;
            _interrogationUI.InterrogationFailed += HandleFailure;
        }

        private void OnDisable()
        {
            if (_interrogationUI == null)
                return;

            _interrogationUI.InterrogationSucceeded -= HandleSuccess;
            _interrogationUI.InterrogationFailed -= HandleFailure;
        }

        private void HandleSuccess(NPCProfile npc)
        {
            if (_caseController == null)
                return;

            if (npc != null)
                _caseController.MarkNpcInterrogated(npc);

            if (_advanceObjectiveOnSuccess &&
                _caseController.State.IsStarted &&
                !_caseController.State.IsCompleted &&
                _caseController.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc)
            {
                _caseController.CompleteCurrentObjective();
            }
        }

        private void HandleFailure(NPCProfile npc)
        {
            string npcName = npc != null ? npc.DisplayName : "unknown NPC";
            Debug.Log($"[CaseInterrogationBinder] Interrogation failed against {npcName}.");
        }
    }
}
