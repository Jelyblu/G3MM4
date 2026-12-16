using System;
using System.Threading;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Streams the "detective commentary" from the LLM into a <see cref="Label"/>
    /// while a <see cref="TypingAudioLoop"/> plays a typing sound. Cancels any
    /// in-flight request when <see cref="RequestStreaming"/> is called again.
    /// Plain class — owned by <see cref="CaseInterestInspectionUI"/> and the
    /// detective communicator.
    /// </summary>
    public sealed class DetectiveNarratorRequest
    {
        private readonly Label _target;
        private readonly TypingAudioLoop _typingAudio;
        private CancellationTokenSource _cts;

        public DetectiveNarratorRequest(Label target, TypingAudioLoop typingAudio)
        {
            _target = target;
            _typingAudio = typingAudio;
        }

        public void Cancel()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _typingAudio?.Stop();
        }

        public void RequestStreaming(IInferenceEngine engine, string prompt)
        {
            Cancel();
            _cts = new CancellationTokenSource();

            if (engine == null || engine.State != ModelLoadState.Ready || engine.IsGenerating)
            {
                _typingAudio?.Stop();
                SetText(string.Empty);
                return;
            }

            SetText(string.Empty);
            _typingAudio?.Start();

            try
            {
                engine.GenerateResponseStreaming(
                    prompt,
                    onToken: token => { if (TargetAlive()) _target.Text += token; },
                    onComplete: fullResponse =>
                    {
                        _typingAudio?.Stop();
                        if (string.IsNullOrWhiteSpace(fullResponse)) SetText(string.Empty);
                    },
                    onError: ex =>
                    {
                        _typingAudio?.Stop();
                        GD.PushWarning($"[DetectiveNarratorRequest] Generation failed: {ex.Message}");
                        SetText(string.Empty);
                    },
                    ct: _cts.Token);
            }
            catch (Exception ex)
            {
                _typingAudio?.Stop();
                GD.PushWarning($"[DetectiveNarratorRequest] Could not start generation: {ex.Message}");
                SetText(string.Empty);
            }
        }

        private bool TargetAlive() => _target != null && GodotObject.IsInstanceValid(_target);

        private void SetText(string text)
        {
            if (TargetAlive()) _target.Text = text;
        }
    }
}
