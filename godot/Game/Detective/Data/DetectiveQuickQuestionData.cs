using G3MM4.Detective;
using Godot;

namespace G3MM4.Game.Detective
{
    /// <summary>Stores one <see cref="DetectiveQuickQuestion"/> inside a <see cref="DetectiveCommunicatorConfig"/>.</summary>
    [GlobalClass]
    public partial class DetectiveQuickQuestionData : Resource
    {
        [Export] public string Label { get; set; } = "";
        [Export] public string Question { get; set; } = "";
        [Export] public DetectiveQuestionKind Kind { get; set; }

        public DetectiveQuickQuestion ToQuestion() => new DetectiveQuickQuestion(Label, Question, Kind);
    }
}
