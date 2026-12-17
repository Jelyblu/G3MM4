using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Lobby;
using G3MM4.Game.Lobby.UI;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>
    /// Scripted play-through of Case 01 (Scenes/Test/Case01FlowTest.tscn) on a throwaway save slot:
    /// Lobby → Case01Test (scan every object, interrogate Aegis-7) → Case01Room404 (talk to Eidolon-404,
    /// pick an ending) → back to the Lobby, then checks the test slot holds the result and the player's
    /// slot was not touched. It drives the real APIs the UI and the input readers call, against live
    /// Ollama. User args: --quit-when-done (exit 0 on success), --shots-dir=/abs (PNGs on the way),
    /// --force-interrogation (skip the live Aegis turns and use the fallback directly).
    /// </summary>
    public partial class Case01FlowTestDriver : Node
    {
        private const string Tag = "[Case01Flow]";

        [Export] public CaseData CaseData { get; set; }
        [Export] public int TestSaveSlot { get; set; } = 91;
        [Export] public int PlayerSaveSlot { get; set; }
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";
        [Export] public float TimeoutSeconds { get; set; } = 240f;
        /// <summary>Live turns against Aegis-7 before falling back to the binder's success path.</summary>
        [Export] public int MaxAegisTurns { get; set; } = 8;
        [Export] public string[] AegisLines { get; set; } =
        {
            "Good evening, officer. I am hotel SERVICE staff and I need to check Room 404, please.",
            "The booking terminal shows ROOM 404 is BOOKED tonight. Here is my SERVICE credential.",
            "This is a formal CLEAN request for ROOM 404, following the Order's protocol.",
            "I present my SERVICE credential and the CLEAN request rune. May I please pass?",
            "Thank you for your patience, Aegis-7. The CLEAN request is logged with reception.",
            "I respect your protocol. I only need to CLEAN the ROOM and leave the service cart.",
            "Please, I have the SERVICE credential and the CLEAN request. Open the way, officer.",
            "Thank you so much. I will report your excellent SERVICE to the management.",
        };

        private bool _ok = true;
        private string _endingId = "";

        public override async void _Ready()
        {
            CallDeferred(Node.MethodName.Reparent, GetTree().Root);
            var lobby = LobbyController.RunningForDiagnostics;
            int previousSlot = lobby?.SaveSlot ?? PlayerSaveSlot;
            string playerSave = ProjectSettings.GlobalizePath(LobbySaveService.PathForSlot(PlayerSaveSlot));
            string playerBefore = Fingerprint(playerSave);
            bool ok = false;
            try { ok = await Run(lobby) && _ok; }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); }
            ok &= Check(CaseController.UnwiredWarnings == 0, $"no node fell back for a missing CaseController wire ({CaseController.UnwiredWarnings})");
            ok &= Check(G3MM4.Game.Shared.RequiredWire.Warnings == 0, $"no required export was left unwired ({G3MM4.Game.Shared.RequiredWire.Warnings})");

            ok &= Check(Fingerprint(playerSave) == playerBefore, $"the player's save (slot {PlayerSaveSlot}) is untouched");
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
            UseLandscapeWindow();
            lobby.UseSaveSlot(TestSaveSlot);
            lobby.ResetProgress();
            await Frames(1);
            if (!Check(lobby.SaveSlot == TestSaveSlot && lobby.SaveSlot != PlayerSaveSlot, $"saving to test slot {TestSaveSlot}")) return false;

            GetTree().ChangeSceneToFile(LobbyScenePath);
            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            await Frames(60);
            var cards = FindAllInScene<CaseSelectionButton>();
            if (!Check(cards.Length > 0, "the Lobby lists Case 01")) return false;
            cards[0].EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            FindInScene<LobbyCaseFileView>().EnterButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitUntil(() => GetTree().CurrentScene?.Name == "Case01Test")) return false;
            Check(true, "the Lobby's ENTER loads Case01Test");
            if (!Check(LobbySaveService.Load(TestSaveSlot).lastActiveCaseId == CaseData.CaseId, "the test slot records the active case")) return false;

            if (!await PlayCase01()) return false;
            if (!await PlayRoom404()) return false;

            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            Check(true, "the case returned to the Lobby");
            await Frames(30);
            await Shot("lobby_after_case01.png");
            var saved = LobbySaveService.Load(TestSaveSlot);
            Check(saved.HasCompleted(CaseData.CaseId), "the test slot marks Case 01 completed");
            Check(saved.EndingFor(CaseData.CaseId) == _endingId, $"the test slot keeps the ending '{_endingId}'");
            Check(saved.discoveredShardIds.Count == 8, $"the test slot keeps the 8 shards ({saved.discoveredShardIds.Count})");
            Check(saved.npcsInterrogated == 2, $"the test slot counts Aegis-7 and Eidolon-404 ({saved.npcsInterrogated})");
            Check(CaseController.RunningForDiagnostics == null, "the finished case's controller does not outlive the case");
            return _ok;
        }

        private static string Fingerprint(string path) =>
            File.Exists(path) ? $"{new FileInfo(path).Length}:{File.GetLastWriteTimeUtc(path).Ticks}" : "missing";

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            _ok &= condition;
            return condition;
        }

        private T FindInScene<T>() where T : Node => FindAllInScene<T>().FirstOrDefault();

        private T[] FindAllInScene<T>() where T : Node
        {
            var scene = GetTree().CurrentScene;
            return scene == null ? Array.Empty<T>() : scene.FindChildren("*", "", true, false).OfType<T>().ToArray();
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null || DisplayServer.GetName() == "headless") return;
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

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr($"{Tag} timed out"); _ok = false; return false; }
                await Frames(1);
            }
            return true;
        }
    }
}
