using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Reconstruction.UI;
using G3MM4.Reconstruction;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>The case steps of <see cref="Case02FlowTestDriver"/> and its waiting helpers.</summary>
    public partial class Case02FlowTestDriver
    {
        private static readonly string[] LiveLines =
        {
            "Please, could you explain what happened in the clinic?",
            "I respect your work. Could you tell me who removed the module?",
        };

        private async Task<bool> ScanAll(CaseController controller, InferenceEngineBase engine)
        {
            var objects = FindAllInScene<CaseInterestObject2D>().Where(o => o.IsUseful).ToArray();
            if (!Check(objects.Length == 5, $"five useful interest objects ({objects.Length})")) return false;

            // The first one through a real click, so CaseInterestInput2D is exercised too.
            Click(GetViewport().GetCanvasTransform() * objects[0].GlobalPosition);
            await Frames(2);
            if (!Check(objects[0].HasBeenScanned, $"a click on '{objects[0].DisplayName}' scans it")) return false;
            foreach (var obj in objects.Skip(1))
            {
                if (!await WaitIdle(engine)) return false;
                obj.Scan();
                await Frames(2);
            }
            if (!await WaitIdle(engine)) return false;
            await Frames(2);
            return Check(objects.All(o => controller.Inventory.IsDiscovered(o.RewardShard)), "every scanned shard is in the inventory");
        }

        private async Task<bool> Interrogate(CaseController controller, InferenceEngineBase engine, string guardName, string who, string shot)
        {
            var guard = FindNode<CaseGuardInterrogationTarget2D>($"World/Interrogation_Targets/{guardName}");
            var ui = FindNode<InterrogationGameUI>("Case02Interrogation/InterrogationUI");
            if (!Check(guard != null && ui != null && guard.CanStartInterrogation(), $"{who} can be interrogated")) return false;
            guard.StartInterrogation();
            await Frames(2);
            if (!Check(ui.IsInterrogationVisible && ui.NpcProfile == guard.NpcProfile, $"the interrogation room opens on {who}")) return false;
            var assist = ui.FindChildren("*", "", true, false).OfType<InterrogationAssistController>().FirstOrDefault();
            if (!Check(assist != null && assist.Difficulty == Difficulty, $"the assist runs in {assist?.Difficulty}")) return false;

            for (int i = 0; i < LiveTurnsPerInterrogation; i++)
            {
                if (!await WaitUntil(() => !ui.IsGenerating && !engine.IsGenerating)) return false;
                int before = ui.ConversationHistory.Count;
                ui.SubmitPlayerLine(LiveLines[i % LiveLines.Length]);
                if (!await WaitUntil(() => !ui.IsGenerating && ui.ConversationHistory.Count > before)) return false;
                GD.Print($"{Tag} {who}: {ui.ConversationHistory.Last()} (cooperation {ui.CooperationLevel:0.00})");
            }
            if (!await WaitIdle(engine)) return false;
            if (shot != null) await Shot(shot);

            if (!ui.HasSuccessfulResult)
            {
                // Forced: what CaseInterrogationBinder does when InterrogationSucceeded fires.
                GD.Print($"{Tag} forced success for {who} (cooperation {ui.CooperationLevel:0.00} after {LiveTurnsPerInterrogation} live turns)");
                controller.MarkNpcInterrogated(guard.NpcProfile);
                controller.CompleteCurrentObjective();
            }
            if (!Check(ui.CanExit, $"the room lets the player leave after {who} answered")) return false;
            ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            return Check(!ui.IsInterrogationVisible, $"leaving closes the room ({who})");
        }

        private async Task<bool> SolveReconstruction(CaseController controller)
        {
            var recon = FindNode<ReconstructionGameUI>("Case02_ReconstructionUI");
            if (!await WaitUntil(() => recon.IsOpen)) return false;
            Check(true, "the binder opens the simulation once the interrogation room is closed");
            var puzzle = controller.State.CurrentObjective.ReconstructionPuzzle;
            if (!Check(recon.CurrentPuzzle == puzzle, $"it opens the objective's puzzle ({puzzle?.PuzzleId})")) return false;
            await Frames(10);
            await Shot("case02_reconstruction.png");
            if (!await CloseAndReopen(recon, puzzle)) return false;

            // Drop the target words into the answer line in order, as a drag would.
            foreach (string word in ReconstructionTokenizer.Tokenize(puzzle.TargetSentence))
            {
                var tile = recon.BankZone.GetTiles().FirstOrDefault(t => ReconstructionTokenizer.SameWord(t.Word, word));
                if (!Check(tile != null, $"the bank holds '{word}'")) return false;
                tile.AcceptDrop(recon.AnswerZone, recon.AnswerZone.GetChildCount());
            }
            await Frames(2);
            recon.CheckButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            GD.Print($"{Tag} Verdict: {recon.VerdictLabel.Text}");
            await Shot("case02_reconstruction_solved.png");
            recon.CloseButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            return Check(!recon.IsOpen, "the simulation closes");
        }

        // Closing an unsolved simulation must not dead-end the case: the reopen button brings it back.
        private async Task<bool> CloseAndReopen(ReconstructionGameUI recon, IReconstructionPuzzle puzzle)
        {
            Click(recon.CloseButton.GetGlobalRect().GetCenter());
            await Frames(3);
            var reopen = FindNode<BaseButton>("Case02_Canvas/Canvas/ReopenReconstructionButton");
            if (!Check(!recon.IsOpen && reopen != null && reopen.IsVisibleInTree(), "closing the simulation shows 'Abrir simulación'")) return false;
            Click(reopen.GetGlobalRect().GetCenter());
            await Frames(3);
            if (!Check(recon.IsOpen && recon.CurrentPuzzle == puzzle, "a click on 'Abrir simulación' reopens the objective's puzzle")) return false;
            await Frames(2);
            return Check(!reopen.IsVisibleInTree(), "the reopen button hides while the simulation is open");
        }

        private bool ExpectObjective(CaseController controller, string objectiveId) =>
            Check(!controller.State.IsCompleted && controller.State.CurrentObjective.ObjectiveId == objectiveId,
                $"objective is '{objectiveId}' ({controller.State.CurrentObjective.ObjectiveId})");

        private void Click(Vector2 screen)
        {
            GetViewport().PushInput(new InputEventMouseMotion { Position = screen, GlobalPosition = screen }, true);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = screen, GlobalPosition = screen }, true);
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = screen, GlobalPosition = screen }, true);
        }

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            return condition;
        }

        private T FindNode<T>(string path) where T : class =>
            GetTree().CurrentScene?.GetNodeOrNull(path) as T;

        private T FindInScene<T>() where T : Node => FindAllInScene<T>().FirstOrDefault();

        private T[] FindAllInScene<T>() where T : Node
        {
            var scene = GetTree().CurrentScene;
            return scene == null ? Array.Empty<T>() : scene.FindChildren("*", "", true, false).OfType<T>().ToArray();
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null) return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }

        private async Task<bool> WaitIdle(InferenceEngineBase engine)
        {
            await Frames(2);
            return await WaitUntil(() => !engine.IsGenerating);
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr($"{Tag} timed out"); return false; }
                await Frames(1);
            }
            return true;
        }
    }
}
