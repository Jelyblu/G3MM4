using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases.UI;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    /// <summary>Real pointer presses for <see cref="Case01FlowTestDriver"/>, so the input readers are covered too.</summary>
    public partial class Case01FlowTestDriver
    {
        // Headless windows are 64x64, which `expand` turns into a 1920x1920 viewport; play at the design shape.
        private void UseLandscapeWindow() => GetWindow().Size = new Vector2I(1920, 1080);

        private async Task<bool> ClickToScan(CaseInterestObject2D target)
        {
            await ClickWorld(target.GlobalPosition);
            return target.HasBeenScanned;
        }

        // Aegis-7's collider overlaps the WINE glass: press where both are hit, so the guard must take the
        // click without rescanning the glass, whose card would then cover the interrogation.
        private async Task<bool> ClickToInterrogate(CaseGuardInterrogationTarget2D guard, CaseInterestInspectionUI card)
        {
            var objects = FindAllInScene<CaseInterestObject2D>();
            Vector2 point = guard.GlobalPosition;
            for (int y = -150; y <= 150; y += 10)
                for (int x = -150; x <= 150; x += 10)
                {
                    Vector2 p = guard.GlobalPosition + new Vector2(x, y);
                    if (guard.ContainsWorldPoint(p) && objects.Any(o => o.ContainsWorldPoint(p))) { point = p; goto found; }
                }
            found:
            var under = objects.FirstOrDefault(o => o.ContainsWorldPoint(point));
            Check(true, $"pressing Aegis-7 at {point} (also over: {under?.DisplayName ?? "nothing"})");
            await ClickWorld(point);
            await Frames(30);
            return Check(guard.InterrogationUI.IsInterrogationVisible && !card.Root.Visible,
                "a click on Aegis-7 opens the interrogation and no inspection card covers it");
        }

        private async Task ClickWorld(Vector2 worldPoint)
        {
            Vector2 screen = GetViewport().GetCanvasTransform() * worldPoint;
            GetViewport().PushInput(new InputEventMouseMotion { Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
            foreach (bool pressed in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton
                { ButtonIndex = MouseButton.Left, Pressed = pressed, Position = screen, GlobalPosition = screen }, true);
            await Frames(2);
        }
    }
}
