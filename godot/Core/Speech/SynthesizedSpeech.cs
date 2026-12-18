using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace G3MM4.Speech
{
    /// <summary>
    /// Speech the game makes itself: each line is synthesized off the main thread, then played on
    /// its speaker's bus. A line replaced or stopped while it was being synthesized ends at once
    /// and its audio is dropped when it arrives, so only the newest line is ever heard.
    /// </summary>
    public sealed class SynthesizedSpeech : ITextToSpeech, IDisposable
    {
        private readonly ISpeechSynthesizer _synth;
        private readonly IPcmOutput _output;
        private readonly Action<Action> _postToMain;
        private readonly string _defaultBus;
        private int _current;
        private bool _disposed;

        /// <param name="postToMain">Runs an action on the main thread (Godot: a deferred call).</param>
        /// <param name="defaultBus">The bus of a speaker that names none.</param>
        public SynthesizedSpeech(ISpeechSynthesizer synth, IPcmOutput output, Action<Action> postToMain, string defaultBus)
        {
            _synth = synth ?? throw new ArgumentNullException(nameof(synth));
            _output = output ?? throw new ArgumentNullException(nameof(output));
            _postToMain = postToMain ?? throw new ArgumentNullException(nameof(postToMain));
            _defaultBus = defaultBus ?? "";
            _output.Finished += OnFinished;
        }

        public SpeechEngineKind Kind => SpeechEngineKind.Synthesizer;

        public event Action<int> UtteranceEnded;

        /// <summary>The last synthesis started; diagnostics wait on it.</summary>
        public Task Synthesis { get; private set; } = Task.CompletedTask;

        public IReadOnlyList<SpeechVoice> GetVoices() => _synth.GetVoices();

        public void Speak(SpeechRequest request)
        {
            EndCurrent();
            int id = request.UtteranceId;
            _current = id;
            string bus = request.Synth.Bus.Length > 0 ? request.Synth.Bus : _defaultBus;
            Synthesis = Task.Run(() => _synth.Synthesize(request.Text, request.VoiceId, request.Synth.PitchHz, request.SynthStretch))
                .ContinueWith(done =>
                {
                    PcmClip clip = done.IsCompletedSuccessfully ? done.Result : null;
                    _postToMain(() => OnSynthesized(id, clip, bus, request.Volume));
                }, TaskScheduler.Default);
        }

        public void Stop() => EndCurrent();

        public void Dispose()
        {
            _disposed = true;
            _output.Finished -= OnFinished;
        }

        private void OnSynthesized(int id, PcmClip clip, string bus, int volume)
        {
            if (_disposed || id != _current) return;
            if (clip == null || clip.IsEmpty)
            {
                _current = 0;
                UtteranceEnded?.Invoke(id);
                return;
            }
            _output.Play(clip, bus, volume, id);
        }

        private void OnFinished(int id)
        {
            if (_disposed || id != _current) return;
            _current = 0;
            UtteranceEnded?.Invoke(id);
        }

        private void EndCurrent()
        {
            if (_current == 0) return;
            int id = _current;
            _current = 0;
            _output.Stop();
            UtteranceEnded?.Invoke(id);
        }
    }
}
