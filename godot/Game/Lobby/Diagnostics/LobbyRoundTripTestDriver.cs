using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases;
using G3MM4.Game.Lobby.UI;
using G3MM4.Lobby;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Lobby.Diagnostics
{
    /// <summary>
    /// Scripted Lobby → case → Lobby round trip, started from Scenes/Test/LobbyRoundTripTest.tscn (a
    /// fake case scene). On a throwaway save slot it: refuses a case whose scene is missing, shows
    /// the Lobby, enters the fake case through <see cref="LobbyController.EnterCase"/>, discovers a
    /// shard, wins an interrogation and completes the case, lets <see cref="LobbyReturnBridge"/>
    /// report back and return, then checks the saved file and the Lobby, and installs the shard.
    /// User args: --quit-when-done (exit 0 on success) and --shots-dir=/abs (PNGs of the Lobby views).
    /// </summary>
    public partial class LobbyRoundTripTestDriver : Node
    {
        private const string Tag = "[LobbyRoundTrip]";
        private static LobbyRoundTripTestDriver s_instance;

        [Export] public CaseData CaseData { get; set; }
        [Export] public int TestSaveSlot { get; set; } = 90;
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";
        [Export] public string ThisSceneName { get; set; } = "LobbyRoundTripTest";
        [Export] public float TimeoutSeconds { get; set; } = 30f;

        public override void _EnterTree()
        {
            // The fake case scene loads twice; the driver that started the run keeps it.
            if (s_instance != null && IsInstanceValid(s_instance) && s_instance != this) { QueueFree(); return; }
            s_instance = this;
        }

        public override async void _Ready()
        {
            if (s_instance != this) return;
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
            lobby.UseSaveSlot(TestSaveSlot);
            lobby.ResetProgress();
            await Frames(2);

            var missing = CopyCase("MissingCaseScene");
            if (!Check(!lobby.EnterCase(missing), "EnterCase refuses a case whose scene file is missing")) return false;
            if (!Check(lobby.State.lastActiveCaseId == "", "a refused case does not become the active case")) return false;

            GetTree().ChangeSceneToFile(LobbyScenePath);
            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            await Frames(90);
            await Shot("lobby_main.png");

            var cards = FindAllInScene<CaseSelectionButton>();
            if (!Check(cards.Length >= 2, $"the Lobby lists the registry's cases ({cards.Length})")) return false;
            cards[1].EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(5);
            var file = FindInScene<LobbyCaseFileView>();
            if (!Check(file.Title.Text == LobbyCaseFileText.LockedTitle && file.EnterButton.Disabled, "a locked case shows the sealed file")) return false;
            await Shot("lobby_locked_case.png");
            if (!await CheckLockedCardKeepsDimAfterHover(cards[1])) return false;

            // Through the Lobby UI, against a folder with no case scenes: the fade must undo itself.
            lobby.CaseScenePathFormat = "res://Scenes/Missing/{0}.tscn";
            cards[0].EmitSignal(BaseButton.SignalName.Pressed);
            file.EnterButton.EmitSignal(BaseButton.SignalName.Pressed);
            var transition = FindInScene<LobbyEnterTransition>();
            if (!await WaitUntil(() => transition.Modulate.A > 0.5f)) return false;
            if (!await WaitUntil(() => transition.Modulate.A == 0f)) return false;
            Check(true, "the enter transition is cancelled when the case scene is missing");

            lobby.CaseScenePathFormat = "res://Scenes/Test/{0}.tscn";
            var testCase = CopyCase(ThisSceneName);
            if (!Check(lobby.EnterCase(testCase), "EnterCase loads the fake case scene")) return false;
            lobby.CaseScenePathFormat = LobbyCaseScenes.DefaultPathFormat;
            if (!Check(ShardLoadoutSession.Current != null, "entering a case hands the loadout to ShardLoadoutSession")) return false;
            if (!Check(LobbySaveService.Load(TestSaveSlot).lastActiveCaseId == CaseData.CaseId, "the save records the active case")) return false;

            if (!await WaitUntil(() => FindInScene<LobbyReturnBridge>() != null && CaseController.Active?.State.IsStarted == true)) return false;
            var controller = CaseController.Active;
            var shard = (Shards.RuneShard)CaseData.AvailableShards[0];
            controller.DiscoverShard(shard);
            controller.MarkNpcInterrogated(0);
            controller.SelectEnding(0);
            string ending = controller.State.SelectedEndingId;
            while (!controller.State.IsCompleted) controller.CompleteCurrentObjective();

            var saved = LobbySaveService.Load(TestSaveSlot);
            if (!Check(saved.HasCompleted(CaseData.CaseId) && saved.EndingFor(CaseData.CaseId) == ending, $"completion and ending '{ending}' are saved")) return false;
            if (!Check(saved.HasDiscovered(shard.RuneId), $"shard '{shard.RuneId}' is saved")) return false;
            if (!Check(saved.npcsInterrogated == 1, "the interrogation is saved")) return false;

            if (!await WaitUntil(() => FindInScene<LobbyUI>() != null)) return false;
            Check(true, "the bridge returned to the Lobby");
            await Frames(60);
            cards = FindAllInScene<CaseSelectionButton>();
            cards[1].EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            if (!Check(!FindInScene<LobbyCaseFileView>().EnterButton.Disabled, "Case02 unlocks after Case01")) return false;
            cards[0].EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(30);
            await Shot("lobby_after_case.png");

            var panel = FindInScene<LobbyLoadoutPanel>();
            panel.OpenButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(2);
            var row = FindAllInScene<ShardLoadoutRow>().FirstOrDefault(r => r.Visible);
            if (!Check(row != null && row.Shard == shard, "the loadout lists the discovered shard")) return false;
            var rowImage = row.ActionButton.GetNodeOrNull<CanvasItem>("Image");
            if (!Check(rowImage != null && Near(rowImage.SelfModulate, new Color(0.04f, 0.2025f, 0.49f, 1f)),
                $"the row's action button rests at image colour x normal colour, as Unity ({rowImage?.SelfModulate})")) return false;
            row.ActionButton.EmitSignal(BaseButton.SignalName.Pressed);
            await Frames(10);
            if (!Check(LobbySaveService.Load(TestSaveSlot).IsEquipped(shard.RuneId), "installing it saves the loadout")) return false;
            await Shot("lobby_loadout.png");
            return true;
        }

        // The shared ButtonColorTint owns the plate's colour: the dim must survive a hover, as in Unity.
        private async Task<bool> CheckLockedCardKeepsDimAfterHover(CaseSelectionButton card)
        {
            var dim = new Color(0.55f, 0.55f, 0.65f, 1f);
            MoveMouse(card.GetGlobalRect().GetCenter());
            await Frames(3);
            bool hovered = card.IsHovered();
            MoveMouse(new Vector2(2f, 2f));
            await ToSignal(GetTree().CreateTimer(0.3f), SceneTreeTimer.SignalName.Timeout);
            await Shot("lobby_locked_after_hover.png");
            return Check(hovered && card.Plate != null && Near(card.Plate.SelfModulate, dim),
                $"a locked card stays dimmed after a hover (hovered: {hovered}, plate {card.Plate?.SelfModulate})");
        }

        private void MoveMouse(Vector2 position) =>
            GetViewport().PushInput(new InputEventMouseMotion { Position = position, GlobalPosition = position }, true);

        private static bool Near(Color a, Color b) =>
            Mathf.Abs(a.R - b.R) < 0.01f && Mathf.Abs(a.G - b.G) < 0.01f && Mathf.Abs(a.B - b.B) < 0.01f && Mathf.Abs(a.A - b.A) < 0.01f;

        private CaseData CopyCase(string sceneName)
        {
            var copy = (CaseData)CaseData.Duplicate();
            copy.WorldSceneName = sceneName;
            return copy;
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
