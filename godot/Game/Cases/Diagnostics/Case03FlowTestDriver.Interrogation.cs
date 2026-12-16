using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>The live interrogations of the Case03 flow test, and its waiting helpers.</summary>
    public partial class Case03FlowTestDriver
    {
        /// <summary>Live turns per NPC against the real model.</summary>
        [Export] public int LiveTurnCount { get; set; } = 2;
        /// <summary>Forced turns per NPC before the test gives up.</summary>
        [Export] public int MaxTurns { get; set; } = 12;
        /// <summary>Seconds one model answer may take.</summary>
        [Export] public float TurnTimeoutSeconds { get; set; } = 120f;

        // Case03's grammar targets: "must have" deductions tied to evidence for Cinder,
        // the past simple with finished time for Holloway.
        private static readonly string[] CinderLines =
        {
            "Good evening, Mr. Vale. I have read the foundry ledger and the scale ticket.",
            "Forty units went in, but the furnace melted only twenty-six. Someone must have taken fourteen chassis.",
            "The cart tracks at the slag gate are fresh. Somebody must have moved the chassis at night.",
            "The sealed manifest names the buyer account ASH-0. You must have seen that name before.",
            "I am not here to arrest you. Please tell me who collects the chassis at the slag gate.",
            "You must have met the buyer's workers. Who is the hand?",
        };

        private static readonly string[] HollowayLines =
        {
            "Good evening, Foreman Holloway. When did you sign the last chassis as melted?",
            "Last month forty units arrived, but you melted only twenty-six. What did you do with the other fourteen?",
            "Three weeks ago you signed the ledger at midnight. Who did you meet at the slag gate that night?",
            "I read the serial numbers yesterday. Did you sell those chassis to ASH-0 last winter?",
            "When did ASH-0 first pay you, and how much did they pay?",
            "Please answer clearly. Who took the carts out of the foundry last week?",
        };

        // Real turns against Ollama: the model answers in character and the bar moves.
        private async Task<bool> LiveTurns(CaseController controller, string guardName, string[] lines)
        {
            var ui = FindInScene<InterrogationGameUI>();
            var guard = Guard(guardName);
            if (!await Open(ui, guard)) return false;
            if (!await WaitUntil(() => ui.Engine?.State == ModelLoadState.Ready, TurnTimeoutSeconds)) return false;
            float start = ui.CooperationLevel;
            for (int turn = 0; turn < LiveTurnCount; turn++)
            {
                if (!await Turn(ui, lines[turn % lines.Length])) return false;
                if (turn == LiveTurnCount - 1) await Shot($"case03_interrogation_{guard.NpcProfile.NpcId}.png");
            }
            int answers = ui.ConversationHistory.Count(l => l.StartsWith("NPC:"));
            bool ok = Check(answers == LiveTurnCount, $"{guard.NpcProfile.DisplayName} answered {answers}/{LiveTurnCount} live turns");
            ok &= Check(ui.CooperationLevel != start, $"the live answers moved cooperation ({start:0.00} -> {ui.CooperationLevel:0.00})");
            ok &= Check(!controller.State.HasInterrogated(guard.NpcProfile), "no success yet, so the NPC is not marked");
            await CloseInterrogation();
            return ok;
        }

        // Frees the live engine and points the UI at the cooperative one, as swapping the component in Unity.
        private async Task<bool> SwapToCooperativeEngine()
        {
            var ui = FindInScene<InterrogationGameUI>();
            var live = ui.InferenceEngine;
            var scripted = new CooperativeNpcEngine { Name = "CooperativeNpcEngine" };
            ui.GetParent().AddChild(scripted);
            ui.InferenceEngine = scripted;
            live.QueueFree();
            await Frames(2);
            return Check(await WaitUntil(() => ui.Engine == scripted && scripted.State == ModelLoadState.Ready),
                "forcing success: the interrogation now runs on CooperativeNpcEngine");
        }

        private async Task<bool> Interrogate(CaseController controller, string guardName, string[] lines, string nextObjective)
        {
            var ui = FindInScene<InterrogationGameUI>();
            var guard = Guard(guardName);
            if (!await Open(ui, guard)) return false;
            int turns = 0;
            for (; turns < MaxTurns && !ui.HasSuccessfulResult; turns++)
                if (!await Turn(ui, lines[turns % lines.Length])) return false;

            if (!Check(ui.HasSuccessfulResult, $"{guard.NpcProfile.DisplayName} reaches full cooperation in {turns} forced turns")) return false;
            bool ok = Check(controller.State.HasInterrogated(guard.NpcProfile), $"{guard.NpcProfile.DisplayName} is marked interrogated");
            ok &= Check(controller.State.CurrentObjective.ObjectiveId == nextObjective,
                $"the case moves on to {nextObjective} ({controller.State.CurrentObjective.ObjectiveId})");
            return ok;
        }

        private async Task<bool> Open(InterrogationGameUI ui, CaseGuardInterrogationTarget2D guard)
        {
            await Click(guard.GlobalPosition);
            return Check(ui.IsInterrogationVisible && ui.NpcProfile == guard.NpcProfile,
                $"clicking {guard.Name} opens the interrogation with {guard.NpcProfile.DisplayName}");
        }

        private async Task<bool> Turn(InterrogationGameUI ui, string line)
        {
            bool finished = false;
            void OnTurn() => finished = true;
            ui.TurnFinished += OnTurn;
            ui.SubmitPlayerLine(line);
            bool answered = await WaitUntil(() => finished, TurnTimeoutSeconds);
            ui.TurnFinished -= OnTurn;
            if (answered) GD.Print($"{Tag}   cooperation {ui.CooperationLevel:0.00} after \"{line}\"");
            return answered;
        }

        private async Task CloseInterrogation()
        {
            var ui = FindInScene<InterrogationGameUI>();
            if (ui.CanExit) ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            Check(!ui.IsInterrogationVisible, "the exit button closes the interrogation");
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null) return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }

        private async Task StopAudioAndSettle()
        {
            // Quitting while an mp3 plays leaks its playback at exit; stop the music and let the mixer drop it.
            foreach (var player in GetTree().Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>())
                player.Stop();
            await Frames(10);
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition, float timeoutSeconds = 0f)
        {
            float timeout = timeoutSeconds > 0f ? timeoutSeconds : TimeoutSeconds;
            ulong deadline = Time.GetTicksMsec() + (ulong)(timeout * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr($"{Tag} timed out"); return false; }
                await Frames(1);
            }
            return true;
        }
    }
}
