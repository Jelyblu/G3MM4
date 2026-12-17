using System;
using System.Text;
using System.Diagnostics;
using System.Threading;
using G3MM4.Inference;

namespace G3MM4.Game.Inference
{
    /// <summary>Worker/main-thread plumbing of <see cref="AndroidLlmPluginClient"/>.</summary>
    public sealed partial class AndroidLlmPluginClient
    {
        private static readonly Stopwatch Clock = Stopwatch.StartNew();

        /// <summary>Runs inline on the main thread, or posts there and blocks the calling worker until done.</summary>
        private void OnMain(Action action)
        {
            if (_main == null || SynchronizationContext.Current == _main)
            {
                action();
                return;
            }

            using var finished = new ManualResetEventSlim(false);
            Exception failure = null;
            _main.Post(_ =>
            {
                try { action(); }
                catch (Exception ex) { failure = ex; }
                finally { finished.Set(); }
            }, null);
            finished.Wait();
            if (failure != null) throw failure;
        }

        private sealed class Request
        {
            public Request(Action<string> onToken, CancellationToken ct, GenerationTimer timer)
            {
                OnToken = onToken;
                Ct = ct;
                Timer = timer;
            }

            public readonly GenerationTimer Timer;

            public readonly StringBuilder Text = new StringBuilder();
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
            public readonly Action<string> OnToken;
            public readonly CancellationToken Ct;
            public string Error;
        }
    }
}
