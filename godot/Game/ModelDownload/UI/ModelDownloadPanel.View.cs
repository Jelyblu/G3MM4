using System.Collections.Generic;
using System.Globalization;
using G3MM4.ModelDownload;
using G3MM4.Prompts;
using Godot;

namespace G3MM4.Game.ModelDownload.UI
{
    /// <summary>Puts the flow's screen and the download's snapshot into the scene's labels.</summary>
    public partial class ModelDownloadPanel
    {
        private void Render()
        {
            if (!IsInstanceValid(this)) return;
            Visible = _flow.Screen != ModelDownloadScreen.Hidden;
            if (!Visible || Texts == null || Config == null) return;

            var snap = Snapshot;
            var values = Values(snap);
            if (TitleLabel != null) TitleLabel.Text = Texts.Title;
            if (MessageLabel != null) MessageLabel.Text = Fill(Message(snap), values);
            if (DetailLabel != null) DetailLabel.Text = Fill(Detail(snap), values);
            RenderProgress(snap);
            RenderButton(PrimaryButton, PrimaryLabel, _flow.Primary);
            RenderButton(SecondaryButton, SecondaryLabel, _flow.Secondary);
        }

        private string Message(ModelDownloadSnapshot snap) => _flow.Screen switch
        {
            ModelDownloadScreen.Confirm => _flow.OpenedByGate ? Texts.Gate + "\n" + Texts.Confirm : Texts.Confirm,
            ModelDownloadScreen.NoSpace => Texts.NoSpace,
            ModelDownloadScreen.Transfer => Texts.Transfer,
            ModelDownloadScreen.Paused => _flow.OpenedByGate ? Texts.Gate + "\n" + Texts.Paused : Texts.Paused,
            ModelDownloadScreen.Verifying => Texts.Verifying,
            ModelDownloadScreen.Done => Texts.Done,
            ModelDownloadScreen.Failed => _crash != null ? Texts.Unexpected : snap.Failure switch
            {
                ModelDownloadFailure.Unexpected => Texts.Unexpected,
                ModelDownloadFailure.HashMismatch => Texts.HashMismatch,
                ModelDownloadFailure.NetworkGaveUp => Texts.Network,
                ModelDownloadFailure.Storage => Texts.Storage,
                _ => Texts.Server
            },
            _ => ""
        };

        private string Detail(ModelDownloadSnapshot snap)
        {
            if (_flow.Screen == ModelDownloadScreen.Confirm) return Texts.ConfirmDetail;
            if (_flow.Screen != ModelDownloadScreen.Transfer) return "";
            return snap.Phase switch
            {
                ModelDownloadPhase.WaitingToRetry => Texts.Retrying,
                ModelDownloadPhase.Connecting or ModelDownloadPhase.Idle => Texts.Connecting,
                _ => ""
            };
        }

        private Dictionary<string, string> Values(ModelDownloadSnapshot snap)
        {
            if (_flow.Screen == ModelDownloadScreen.Confirm && _freeBytes < 0 && _files != null)
                _freeBytes = ModelStorage.FreeBytes(_files.Directory);
            return new Dictionary<string, string>
            {
                ["SIZE"] = ModelDownloadFormat.Size(Config.SizeBytes),
                ["FREE"] = _freeBytes < 0 ? "?" : ModelDownloadFormat.Size(_freeBytes),
                ["NEED"] = ModelDownloadFormat.Size(_neededBytes),
                ["ATTEMPT"] = snap.Attempt.ToString(CultureInfo.InvariantCulture),
                ["SECONDS"] = ((int)System.Math.Ceiling(snap.RetryInSeconds)).ToString(CultureInfo.InvariantCulture),
                ["ERROR"] = _crash ?? snap.Error ?? ""
            };
        }

        private static string Fill(string template, Dictionary<string, string> values) =>
            string.IsNullOrEmpty(template) ? "" : PromptTemplateRenderer.Render(template, values);

        private void RenderProgress(ModelDownloadSnapshot snap)
        {
            var screen = _flow.Screen;
            long done = IsRunning || screen == ModelDownloadScreen.Done ? snap.Downloaded : _files?.PartBytes ?? 0;
            bool show = screen == ModelDownloadScreen.Transfer || screen == ModelDownloadScreen.Verifying
                || screen == ModelDownloadScreen.Done || (screen == ModelDownloadScreen.Paused && done > 0);
            if (ProgressGroup != null) ProgressGroup.Visible = show;
            if (!show) return;

            bool verifying = screen == ModelDownloadScreen.Verifying;
            float fraction = verifying ? snap.VerifyFraction : Config.SizeBytes > 0 ? (float)done / Config.SizeBytes : 0f;
            if (Bar != null) Bar.Value = fraction;
            if (PercentLabel != null) PercentLabel.Text = ModelDownloadFormat.Percent(fraction);
            if (AmountLabel != null) AmountLabel.Text = ModelDownloadFormat.Progress(verifying ? Config.SizeBytes : done, Config.SizeBytes);
            bool moving = screen == ModelDownloadScreen.Transfer && snap.Phase == ModelDownloadPhase.Downloading;
            if (SpeedLabel != null) SpeedLabel.Text = moving ? ModelDownloadFormat.Speed(snap.BytesPerSecond) : "";
            if (TimeLeftLabel != null)
                TimeLeftLabel.Text = moving ? Texts.TimeLeft.Replace("{TIME}", ModelDownloadFormat.TimeLeft(snap.EtaSeconds, Texts.TimeWords)) : "";
        }

        private void RenderButton(BaseButton button, Label label, ModelDownloadButton role)
        {
            if (button == null) return;
            button.Visible = role != ModelDownloadButton.None;
            // While a pause or cancel waits for the worker to let go of the file, nothing else starts.
            button.Disabled = _task != null && _afterStop != ModelDownloadCommand.None;
            if (label != null) label.Text = LabelFor(role);
        }

        private string LabelFor(ModelDownloadButton role) => role switch
        {
            ModelDownloadButton.Download => Texts.Download,
            ModelDownloadButton.Later => Texts.Later,
            ModelDownloadButton.Pause => Texts.Pause,
            ModelDownloadButton.Cancel => Texts.Cancel,
            ModelDownloadButton.Resume => Texts.Resume,
            ModelDownloadButton.Retry => Texts.Retry,
            ModelDownloadButton.CheckAgain => Texts.CheckAgain,
            ModelDownloadButton.Continue => Texts.Continue,
            _ => ""
        };
    }
}
