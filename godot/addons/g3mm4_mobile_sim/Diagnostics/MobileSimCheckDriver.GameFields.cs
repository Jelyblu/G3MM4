using System.IO;
using System.Threading.Tasks;
using G3MM4.Game.Cases;
using G3MM4.Game.Detective.UI;
using G3MM4.Game.Lobby;
using G3MM4.Game.Shared;
using Godot;

namespace G3MM4.Addons.MobileSim.Diagnostics
{
    /// <summary>
    /// The game's own text fields under the keyboard: Case01Test's interrogation input and the
    /// detective communicator's must be lifted clear of it by their KeyboardAvoider.
    /// </summary>
    public partial class MobileSimCheckDriver
    {
        private const string CasePath = "res://Scenes/Cases/Case01Test.tscn";

        [Export] public int TestSaveSlot { get; set; } = 95;

        private async Task<bool> GameFields()
        {
            var lobby = LobbyController.Resolve(this);
            int previousSlot = lobby?.SaveSlot ?? 0;
            lobby?.UseSaveSlot(TestSaveSlot);
            CallDeferred(Node.MethodName.Reparent, GetTree().Root);
            await Frames(1);
            try
            {
                GetTree().ChangeSceneToFile(CasePath);
                if (!await WaitUntil(() => GetTree().CurrentScene?.Name == "Case01Test", "Case01Test")) return false;
                await Frames(30);
                var communicator = FindInScene<DetectiveCommunicatorUI>(GetTree().CurrentScene);
                if (!await WaitUntil(() => communicator.AcknowledgeButton.Visible, "Marius' briefing")) return false;
                communicator.AcknowledgeButton.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(5);

                var guard = FindInScene<CaseGuardInterrogationTarget2D>(GetTree().CurrentScene);
                var ui = guard.InterrogationUI;
                ui.BeginInterrogation(guard.NpcProfile);
                await Frames(10);
                if (!await StaysAboveKeyboard("interrogation input", ui.InputField, "mobile_sim_interrogation.png")) return false;
                ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(5);

                communicator.Open();
                await Frames(5);
                if (!await StaysAboveKeyboard("communicator input", communicator.Input, "mobile_sim_communicator.png")) return false;
                // Free the case before quitting, as the flow tests do by returning to the Lobby: a
                // quit with the whole case alive can leave its C# wrappers to finalize after shutdown.
                GetTree().UnloadCurrentScene();
                await Seconds(0.5);
                return _ok;
            }
            finally
            {
                if (lobby != null && IsInstanceValid(lobby))
                {
                    foreach (var f in new[] { "", ".bak", ".tmp", ".corrupted" })
                        File.Delete(LobbySaveService.PathForSlot(TestSaveSlot) + f);
                    lobby.UseSaveSlot(previousSlot);
                }
            }
        }

        /// <summary>Taps the field: the keyboard comes up, the panel lifts it clear, and it returns when the keyboard goes.</summary>
        private async Task<bool> StaysAboveKeyboard(string name, Control field, string shot)
        {
            // Opening the interrogation focuses its field itself: start from a lowered keyboard.
            GetViewport().GuiReleaseFocus();
            await Seconds(0.5);
            var resting = field.GetGlobalRect();
            await ClickAt(Center(field));
            await Seconds(0.5);
            if (!Check(_keyboard.IsShown, $"tapping the {name} raises the keyboard")) return false;
            float keyboardTop = GetViewport().GetVisibleRect().End.Y - MobileSim.KeyboardHeight;
            var rect = field.GetGlobalRect();
            Check(rect.End.Y <= keyboardTop + 0.5f && rect.Position.Y >= 0f,
                  $"the {name} stays visible above the keyboard (y {rect.Position.Y:0}–{rect.End.Y:0}, was {resting.Position.Y:0}–{resting.End.Y:0}, keyboard top {keyboardTop:0})");
            await Shot(shot);
            GetViewport().GuiReleaseFocus();
            await Seconds(0.5);
            return Check(!_keyboard.IsShown && Mathf.Abs(field.GetGlobalRect().Position.Y - resting.Position.Y) < 0.5f,
                         $"the {name} returns to its place when the keyboard goes down");
        }

        private async Task Seconds(double seconds) =>
            await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

        private static T FindInScene<T>(Node root) where T : class
        {
            if (root is T match) return match;
            foreach (var child in NodeChildren.Of(root))
                if (FindInScene<T>(child) is T found) return found;
            return null;
        }
    }
}
