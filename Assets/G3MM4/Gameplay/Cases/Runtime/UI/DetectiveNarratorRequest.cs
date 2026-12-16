using System;
using System.Threading;
using G3MM4.Gameplay.Inference.Runtime;
using TMPro;
using UnityEngine;

namespace G3MM4.Gameplay.Cases.Runtime.UI
{
    /// <summary>
    /// Streams the "detective commentary" from the LLM into a
    /// <see cref="TextMeshProUGUI"/> while a <see cref="TypingAudioLoop"/>
    /// plays a typing sound. Cancels any in-flight request when
    /// <see cref="RequestStreaming"/> is called again. Plain class — owned
    /// by <see cref="CaseInterestInspectionUI"/>.
    /// </summary>
    public sealed class DetectiveNarratorRequest
    {
        private readonly TextMeshProUGUI _target;
        private readonly TypingAudioLoop _typingAudio;
        private CancellationTokenSource _cts;

        public DetectiveNarratorRequest(TextMeshProUGUI target, TypingAudioLoop typingAudio)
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
                if (_target != null) _target.text = string.Empty;
                return;
            }

            if (_target != null) _target.text = string.Empty;
            _typingAudio?.Start();

            try
            {
                engine.GenerateResponseStreaming(
                    prompt,
                    onToken: token => { if (_target != null) _target.text += token; },
                    onComplete: fullResponse =>
                    {
                        _typingAudio?.Stop();
                        if (string.IsNullOrWhiteSpace(fullResponse) && _target != null)
                            _target.text = string.Empty;
                    },
                    onError: ex =>
                    {
                        _typingAudio?.Stop();
                        Debug.LogWarning($"[DetectiveNarratorRequest] Generation failed: {ex.Message}");
                        if (_target != null) _target.text = string.Empty;
                    },
                    ct: _cts.Token);
            }
            catch (Exception ex)
            {
                _typingAudio?.Stop();
                Debug.LogWarning($"[DetectiveNarratorRequest] Could not start generation: {ex.Message}");
                if (_target != null) _target.text = string.Empty;
            }
        }
    }
}
