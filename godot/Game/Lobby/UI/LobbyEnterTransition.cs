using System;
using System.Threading.Tasks;
using G3MM4.Game.Shared.UI;
using Godot;

namespace G3MM4.Game.Lobby.UI
{
    /// <summary>
    /// Fades the Lobby to black and names the case before the scene load, which blocks for a
    /// moment: the wait reads as G3MM4 connecting instead of the game freezing. Unity faded a
    /// CanvasGroup; here the overlay's own Modulate alpha, and its mouse filter blocks clicks.
    /// </summary>
    [GlobalClass]
    public partial class LobbyEnterTransition : ColorRect
    {
        [Export] public RichTextLabel Label { get; set; }
        [Export] public AudioStreamPlayer Music { get; set; }
        [Export] public float Duration { get; set; } = 0.6f;

        private bool _running;
        private int _run;
        private float _musicVolume;

        public override void _Ready()
        {
            SetAlpha(0f);
            MouseFilter = MouseFilterEnum.Ignore;
            ProcessMode = ProcessModeEnum.Always;
        }

        public void Play(string caseTitle, Action onCovered)
        {
            if (_running) return;
            _running = true;
            if (Label != null)
                Label.Text = $"[center]CONECTANDO CON EL EXPEDIENTE\n[font_size=21][color=#FFC85C]{LobbyCaseFileView.EscapeBbcode(caseTitle)}[/color][/font_size][/center]";
            _ = Run(onCovered, ++_run);
        }

        private async Task Run(Action onCovered, int run)
        {
            MouseFilter = MouseFilterEnum.Stop;   // no second click while fading out
            float startVolume = _musicVolume = Music != null ? Mathf.DbToLinear(Music.VolumeDb) : 0f;
            var clock = new UnscaledClock();
            clock.Tick();
            for (float t = 0f; t < 1f; t += clock.Tick() / Duration)
            {
                SetAlpha(t);
                // The label waits for the black to cover the Lobby, or the two texts overlap.
                SetLabelAlpha(Mathf.Clamp((t - 0.5f) * 2f, 0f, 1f));
                if (Music != null) Music.VolumeDb = Mathf.LinearToDb(startVolume * (1f - t));
                if (!await NextFrame(run)) return;
            }
            SetAlpha(1f);
            SetLabelAlpha(1f);
            // Hold the black long enough to read the case name before the load stalls the frame.
            await ToSignal(GetTree().CreateTimer(0.4f, processAlways: true, processInPhysics: false, ignoreTimeScale: true),
                SceneTreeTimer.SignalName.Timeout);
            if (!StillRunning(run)) return;
            // Two frames so the black screen and its label are presented before the load stalls.
            if (!await NextFrame(run) || !await NextFrame(run)) return;
            onCovered?.Invoke();
        }

        private async Task<bool> NextFrame(int run)
        {
            if (!StillRunning(run)) return false;
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return StillRunning(run);
        }

        private bool StillRunning(int run) => IsInstanceValid(this) && IsInsideTree() && _running && run == _run;

        /// <summary>Back to the Lobby when the load was refused, instead of leaving a black screen.</summary>
        public void Cancel()
        {
            _running = false;
            _run++;
            SetAlpha(0f);
            MouseFilter = MouseFilterEnum.Ignore;
            if (Music != null) Music.VolumeDb = Mathf.LinearToDb(_musicVolume);
        }

        private void SetAlpha(float alpha)
        {
            var m = Modulate;
            m.A = alpha;
            Modulate = m;
        }

        private void SetLabelAlpha(float alpha)
        {
            if (Label == null) return;
            var m = Label.Modulate;
            m.A = alpha;
            Label.Modulate = m;
        }
    }
}
