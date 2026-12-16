using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// The case header's "Return to Lobby" button: a press loads the Lobby without reporting
    /// anything, as Unity's <c>SceneManager.LoadScene("Lobby")</c> listener meant to. The
    /// Unity scene builders added that listener as a lambda, which an editor builder does not
    /// save, so the button there did nothing; here it is a node the scene keeps.
    /// </summary>
    [GlobalClass]
    public partial class CaseLobbyReturnButton : Node
    {
        [Export] public BaseButton Button { get; set; }
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";

        public override void _EnterTree()
        {
            if (Button != null) Button.Pressed += Return;
        }

        public override void _ExitTree()
        {
            if (Button != null && IsInstanceValid(Button)) Button.Pressed -= Return;
        }

        private void Return()
        {
            if (string.IsNullOrWhiteSpace(LobbyScenePath)) return;
            var error = GetTree().ChangeSceneToFile(LobbyScenePath);
            if (error != Error.Ok) GD.PushError($"[CaseLobbyReturnButton] Could not load {LobbyScenePath}: {error}.");
        }
    }
}
