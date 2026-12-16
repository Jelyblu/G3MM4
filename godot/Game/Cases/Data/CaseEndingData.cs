using G3MM4.Cases;
using Godot;

namespace G3MM4.Game.Cases
{
    /// <summary>Stores one <see cref="CaseEnding"/> inside a <see cref="CaseData"/>.</summary>
    [GlobalClass]
    public partial class CaseEndingData : Resource
    {
        [Export] public string EndingId { get; set; } = "";
        [Export] public string Title { get; set; } = "";
        [Export(PropertyHint.MultilineText)] public string Summary { get; set; } = "";

        public CaseEnding ToEnding() => new CaseEnding(EndingId, Title, Summary);
    }
}
