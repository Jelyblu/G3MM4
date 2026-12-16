using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// The case header's "Return to Lobby" button: loads the Lobby scene without
    /// reporting the case, as Unity's <c>SceneManager.LoadScene("Lobby")</c> did.
    /// Sits as a child of the button it listens to.
    /// </summary>
    [GlobalClass]
    public partial class CaseReturnToLobbyButton : Node
    {
        [Export] public BaseButton Button { get; set; }
        [Export(PropertyHint.File, "*.tscn")] public string LobbyScenePath { get; set; } = "res://Scenes/Lobby.tscn";

        public override void _EnterTree()
        {
            Button ??= GetParent() as BaseButton;
            if (Button != null) Button.Pressed += ReturnToLobby;
        }

        public override void _ExitTree()
        {
            if (Button != null && IsInstanceValid(Button)) Button.Pressed -= ReturnToLobby;
        }

        public void ReturnToLobby()
        {
            if (string.IsNullOrWhiteSpace(LobbyScenePath)) return;
            var error = GetTree().ChangeSceneToFile(LobbyScenePath);
            if (error != Error.Ok) GD.PushError($"[CaseReturnToLobbyButton] Could not load {LobbyScenePath}: {error}.");
        }
    }
}
