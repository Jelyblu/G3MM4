using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    public partial class Case01FlowTestDriver
    {
        // Room 404's Return reloads Case01Test while the case lives on under the root: the reloaded
        // scene's own controller is a discarded copy, and its wired nodes must reach the live case.
        private async Task<bool> ReturnFromRoom404AndReenter(Room404SceneController room)
        {
            room.ReturnButton.EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitUntil(() => GetTree().CurrentScene?.Name == "Case01Test")) return false;
            await Frames(30);
            Check(CaseController.RunningForDiagnostics == _controller, "Return keeps the same CaseController");

            var banner = FindInScene<CaseObjectiveBannerUpdater>();
            string expected = string.Format(banner.ObjectiveFormat,
                (_controller.State.CurrentObjective.Title ?? "").Replace("[", "[lb]"));
            Check(banner.CaseController == _controller && banner.Label.Text == expected,
                  $"the reloaded banner shows the live objective ('{banner.Label.Text}')");

            // Aegis-7's gate is wired under the discarded controller copy; it must reach the live gate.
            var guard = FindInScene<CaseGuardInterrogationTarget2D>();
            var gate = guard.RelevantObjectGate;
            Check(gate != null && IsInstanceValid(gate) && gate.GetParent() == _controller,
                  "the reloaded Aegis-7 uses the live case's gate");
            Check(guard.CanStartInterrogation(), "Aegis-7 can still be interrogated after the return");

            var entrance = FindInScene<Room404EntranceButton>();
            if (!await WaitUntil(() => entrance.Button.Visible && !entrance.Button.Disabled)) return false;
            entrance.Button.EmitSignal(BaseButton.SignalName.Pressed);
            if (!await WaitUntil(() => GetTree().CurrentScene?.Name == "Case01Room404")) return false;
            await Frames(30);
            return Check(CaseController.RunningForDiagnostics == _controller, "Room 404 is entered again with the same case");
        }
    }
}
