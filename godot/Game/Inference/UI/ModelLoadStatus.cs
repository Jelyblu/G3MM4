using G3MM4.Game.Shared;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.UI
{
    /// <summary>
    /// Compact card that tells what the on-device model is doing (searching, starting the engine on
    /// GPU or CPU, loading, ready, failed) with the elapsed time, so a phone loading Gemma never
    /// looks hung. LiteRT-LM gives no percentage, so there is no bar. On failure it says why and
    /// offers REINTENTAR; USAR CPU / PROBAR GPU switches the backend (remembered on the phone), and
    /// COMPARTIR (Android's share sheet) and COPIAR send the diagnostic report.
    /// One instance in the Lobby and one per case scene; it reads the <see cref="OnDeviceModel"/>
    /// autoload and shows nothing off the phone.
    /// </summary>
    [GlobalClass]
    public partial class ModelLoadStatus : Control
    {
        private const double RefreshSeconds = 0.25;
        private double _sinceRefresh = RefreshSeconds, _readyFor, _feedbackFor;
        private OnDeviceLoadStage _lastStage = OnDeviceLoadStage.Idle;

        public override void _EnterTree()
        {
            if (RetryButton != null) RetryButton.Pressed += OnRetry;
            if (BackendButton != null) BackendButton.Pressed += OnBackend;
            if (ShareButton != null) ShareButton.Pressed += OnShare;
            if (CopyButton != null) CopyButton.Pressed += OnCopy;
        }

        public override void _ExitTree()
        {
            if (RetryButton != null) RetryButton.Pressed -= OnRetry;
            if (BackendButton != null) BackendButton.Pressed -= OnBackend;
            if (ShareButton != null) ShareButton.Pressed -= OnShare;
            if (CopyButton != null) CopyButton.Pressed -= OnCopy;
        }

        public override void _Ready()
        {
            RequiredWire.Check(this, Card, nameof(Card));
            RequiredWire.Check(this, StageLabel, nameof(StageLabel));
            RequiredWire.Check(this, RetryButton, nameof(RetryButton));
            RequiredWire.Check(this, CopyButton, nameof(CopyButton));
            RequiredWire.Check(this, BackendButton, nameof(BackendButton));
            Visible = false;
        }

        /// <summary>True while the card is on screen (the check scene reads it).</summary>
        public bool IsShowing => Visible;

        public override void _Process(double delta)
        {
            _readyFor += delta;
            if (_feedbackFor > 0 && (_feedbackFor -= delta) <= 0 && FeedbackLabel != null) FeedbackLabel.Visible = false;
            if ((_sinceRefresh += delta) < RefreshSeconds) return;
            _sinceRefresh = 0;
            Refresh();
        }

        /// <summary>Redraws from the autoload now (also called by the check scene).</summary>
        public void Refresh()
        {
            var host = OnDeviceModel.Resolve(this);
            var loader = host != null && host.IsActive ? host.Loader : null;
            var texts = host?.Texts;
            if (loader == null || texts == null) { Visible = false; return; }

            if (loader.Stage != _lastStage)
            {
                if (loader.Stage == OnDeviceLoadStage.Ready) _readyFor = 0;
                _lastStage = loader.Stage;
            }
            // Not installed: the download panel speaks for itself.
            Visible = loader.Stage switch
            {
                OnDeviceLoadStage.Idle or OnDeviceLoadStage.NotInstalled => false,
                OnDeviceLoadStage.Ready => StayWhenReady || _readyFor < ReadyLingerSeconds,
                _ => true
            };
            if (!Visible) return;

            bool failed = loader.Stage == OnDeviceLoadStage.Failed;
            SetText(TitleLabel, texts.Title);
            SetText(ElapsedLabel, loader.Stage == OnDeviceLoadStage.Ready ? "" : ModelLoadStatusText.Elapsed(loader.Elapsed));
            SetText(StageLabel, ModelLoadStatusText.StageLine(texts, loader));
            SetText(DetailLabel, ModelLoadStatusText.Detail(texts, loader));
            if (StageLabel != null) StageLabel.Modulate = failed ? FailureColor : StageColor;
            if (RetryButton != null) RetryButton.Visible = failed;
            SetText(BackendLabel, host.PrefersCpu ? texts.TryGpu : texts.UseCpu);
            if (ShareButton != null) ShareButton.Visible = Engine.HasSingleton(AndroidRuntime.LiteRtPluginSingleton);
            SetText(RetryLabel, texts.Retry);
            SetText(ShareLabel, texts.Share);
            SetText(CopyLabel, texts.Copy);
        }

        private void OnRetry()
        {
            OnDeviceModel.Resolve(this)?.Retry();
            Refresh();
        }

        private void OnBackend()
        {
            var host = OnDeviceModel.Resolve(this);
            if (host == null) return;
            if (host.PrefersCpu) host.TryGpu();
            else host.UseCpu();
            Refresh();
        }

        private void OnShare()
        {
            var host = OnDeviceModel.Resolve(this);
            string report = LlmReport.Build(host);
            bool shared = LlmReport.Share(host?.Texts?.ShareTitle, report);
            if (!shared) LlmReport.Copy(report);
            ShowFeedback(shared ? host?.Texts?.Shared : host?.Texts?.Copied);
        }

        private void OnCopy()
        {
            var host = OnDeviceModel.Resolve(this);
            LlmReport.Copy(LlmReport.Build(host));
            ShowFeedback(host?.Texts?.Copied);
        }

        private void ShowFeedback(string text)
        {
            if (FeedbackLabel == null) return;
            FeedbackLabel.Text = text ?? "";
            FeedbackLabel.Visible = true;
            _feedbackFor = FeedbackSeconds;
        }

        private static void SetText(Label label, string text)
        {
            if (label != null && label.Text != text) label.Text = text ?? "";
        }
    }
}
