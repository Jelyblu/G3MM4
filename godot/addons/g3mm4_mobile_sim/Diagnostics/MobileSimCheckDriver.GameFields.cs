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
    /// detective communicator's. A covered field is reported, not failed: it is the finding this
    /// simulator exists to show.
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
                await ClickAt(Center(ui.InputField));
                await Frames(10);
                ReportCovered("interrogation input (InterrogationUI.tscn, InputField)", ui.InputField);
                await Shot("mobile_sim_interrogation.png");
                GetViewport().GuiReleaseFocus();
                ui.StopButton.EmitSignal(BaseButton.SignalName.Pressed);
                await Frames(5);

                communicator.Open();
                await Frames(5);
                await ClickAt(Center(communicator.Input));
                await Frames(10);
                ReportCovered("communicator input (DetectiveCommunicatorUI.tscn, InputField)", communicator.Input);
                await Shot("mobile_sim_communicator.png");
                GetViewport().GuiReleaseFocus();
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

        private void ReportCovered(string name, Control field)
        {
            if (!Check(_keyboard.IsShown, $"tapping the {name} raises the keyboard")) return;
            float keyboardTop = GetViewport().GetVisibleRect().End.Y - MobileSim.KeyboardHeight;
            var rect = field.GetGlobalRect();
            bool covered = rect.End.Y > keyboardTop;
            GD.Print($"{Tag} {(covered ? "COVERED" : "visible")}: {name} spans y {rect.Position.Y:0}–{rect.End.Y:0}, keyboard top at {keyboardTop:0}");
        }

        private static T FindInScene<T>(Node root) where T : class
        {
            if (root is T match) return match;
            foreach (var child in NodeChildren.Of(root))
                if (FindInScene<T>(child) is T found) return found;
            return null;
        }
    }
}
