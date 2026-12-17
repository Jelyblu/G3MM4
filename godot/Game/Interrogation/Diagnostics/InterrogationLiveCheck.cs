using System;
using System.Threading.Tasks;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Interrogation.Diagnostics
{
    /// <summary>
    /// Headless live check (Scenes/Test/InterrogationLiveCheck.tscn) of the
    /// InterrogationTest scene: opens the interrogation, sends two player turns
    /// through the real input and SEND button, and expects each to come back as
    /// a parsed NPC answer that moves the cooperation bar. Exits 0 when both pass.
    /// </summary>
    public partial class InterrogationLiveCheck : Node
    {
        [Export] public InterrogationGameUI Interrogation { get; set; }
        [Export] public float TimeoutSeconds { get; set; } = 180f;
        [Export] public string[] PlayerLines { get; set; } =
        {
            "Good evening. Could you please tell me who booked Room 404?",
            "Thank you for your help. I would appreciate access to the room log, please.",
        };
        /// <summary>Off (or <c>-- --stay</c> on the command line): stay open after the turns, for screenshots.</summary>
        [Export] public bool QuitWhenDone { get; set; } = true;

        public override async void _Ready()
        {
            if (System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--stay") >= 0) QuitWhenDone = false;
            int failures = 0;
            try
            {
                var engine = Interrogation.Engine;
                if (!await WaitUntil(() => engine.State == ModelLoadState.Ready || engine.State == ModelLoadState.Failed)
                    || engine.State != ModelLoadState.Ready)
                {
                    GD.PrintErr($"[InterrogationLiveCheck] Engine {engine.State} {engine.LastError}");
                    GetTree().Quit(1);
                    return;
                }

                Interrogation.BeginInterrogation(null);
                foreach (string line in PlayerLines)
                    failures += await SendTurn(line);
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[InterrogationLiveCheck] {ex}");
                failures++;
            }
            if (G3MM4.Game.Shared.RequiredWire.Warnings != 0)
            {
                GD.PrintErr($"[InterrogationLiveCheck] a required export was left unwired ({G3MM4.Game.Shared.RequiredWire.Warnings})");
                failures++;
            }
            GD.Print(failures == 0 ? "[InterrogationLiveCheck] OK" : $"[InterrogationLiveCheck] FAILED ({failures})");
            if (QuitWhenDone) GetTree().Quit(failures == 0 ? 0 : 1);
        }

        private async Task<int> SendTurn(string line)
        {
            float before = Interrogation.CooperationLevel;
            int historyBefore = Interrogation.ConversationHistory.Count;
            bool finished = false;
            Action onFinished = () => finished = true;
            Interrogation.TurnFinished += onFinished;

            Interrogation.InputField.Text = line;
            Interrogation.SendButton.EmitSignal(BaseButton.SignalName.Pressed);
            bool done = await WaitUntil(() => finished);
            Interrogation.TurnFinished -= onFinished;

            var history = Interrogation.ConversationHistory;
            string answer = history.Count > historyBefore + 1 ? history[^1] : "(none)";
            float after = Interrogation.CooperationLevel;
            GD.Print($"[InterrogationLiveCheck] G3MM4: {line}\n  {answer}\n" +
                     $"  cooperation {before:0.000} -> {after:0.000} (bar {Interrogation.CooperationBar.Value:0.000}, label {Interrogation.CooperationLabel.Text})");

            if (!done) { GD.PrintErr("[InterrogationLiveCheck] timed out"); return 1; }
            if (Interrogation.ReplyWaiting.Visible) { GD.PrintErr("[InterrogationLiveCheck] the reply's waiting line stayed on"); return 1; }
            if (history.Count != historyBefore + 2) { GD.PrintErr("[InterrogationLiveCheck] no parsed NPC answer"); return 1; }
            if (Math.Abs(after - before) < 1e-6f) { GD.PrintErr("[InterrogationLiveCheck] cooperation did not move"); return 1; }
            if (Math.Abs((float)Interrogation.CooperationBar.Value - after) > 1e-4f) { GD.PrintErr("[InterrogationLiveCheck] bar out of sync"); return 1; }
            return 0;
        }

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) return false;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            return true;
        }
    }
}
