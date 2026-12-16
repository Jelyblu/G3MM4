using G3MM4.Interrogation;
using Godot;

namespace G3MM4.Game.Interrogation
{
    /// <summary>A collectible grammar token the player can use as a hint in an interrogation.</summary>
    [GlobalClass]
    public partial class HelpToken : Resource, IHelpToken
    {
        [Export] public string Word { get; set; } = "";
        [Export] public HelpTokenType TokenType { get; set; }
        [Export(PropertyHint.MultilineText)] public string Description { get; set; } = "";
    }
}
