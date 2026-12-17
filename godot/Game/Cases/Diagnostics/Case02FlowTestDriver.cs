using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Detective.UI;
using G3MM4.Game.Inference;
using G3MM4.Game.Lobby;
using G3MM4.Game.Lobby.UI;
using G3MM4.Inference;
using G3MM4.Interrogation;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>
    /// Scripted Case02 run from Scenes/Test/Case02FlowTest.tscn, on save slot 92: Case01 marked done so
    /// Case02 unlocks, Medium difficulty, Lobby → Case02 through the case file's ENTER button, Marius's
    /// briefing acknowledged, the five objects scanned (the first by a mouse click), Kade and Solace
    /// interrogated with live turns through SEND, the reconstruction solved by dropping tiles and
    /// pressing CHECK, an ending picked on the decision panel, and the bridge's return to the Lobby.
    /// Interrogations are not won live (cooperation needs ~6 strong turns): after two live turns the
    /// driver does what <c>CaseInterrogationBinder</c> does on success, and says so.
    /// User args: --quit-when-done (exit 0 on success) and --shots-dir=/abs (1920x1080 PNGs).
    /// </summary>
    public partial class Case02FlowTestDriver : Node
    {
        private const string Tag = "[Case02Flow]";
        private static Case02FlowTestDriver s_instance;

        [Export] public CaseData Case01 { get; set; }
        [Export] public CaseData Case02 { get; set; }
        [Export] public int TestSaveSlot { get; set; } = 92;
        [Export] public InterrogationDifficulty Difficulty { get; set; } = InterrogationDifficulty.Medium;
        [Export] public int LiveTurnsPerInterrogation { get; set; } = 2;
        [Export] public int EndingIndex { get; set; } = 1;
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";
        [Export] public float TimeoutSeconds { get; set; } = 240f;

        public override void _EnterTree()
        {
            if (s_instance != null && IsInstanceValid(s_instance) && s_instance != this) { QueueFree(); return; }
            s_instance = this;
        }

        public override async void _Ready()
        {
            if (s_instance != this) return;
            // The Lobby and the case replace the current scene; the driver lives under the root.
            CallDeferred(Node.MethodName.Reparent, GetTree().Root);
            bool ok = false;
            var lobby = LobbyController.RunningForDiagnostics;
            int previousSlot = lobby?.SaveSlot ?? 0;
            try { ok = await Run(lobby); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            ok &= Check(CaseController.UnwiredWarnings == 0, $"no node fell back for a missing CaseController wire ({CaseController.UnwiredWarnings})");
            ok &= Check(G3MM4.Game.Shared.RequiredWire.Warnings == 0, $"no required export was left unwired ({G3MM4.Game.Shared.RequiredWire.Warnings})");
            if (lobby != null && IsInstanceValid(lobby))
            {
                lobby.ResetProgress();
                foreach (var f in new[] { ".bak", ".tmp", ".corrupted" }) File.Delete(LobbySaveService.PathForSlot(TestSaveSlot) + f);
                lobby.UseSaveSlot(previousSlot);
            }
            GD.Print(ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (!OS.GetCmdlineUserArgs().Contains("--quit-when-done")) return;
            foreach (var player in GetTree().Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>())
                player.Stop();
            await Frames(10);
            GetTree().Quit(ok ? 0 : 1);
        }

        private async Task<bool> Run(LobbyController lobby)
        {
            if (!Check(lobby != null, "LobbyController autoload is active")) return false;
            lobby.UseSaveSlot(TestSaveSlot);
            lobby.ResetProgress();
            lobby.ReportCaseCompleted(Case01, "loyal_to_chaos");
            lobby.SetInterrogationDifficulty(Difficulty);
            InterrogationDifficultySession.Clear();
            await Frames(2);

            GetTree().ChangeSceneToFile(LobbyScenePath);
            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            await Frames(60);
            var card = FindAllInScene<CaseSelectionButton>().ElementAtOrDefault(1);
            if (!Check(card != null, "the Lobby lists Case02")) return false;
            card.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            var file = FindInScene<LobbyCaseFileView>();
            if (!Check(!file.EnterButton.Disabled, "Case02 is unlocked by Case01")) return false;
            file.EnterButton.EmitSignal(BaseButton.SignalName.Pressed);

            if (!await WaitUntil(() => GetTree().CurrentScene?.Name == "Case02Test" && CaseController.RunningForDiagnostics?.State.IsStarted == true)) return false;
            var controller = CaseController.RunningForDiagnostics;
            Check(true, "the Lobby entered Case02Test");
            if (!Check(InterrogationDifficultySession.Current == Difficulty, $"EnterCase handed the difficulty over ({InterrogationDifficultySession.Current})")) return false;
            if (!Check(LobbySaveService.Load(TestSaveSlot).lastActiveCaseId == Case02.CaseId, "the save records Case02 as active")) return false;

            var engine = FindNode<InferenceEngineBase>("Case02Interrogation/GemmaEngine");
            if (!Check(engine != null, "the scene's interrogation engine exists")) return false;
            if (!await WaitUntil(() => engine.State is ModelLoadState.Ready or ModelLoadState.Failed)) return false;
            if (!Check(engine.State == ModelLoadState.Ready, $"the engine is ready ({engine.LastError})")) return false;

            // Briefing: Marius streams it in the communicator; ENTENDIDO completes the objective.
            var communicator = FindInScene<DetectiveCommunicatorUI>();
            await Frames(2);
            if (!await WaitIdle(engine)) return false;
            GD.Print($"{Tag} Marius briefing: {communicator.AnswerLabel.Text.Trim()}");
            if (!Check(!communicator.AnswerWaiting.Visible, "the communicator's waiting line is gone after the briefing")) return false;
            await Shot("case02_start.png");
            communicator.AcknowledgeButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!ExpectObjective(controller, "obj_scan_contract")) return false;

            if (!await ScanAll(controller, engine)) return false;
            if (!ExpectObjective(controller, "obj_interrogate_kade")) return false;

            if (!await Interrogate(controller, engine, "Guard_Kade", "Kade", shot: "case02_interrogation.png")) return false;
            if (!ExpectObjective(controller, "obj_interrogate_solace")) return false;
            if (!await Interrogate(controller, engine, "Guard_Dr Solace", "Dr. Solace", shot: null)) return false;
            if (!ExpectObjective(controller, "obj_reconstruct_extraction")) return false;

            if (!await SolveReconstruction(controller)) return false;
            if (!ExpectObjective(controller, "obj_decide_ending")) return false;

            return await DecideAndReturn(controller);
        }

        private async Task<bool> DecideAndReturn(CaseController controller)
        {
            var panel = FindNode<Control>("Case02_Canvas/Canvas/DecisionPanel");
            await Frames(2);
            if (!Check(panel != null && panel.IsVisibleInTree(), "the decision panel shows on MakeDecision")) return false;
            await Shot("case02_decision.png");
            string endingId = Case02.Endings[EndingIndex].EndingId;
            FindNode<BaseButton>($"Case02_Canvas/Canvas/DecisionPanel/DecisionRow/End_{EndingIndex}").EmitSignal(BaseButton.SignalName.Pressed);
            if (!Check(controller.State.IsCompleted && controller.State.SelectedEndingId == endingId, $"the ending button closes the case with '{endingId}'")) return false;

            var saved = LobbySaveService.Load(TestSaveSlot);
            if (!Check(saved.HasCompleted(Case02.CaseId) && saved.EndingFor(Case02.CaseId) == endingId, "the bridge saved the completion and ending")) return false;
            if (!Check(controller.Inventory.DiscoveredShards.All(s => saved.HasDiscovered(s.RuneId)), "the scanned shards are saved")) return false;
            if (!Check(saved.npcsInterrogated == 2, $"both interrogations are saved ({saved.npcsInterrogated})")) return false;

            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            Check(true, "the bridge returned to the Lobby");
            await Frames(30);
            await Shot("case02_back_in_lobby.png");
            return true;
        }
    }
}
