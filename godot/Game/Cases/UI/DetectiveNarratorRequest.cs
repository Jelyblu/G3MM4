using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Game.Shared.UI;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Streams the "detective commentary" from the LLM into a <see cref="Label"/>
    /// while a <see cref="TypingAudioLoop"/> plays a typing sound. Cancels any
    /// in-flight request when <see cref="RequestStreaming"/> is called again.
    /// Unity left the text empty when the engine was busy. A case's first scan
    /// starts the case, and Marius' briefing then holds the one engine, so the
    /// inspection card's comment never came; here the request waits for the
    /// engine to go idle instead (cancelled like any other request).
    /// The request also starts one main-thread turn later: the last scan of a case shows the
    /// card and then, in the same call, the gate's message, which cancels it. Unity sent that
    /// request and cancelled it about 1 ms in; deferring it sends nothing to Ollama at all.
    /// While nothing has arrived yet (waiting for the engine, then for the first token) the optional
    /// <see cref="ThinkingIndicator"/> shows Marius's link working; any token, the end, an error or
    /// a cancel hides it. Callbacks of a cancelled request leave it alone, since a newer one may own it.
    /// A request made while the model is still loading (on the phone, at game start) waits for it
    /// too, with the indicator saying so (<see cref="ModelWait"/>); it used to be dropped in silence.
    /// Plain class — owned by <see cref="CaseInterestInspectionUI"/> and the
    /// detective communicator.
    /// </summary>
    public sealed class DetectiveNarratorRequest
    {
        private readonly Label _target;
        private readonly TypingAudioLoop _typingAudio;
        private readonly ThinkingIndicator _waiting;
        private const int IdlePollMilliseconds = 100;
        private CancellationTokenSource _cts;

        public DetectiveNarratorRequest(Label target, TypingAudioLoop typingAudio, ThinkingIndicator waiting = null)
        {
            _target = target;
            _typingAudio = typingAudio;
            _waiting = waiting;
        }

        public void Cancel()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
            _typingAudio?.Stop();
            ThinkingIndicator.HideIfAlive(_waiting);
        }

        public void RequestStreaming(IInferenceEngine engine, string prompt)
        {
            Cancel();
            _cts = new CancellationTokenSource();

            if (engine == null || (engine.State != ModelLoadState.Ready && !ModelWait.ShouldWait(_target, engine)))
            {
                _typingAudio?.Stop();
                SetText(string.Empty);
                return;
            }

            SetText(string.Empty);
            if (_waiting != null && GodotObject.IsInstanceValid(_waiting)) _waiting.ShowWaiting();
            _ = StartWhenIdle(engine, prompt, _cts.Token);
        }

        private async Task StartWhenIdle(IInferenceEngine engine, string prompt, CancellationToken ct)
        {
            try
            {
                await Task.Yield();
                while (EngineAlive(engine) && (engine.IsGenerating || ModelWait.ShouldWait(_target, engine)))
                    await Task.Delay(IdlePollMilliseconds, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            if (ct.IsCancellationRequested) return;
            if (!TargetAlive() || !EngineAlive(engine) || engine.State != ModelLoadState.Ready)
            {
                ThinkingIndicator.HideIfAlive(_waiting);
                return;
            }
            Start(engine, prompt, ct);
        }

        private void Start(IInferenceEngine engine, string prompt, CancellationToken ct)
        {
            // Typing starts with the first word, not with the request: while the thinking line shows,
            // nothing is being typed yet.
            bool typing = false;
            try
            {
                engine.GenerateResponseStreaming(
                    prompt,
                    onToken: token =>
                    {
                        if (ct.IsCancellationRequested) return;
                        HideWaiting(ct);
                        if (!typing) { typing = true; _typingAudio?.Start(); }
                        if (TargetAlive()) _target.Text += token;
                    },
                    onComplete: fullResponse =>
                    {
                        HideWaiting(ct);
                        _typingAudio?.Stop();
                        if (string.IsNullOrWhiteSpace(fullResponse)) SetText(string.Empty);
                    },
                    onError: ex =>
                    {
                        HideWaiting(ct);
                        _typingAudio?.Stop();
                        GD.PushWarning($"[DetectiveNarratorRequest] Generation failed: {ex.Message}");
                        SetText(string.Empty);
                    },
                    ct: ct);
            }
            catch (Exception ex)
            {
                ThinkingIndicator.HideIfAlive(_waiting);
                _typingAudio?.Stop();
                GD.PushWarning($"[DetectiveNarratorRequest] Could not start generation: {ex.Message}");
                SetText(string.Empty);
            }
        }

        private void HideWaiting(CancellationToken ct)
        {
            if (!ct.IsCancellationRequested) ThinkingIndicator.HideIfAlive(_waiting);
        }

        private static bool EngineAlive(IInferenceEngine engine) =>
            engine is not GodotObject node || GodotObject.IsInstanceValid(node);

        private bool TargetAlive() => _target != null && GodotObject.IsInstanceValid(_target);

        private void SetText(string text)
        {
            if (TargetAlive()) _target.Text = text;
        }
    }
}
