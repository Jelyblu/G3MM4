using System.IO;
using System.Threading.Tasks;
using G3MM4.ModelDownload;

namespace G3MM4.Game.ModelDownload.Diagnostics
{
    /// <summary>One method per scenario of the check scene.</summary>
    public partial class ModelDownloadCheckDriver
    {
        private const long Mb = 1_000_000;

        private async Task<bool> ConfirmAndGate()
        {
            await Frames(5);
            bool ok = Check(Panel.Visible && Panel.Screen == ModelDownloadScreen.Confirm, "real config: confirm screen at launch")
                & Check(Panel.DetailLabel.Text.Contains("2,5 GB"), $"size from the resource: '{Panel.DetailLabel.Text.Split('\n')[0]}'")
                & Check(Panel.PrimaryLabel.Text == "DESCARGAR" && Panel.SecondaryLabel.Text == "MÁS TARDE", "DESCARGAR / MÁS TARDE");
            await Shot("01_confirm.png");
            Panel.PressSecondary();
            ok &= Check(!Panel.Visible, "MÁS TARDE hides the window");
            ok &= Check(!Panel.AllowsEnteringCase() && Panel.Visible, "the gate refuses a case and reopens the window");
            ok &= Check(Panel.MessageLabel.Text.StartsWith(Panel.Texts.Gate), "with the gate's reason first");
            await Shot("02_gate.png");
            return ok;
        }

        private async Task<bool> NoSpace()
        {
            Use(_real.With(_server + "/model.bin", 10_000_000_000_000_000, _sha, "Models/huge.bin"));
            Panel.PressPrimary();
            await Frames(2);
            bool ok = Check(Panel.Screen == ModelDownloadScreen.NoSpace && !Panel.IsRunning, "no space: refused before connecting")
                & Check(Panel.MessageLabel.Text.Contains("Hacen falta"), "no space: says how much is needed")
                & Check(Panel.PrimaryLabel.Text == "REVISAR", "no space: REVISAR");
            await Shot("03_no_space.png");
            Panel.PressSecondary();
            return ok;
        }

        private async Task<bool> RedirectAndDrop()
        {
            Use(Local($"/redirect/model.bin?drop={20 * Mb}&key=drop&rate={12 * Mb}"));
            Panel.PressPrimary();
            if (!Check(Panel.Screen == ModelDownloadScreen.Transfer && Panel.IsRunning, "DESCARGAR starts the transfer")) return false;
            if (!await WaitUntil(() => Panel.Snapshot.Phase == ModelDownloadPhase.Downloading && Panel.Snapshot.Downloaded > 8 * Mb, "8 MB")) return false;
            await Frames(20);
            await Shot("04_progress.png");
            if (!await WaitUntil(() => !Panel.IsRunning, "the redirect + drop download to end")) return false;
            await Shot("05_done.png");
            bool ok = Installed("redirect + drop")
                & Check(ResumedWithRange("/model.bin"), "redirect + drop: resumed with a Range request");
            Panel.PressPrimary();
            return ok & Check(!Panel.Visible && Panel.AllowsEnteringCase(), "CONTINUAR closes and the gate lets cases in");
        }

        private async Task<bool> KilledAndRelaunched()
        {
            var config = Local($"/model.bin?key=kill&rate={20 * Mb}");
            Use(config);
            Panel.PressPrimary();
            if (!await WaitUntil(() => Panel.Snapshot.Downloaded > 10 * Mb, "10 MB before the kill")) return false;
            var old = Panel;
            var parent = old.GetParent();
            string dir = old.DesktopDir;
            string partPath = old.Files.PartPath;
            old.QueueFree();
            await Frames(2);
            await ToSignal(GetTree().CreateTimer(0.5), Godot.SceneTreeTimer.SignalName.Timeout);
            long kept = new FileInfo(partPath).Length;

            Panel = PanelScene.Instantiate<UI.ModelDownloadPanel>();
            Panel.ForceOnDesktop = true;
            Panel.DesktopDir = dir;
            Panel.Config = config;
            parent.AddChild(Panel);
            bool ok = Check(kept > 10 * Mb, $"killed: {kept / Mb} MB kept in the .part")
                & Check(Panel.Screen == ModelDownloadScreen.Transfer && Panel.IsRunning, "relaunch resumes on its own");
            if (!await WaitUntil(() => !Panel.IsRunning, "the resumed download to end")) return false;
            ok &= Installed("killed + relaunched");
            Panel.PressPrimary();
            return ok;
        }

        private async Task<bool> PausedAndRelaunched()
        {
            Use(Local($"/model.bin?key=pause&rate={20 * Mb}"));
            Panel.PressPrimary();
            if (!await WaitUntil(() => Panel.Snapshot.Downloaded > 5 * Mb, "5 MB before pausing")) return false;
            Panel.PressPrimary();
            if (!await WaitUntil(() => !Panel.IsRunning, "the pause to land")) return false;
            bool ok = Check(Panel.Screen == ModelDownloadScreen.Paused && Panel.Files.IsPaused && Panel.Files.PartBytes > 5 * Mb, "PAUSAR keeps the .part and marks it paused")
                & Check(Panel.PrimaryLabel.Text == "REANUDAR", "paused: REANUDAR");
            await Shot("06_paused.png");
            Panel.Launch();
            ok &= Check(Panel.Screen == ModelDownloadScreen.Paused && !Panel.IsRunning, "a paused download waits for the player on relaunch");
            Panel.PressPrimary();
            if (!await WaitUntil(() => !Panel.IsRunning, "the resumed download to end")) return false;
            ok &= Installed("paused + resumed");
            Panel.PressPrimary();
            return ok;
        }

        private async Task<bool> ServerIgnoresRange()
        {
            Use(Local($"/norange/model.bin?drop={15 * Mb}&key=norange"));
            Panel.PressPrimary();
            if (!await WaitUntil(() => !Panel.IsRunning, "the no-Range download to end")) return false;
            bool ok = Installed("server ignoring Range");
            Panel.PressPrimary();
            return ok;
        }

        private async Task<bool> WrongHash()
        {
            Use(Local("/model.bin?key=hash", new string('0', 64)));
            Panel.PressPrimary();
            if (!await WaitUntil(() => !Panel.IsRunning, "the wrong-hash download to end")) return false;
            var files = Panel.Files;
            bool ok = Check(Panel.Screen == ModelDownloadScreen.Failed && Panel.Snapshot.Failure == ModelDownloadFailure.HashMismatch, "wrong hash: Failed / HashMismatch")
                & Check(!File.Exists(files.FinalPath) && !files.HasPartial, "wrong hash: no final and no .part left")
                & Check(Panel.PrimaryLabel.Text == "REINTENTAR", "wrong hash: REINTENTAR");
            await Shot("07_hash_failed.png");
            Panel.PressSecondary();
            return ok;
        }
    }
}
