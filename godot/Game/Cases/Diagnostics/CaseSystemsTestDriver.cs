using System;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Detective.UI;
using G3MM4.Game.Inference;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>
    /// Scripted run of Scenes/Test/CaseSystemsTest.tscn: waits for the model, lets Marius finish
    /// the briefing, acknowledges it, scans the target object and waits for the streamed comment,
    /// printing each step. User args: --quit-when-done (exit 0 on success, 1 otherwise) and
    /// --shot=/abs.png (save the screen once the comment is in), --shot-briefing=/abs.png (the briefing).
    /// </summary>
    public partial class CaseSystemsTestDriver : Node
    {
        [Export] public CaseController Controller { get; set; }
        [Export] public InferenceEngineBase InferenceEngine { get; set; }
        [Export] public CaseInterestObject2D Target { get; set; }
        [Export] public CaseInterestInspectionUI InspectionUi { get; set; }
        [Export] public DetectiveCommunicatorUI Communicator { get; set; }
        [Export] public float TimeoutSeconds { get; set; } = 120f;

        private bool _shardEventSeen;

        public override void _EnterTree()
        {
            if (Controller != null) Controller.ShardDiscovered += HandleShard;
        }

        public override void _ExitTree()
        {
            if (Controller != null && IsInstanceValid(Controller)) Controller.ShardDiscovered -= HandleShard;
        }

        private void HandleShard(Shards.RuneShard shard)
        {
            _shardEventSeen = true;
            GD.Print($"[CaseSystemsTest] ShardDiscovered: {shard.DisplayName} ({shard.RuneId})");
        }

        public override async void _Ready()
        {
            bool ok = false;
            try { ok = await Run(); }
            catch (Exception ex) { GD.PrintErr($"[CaseSystemsTest] {ex}"); }
            if (!IsInstanceValid(this)) return;
            if (CaseController.UnwiredWarnings != 0)
            {
                GD.PrintErr($"[CaseSystemsTest] {CaseController.UnwiredWarnings} node(s) fell back for a missing CaseController wire");
                ok = false;
            }
            if (G3MM4.Game.Shared.RequiredWire.Warnings != 0)
            {
                GD.PrintErr($"[CaseSystemsTest] {G3MM4.Game.Shared.RequiredWire.Warnings} required export(s) left unwired");
                ok = false;
            }
            GD.Print(ok ? "[CaseSystemsTest] OK" : "[CaseSystemsTest] FAILED");

            var args = OS.GetCmdlineUserArgs();
            string shot = UserArg("--shot=");
            if (shot != null)
            {
                await Frames(10);
                GetViewport().GetTexture().GetImage().SavePng(shot);
            }
            // A few frames let the queued onComplete stop the typing loop; quitting mid-play leaks its stream.
            if (args.Contains("--quit-when-done")) { await Frames(30); GetTree().Quit(ok ? 0 : 1); }
        }

        private async Task<bool> Run()
        {
            var engine = InferenceEngineBase.Find(this, InferenceEngine);
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed)) return false;
            if (engine.State != ModelLoadState.Ready) { GD.PrintErr($"[CaseSystemsTest] Engine failed: {engine.LastError}"); return false; }

            // The Briefing objective opened the communicator; let Marius finish before anything else asks.
            await Frames(2);
            if (!await WaitUntil(() => !engine.IsGenerating)) return false;
            GD.Print($"[CaseSystemsTest] Briefing: {Communicator.AnswerLabel.Text.Trim()}");
            string briefingShot = UserArg("--shot-briefing=");
            if (briefingShot != null)
            {
                await Frames(10);
                GetViewport().GetTexture().GetImage().SavePng(briefingShot);
            }
            Communicator.AcknowledgeButton.EmitSignal(BaseButton.SignalName.Pressed);
            GD.Print($"[CaseSystemsTest] Objective after acknowledge: {Controller.State.CurrentObjective.ObjectiveId}");

            bool discovered = Target.Scan();
            GD.Print($"[CaseSystemsTest] Scan '{Target.DisplayName}' discovered={discovered} inventory={Controller.Inventory.DiscoveredShards.Count}");
            await Frames(2);
            if (!await WaitUntil(() => !engine.IsGenerating)) return false;
            string comment = InspectionUi.DetectiveLabel.Text.Trim();
            GD.Print($"[CaseSystemsTest] Marius: {comment}");
            bool waitingGone = !InspectionUi.MariusWaiting.Visible && !Communicator.AnswerWaiting.Visible;
            if (!waitingGone) GD.PrintErr("[CaseSystemsTest] a waiting line stayed on after Marius answered");
            return discovered && _shardEventSeen && comment.Length > 0 && waitingGone
                   && Communicator.AnswerLabel.Text.Trim().Length > 0;
        }

        private static string UserArg(string prefix) =>
            OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith(prefix))?.Substring(prefix.Length);

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr("[CaseSystemsTest] Timed out."); return false; }
                await Frames(1);
            }
            return true;
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
