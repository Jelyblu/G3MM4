using System.Collections.Generic;
using G3MM4.Prompts;
using Godot;

namespace G3MM4.Game
{
    /// <summary>Placeholder entry scene until the Lobby is ported; proves the game links Core.</summary>
    public partial class Boot : Node
    {
        public override void _Ready()
        {
            var line = PromptTemplateRenderer.Render("G3MM4 {STATUS}", new Dictionary<string, string> { { "STATUS", "online" } });
            GetNode<Label>("Label").Text = line;
            GD.Print(line);
        }
    }
}
