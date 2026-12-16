using G3MM4.Cases;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>
    /// Marks the NPC interrogated and completes an <c>InterrogateNpc</c>
    /// objective when the interrogation succeeds.
    /// </summary>
    [GlobalClass]
    public partial class CaseInterrogationBinder : Node
    {
        [Export] public CaseController CaseController { get; set; }
        [Export] public InterrogationGameUI InterrogationUI { get; set; }
        [Export] public bool AdvanceObjectiveOnSuccess { get; set; } = true;

        public override void _EnterTree()
        {
            CaseController ??= SceneQuery.FindFirst<CaseController>(GetTree());
            InterrogationUI ??= SceneQuery.FindFirst<InterrogationGameUI>(GetTree());
            if (InterrogationUI == null) return;
            InterrogationUI.InterrogationSucceeded += HandleSuccess;
            InterrogationUI.InterrogationFailed += HandleFailure;
        }

        public override void _ExitTree()
        {
            if (InterrogationUI == null || !IsInstanceValid(InterrogationUI)) return;
            InterrogationUI.InterrogationSucceeded -= HandleSuccess;
            InterrogationUI.InterrogationFailed -= HandleFailure;
        }

        private void HandleSuccess(NPCProfile npc)
        {
            // The interrogation UI can outlive the case scene, so the controller may be gone.
            if (CaseController == null || !IsInstanceValid(CaseController))
                CaseController = CaseController.Active;
            if (CaseController == null) return;

            if (npc != null)
                CaseController.MarkNpcInterrogated(npc);

            if (AdvanceObjectiveOnSuccess &&
                CaseController.State.IsStarted &&
                !CaseController.State.IsCompleted &&
                CaseController.State.CurrentObjective.Type == CaseObjectiveType.InterrogateNpc)
            {
                CaseController.CompleteCurrentObjective();
            }
        }

        private void HandleFailure(NPCProfile npc)
        {
            string npcName = npc != null ? npc.DisplayName : "unknown NPC";
            GD.Print($"[CaseInterrogationBinder] Interrogation failed against {npcName}.");
        }
    }
}
