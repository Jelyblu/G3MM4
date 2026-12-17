using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using G3MM4.Game.Shared.UI;
using G3MM4.Lobby;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// Marius's line in the Lobby header, typed out through his crow-drone link. The situation comes
    /// from the save (<see cref="MariusGreetingPicker"/>); the words from a <see cref="MariusLineSet"/>.
    /// </summary>
    [GlobalClass]
    public partial class MariusGreeting : RichTextLabel
    {
        [Export] public MariusLineSet Lines { get; set; }
        /// <summary>Looping typewriter sound, played only while letters appear.</summary>
        [Export] public AudioStreamPlayer TypingAudio { get; set; }
        [Export] public float CharactersPerSecond { get; set; } = 38f;
        [Export] public float StartDelay { get; set; } = 0.7f;
        [Export] public string SpeakerPrefix { get; set; } = "[color=#7FE6FF]MARIUS ›[/color] ";

        private TypingAudioLoop _typing;

        public override void _Ready()
        {
            _typing = new TypingAudioLoop(TypingAudio, Vector2.One);
            _ = Run();
        }

        public override void _ExitTree() => _typing?.Stop();

        private async Task Run()
        {
            if (Lines == null) return;
            LobbyController controller;
            while ((controller = LobbyController.Resolve(this)) == null)
                if (!await NextFrame()) return;

            string line = PickLine(controller);
            if (string.IsNullOrEmpty(line)) { Text = ""; return; }

            Text = SpeakerPrefix + "«" + line + "»";
            int total = GetTotalCharacterCount();
            int prefixLength = GetParsedText().IndexOf('«');
            VisibleCharacters = Mathf.Max(0, prefixLength);

            await ToSignal(GetTree().CreateTimer(StartDelay, processAlways: true, processInPhysics: false, ignoreTimeScale: true),
                SceneTreeTimer.SignalName.Timeout);
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            _typing.Start();
            float shown = VisibleCharacters;
            var clock = new UnscaledClock();
            clock.Tick();
            while (VisibleCharacters < total)
            {
                shown += CharactersPerSecond * clock.Tick();
                VisibleCharacters = Mathf.Min(total, (int)shown);
                if (!await NextFrame()) return;
            }
            _typing.Stop();
        }

        private async Task<bool> NextFrame()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return IsInstanceValid(this) && IsInsideTree();
        }

        private string PickLine(LobbyController controller)
        {
            int total = controller.Registry?.Cases?.Count ?? 0;
            var pool = MariusGreetingPicker.PoolFor(Lines, MariusGreetingPicker.Pick(controller.State, total));
            return pool == null || pool.Count == 0 ? null : pool[(int)(GD.Randi() % (uint)pool.Count)];
        }
    }
}
