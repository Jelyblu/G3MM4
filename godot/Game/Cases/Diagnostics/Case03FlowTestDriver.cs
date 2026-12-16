using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Cases;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Lobby;
using G3MM4.Game.Lobby.UI;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>
    /// Plays Case03 end to end, started from Scenes/Test/Case03FlowTest.tscn. On a throwaway save
    /// slot where Case01 and Case02 are closed, it opens the Lobby, enters Case03 through the case
    /// file and clicks the six shards. It questions Cinder and Holloway against the live model for a
    /// few turns, then swaps in <see cref="CooperativeNpcEngine"/> so each interrogation reaches
    /// success through the UI's own turn loop (the live model raises cooperation by a few hundredths
    /// a turn). Then it picks an ending on the decision panel and checks the Lobby and the save after
    /// <see cref="LobbyReturnBridge"/> brings it back.
    /// User args: --quit-when-done (exit 0 on success) and --shots-dir=/abs (PNGs on the way).
    /// </summary>
    public partial class Case03FlowTestDriver : Node
    {
        private const string Tag = "[Case03Flow]";

        [Export] public CaseData Case01 { get; set; }
        [Export] public CaseData Case02 { get; set; }
        [Export] public CaseData Case03 { get; set; }
        [Export] public int TestSaveSlot { get; set; } = 91;
        [Export] public int EndingIndex { get; set; } = 1;
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";
        [Export] public float TimeoutSeconds { get; set; } = 30f;

        public override async void _Ready()
        {
            // The run outlives the scene changes it makes.
            CallDeferred(Node.MethodName.Reparent, GetTree().Root);
            bool ok = false;
            var lobby = LobbyController.Active;
            int previousSlot = lobby?.SaveSlot ?? 0;
            try { ok = await Run(lobby); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            if (lobby != null && IsInstanceValid(lobby))
            {
                lobby.ResetProgress();
                foreach (var f in new[] { ".bak", ".tmp", ".corrupted" }) File.Delete(LobbySaveService.PathForSlot(TestSaveSlot) + f);
                lobby.UseSaveSlot(previousSlot);
            }
            GD.Print(ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (!OS.GetCmdlineUserArgs().Contains("--quit-when-done")) return;
            await StopAudioAndSettle();
            GetTree().Quit(ok ? 0 : 1);
        }

        private async Task<bool> Run(LobbyController lobby)
        {
            if (!Check(lobby != null, "LobbyController autoload is active")) return false;
            await Frames(1);
            var save = new LobbyState();
            save.MarkCompleted(Case01.CaseId, Case01.Endings[0].EndingId);
            save.MarkCompleted(Case02.CaseId, Case02.Endings[0].EndingId);
            LobbySaveService.Save(save, TestSaveSlot);
            lobby.UseSaveSlot(TestSaveSlot);
            if (!Check(lobby.IsAvailable(Case03), "the test save unlocks Case03")) return false;

            GetTree().ChangeSceneToFile(LobbyScenePath);
            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            await Frames(30);
            var card = FindAllInScene<CaseSelectionButton>().ElementAtOrDefault(2);
            if (!Check(card != null, "the Lobby lists Case03 as the third case")) return false;
            card.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            var file = FindInScene<LobbyCaseFileView>();
            if (!Check(file.Title.Text != LobbyCaseFileText.LockedTitle && !file.EnterButton.Disabled, "Case03's file is open and enterable")) return false;
            file.EnterButton.EmitSignal(BaseButton.SignalName.Pressed);

            if (!await WaitUntil(() => CaseController.Active?.CaseData?.CaseId == Case03.CaseId
                                       && CaseController.Active.State.IsStarted, 15f)) return false;
            Check(GetTree().CurrentScene?.SceneFilePath == "res://Scenes/Cases/Case03Test.tscn", "the Lobby loaded Scenes/Cases/Case03Test.tscn");
            var controller = CaseController.Active;
            await Frames(30);
            await Shot("case03_start.png");
            if (!CheckScene(controller)) return false;

            if (!await ScanAllShards(controller)) return false;
            if (!await LiveTurns(controller, "Guard_Cinder", CinderLines)) return false;
            if (!await LiveTurns(controller, "Guard_Holloway", HollowayLines)) return false;
            if (!await SwapToCooperativeEngine()) return false;
            if (!await Interrogate(controller, "Guard_Cinder", CinderLines, "obj_interrogate_holloway")) return false;
            await CloseInterrogation();
            if (!await Interrogate(controller, "Guard_Holloway", HollowayLines, "obj_decide_ending")) return false;
            return await Decide(controller, lobby);
        }

        private bool CheckScene(CaseController controller)
        {
            bool ok = Check(controller.State.CurrentObjective.ObjectiveId == "obj_briefing", "the case starts on the briefing");
            ok &= Check(FindAllInScene<CaseInterestObject2D>().Length == 6, "six scannable shards");
            ok &= Check(FindAllInScene<CaseGuardInterrogationTarget2D>().Length == 3, "three interrogation targets");
            ok &= Check(Banner().Text == "Objective: Listen to Marius", $"the banner shows the objective ('{Banner().Text}')");
            ok &= Check(!DecisionPanel().Visible, "the decision panel is hidden");
            ok &= Check(!Guard("Guard_Holloway").CanStartInterrogation(), "Holloway is locked behind the gate");
            ok &= Check(Guard("Guard_Cinder").CanStartInterrogation(), "Cinder can be questioned at once");
            return ok;
        }

        private async Task<bool> ScanAllShards(CaseController controller)
        {
            foreach (var shard in FindAllInScene<CaseInterestObject2D>())
            {
                await Click(shard.GlobalPosition);
                if (!Check(shard.HasBeenScanned && controller.Inventory.IsDiscovered(shard.RewardShard),
                        $"clicking '{shard.DisplayName}' scans {shard.RewardShard.RuneId}")) return false;
            }
            var gate = FindInScene<CaseRelevantObjectGate>();
            bool ok = Check(gate.IsUnlocked, "the Holloway gate unlocks after the six scans");
            ok &= Check(controller.State.CurrentObjective.ObjectiveId == "obj_interrogate_cinder",
                $"the gate moves the case to the Cinder interrogation ({controller.State.CurrentObjective.ObjectiveId})");
            ok &= Check(Guard("Guard_Holloway").CanStartInterrogation(), "Holloway can now be questioned");
            return ok;
        }

        private async Task<bool> Decide(CaseController controller, LobbyController lobby)
        {
            var panel = DecisionPanel();
            if (!Check(panel.Visible, "the decision panel opens on the MakeDecision objective")) return false;
            await Shot("case03_decision.png");
            var button = FindAllInScene<CaseDecisionButton>().First(b => b.EndingIndex == EndingIndex);
            string expected = Case03.Endings[EndingIndex].EndingId;
            button.Button.EmitSignal(BaseButton.SignalName.Pressed);
            if (!Check(controller.State.IsCompleted && controller.State.SelectedEndingId == expected, $"the ending button closes the case with '{expected}'")) return false;
            if (!Check(Banner().Text.StartsWith("Case closed"), "the banner shows the case closed")) return false;

            var saved = LobbySaveService.Load(TestSaveSlot);
            bool ok = Check(saved.HasCompleted(Case03.CaseId) && saved.EndingFor(Case03.CaseId) == expected, "completion and ending are saved");
            ok &= Check(Case03.RequiredShards.All(s => saved.HasDiscovered(s.RuneId)), "the scanned shards are saved");
            ok &= Check(saved.npcsInterrogated == 2, $"both interrogations are saved ({saved.npcsInterrogated})");
            if (!ok) return false;

            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null, 15f)) return false;
            Check(true, "the bridge returned to the Lobby");
            await Frames(30);
            return Check(lobby.HasCompleted(Case03) && lobby.EndingFor(Case03) == expected, "the Lobby shows Case03 completed");
        }

        private CaseGuardInterrogationTarget2D Guard(string name) =>
            FindAllInScene<CaseGuardInterrogationTarget2D>().First(g => g.Name == name);

        private RichTextLabel Banner() => FindAllInScene<CaseObjectiveBannerUpdater>().First().Label;

        private CanvasItem DecisionPanel() => FindInScene<CaseDecisionPanel>();

        // A press where the world point is drawn, through the viewport as a player's click.
        private async Task Click(Vector2 worldPoint)
        {
            Vector2 screen = GetViewport().GetCanvasTransform() * worldPoint;
            GetViewport().PushInput(new InputEventMouseMotion { Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
            foreach (bool pressed in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
        }

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            return condition;
        }

        private T FindInScene<T>() where T : Node => FindAllInScene<T>().FirstOrDefault();

        private T[] FindAllInScene<T>() where T : Node
        {
            var scene = GetTree().CurrentScene;
            return scene == null ? Array.Empty<T>() : scene.FindChildren("*", "", true, false).OfType<T>().ToArray();
        }
    }
}
