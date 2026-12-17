using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Detective.UI;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>The briefing and scanning steps of <see cref="Case03FlowTestDriver"/>.</summary>
    public partial class Case03FlowTestDriver
    {
        // Marius streams the briefing in the communicator; ENTENDIDO completes the objective.
        private async Task<bool> Briefing(CaseController controller)
        {
            var engine = GetTree().CurrentScene.GetNodeOrNull<InferenceEngineBase>("Case03Interrogation/GemmaEngine");
            var communicator = FindInScene<DetectiveCommunicatorUI>();
            if (!Check(engine != null && communicator != null, "the scene has its engine and the communicator")) return false;
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed, TurnTimeoutSeconds)) return false;
            await Frames(2);
            if (!await WaitUntil(() => !engine.IsGenerating, TurnTimeoutSeconds)) return false;
            if (!Check(communicator.Window.Visible && communicator.AnswerLabel.Text.Trim().Length > 0, "the communicator opens on Marius's briefing")) return false;
            GD.Print($"{Tag} Marius briefing: {communicator.AnswerLabel.Text.Trim()}");
            if (!Check(!communicator.AnswerWaiting.Visible, "the communicator's waiting line is gone after the briefing")) return false;
            await Shot("case03_briefing.png");
            await ClickScreen(communicator.AcknowledgeButton.GetGlobalRect().GetCenter());
            return Check(!communicator.Window.Visible && controller.State.CurrentObjective.ObjectiveId == "obj_scan_ledger",
                $"ENTENDIDO closes the briefing and moves on ({controller.State.CurrentObjective.ObjectiveId})");
        }

        private async Task<bool> ScanAllShards(CaseController controller)
        {
            var card = FindInScene<CaseInterestInspectionUI>();
            var engine = GetTree().CurrentScene.GetNodeOrNull<InferenceEngineBase>("Case03Interrogation/GemmaEngine");
            if (!Check(card != null, "the scene has an inspection card")) return false;
            var shards = FindAllInScene<CaseInterestObject2D>();
            foreach (var shard in shards)
            {
                await Click(shard.GlobalPosition);
                if (!Check(shard.HasBeenScanned && controller.Inventory.IsDiscovered(shard.RewardShard),
                        $"clicking '{shard.DisplayName}' scans {shard.RewardShard.RuneId}")) return false;
                if (!Check(card.Root.Visible, $"the inspection card shows '{card.TitleLabel.Text}'")) return false;
                if (shard == shards.Last()) break;
                // Read Marius's comment before closing, as a player would. Closing cards 26 ms into their
                // requests once hung Ollama's runner (an Ollama bug the engine now avoids by never
                // dropping a cancelled request), and a test should not lean on that guard.
                if (!await WaitUntil(() => card.DetectiveLabel.Text.Trim().Length > 0 && !engine.IsGenerating, TurnTimeoutSeconds)) return false;
                if (!Check(!card.MariusWaiting.Visible, $"the waiting line is gone from '{card.TitleLabel.Text}'")) return false;
                if (shard == shards.First()) await Shot("case03_inspection.png");
                await CloseCard(card);
            }
            var gate = FindInScene<CaseRelevantObjectGate>();
            bool ok = Check(gate.IsUnlocked, "the Holloway gate unlocks after the six scans");
            ok &= Check(card.Root.Visible && card.TitleLabel.Text == gate.Title, $"the card shows the gate's message ('{card.TitleLabel.Text}')");
            await CloseCard(card);
            ok &= Check(controller.State.CurrentObjective.ObjectiveId == "obj_interrogate_cinder",
                $"the gate moves the case to the Cinder interrogation ({controller.State.CurrentObjective.ObjectiveId})");
            ok &= Check(Guard("Guard_Holloway").CanStartInterrogation(), "Holloway can now be questioned");
            return ok && await WaitUntil(() => !engine.IsGenerating, TurnTimeoutSeconds);
        }

        private async Task CloseCard(CaseInterestInspectionUI card)
        {
            await ClickScreen(card.CloseButton.GetGlobalRect().GetCenter());
            Check(!card.Root.Visible, "the card's close button hides it");
        }

        private async Task ClickScreen(Vector2 screen)
        {
            GetViewport().PushInput(new InputEventMouseMotion { Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
            foreach (bool pressed in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
        }
    }
}
