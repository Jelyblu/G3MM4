using System;

namespace G3MM4.Inference
{
    /// <summary>Recovery (REINTENTAR, holding after crashes) and the path progress of the loader.</summary>
    public sealed partial class OnDeviceModelLoader
    {
        /// <summary>
        /// REINTENTAR after a timeout while the native load still runs: wait for it again with a
        /// fresh timeout rather than stacking a second load on the plugin's one worker.
        /// </summary>
        public bool Rearm()
        {
            if (!IsBusy || Stage != OnDeviceLoadStage.Failed) return false;
            _timedOut = false;
            _attemptStarted = _clock();
            Stage = _loadingStage;
            Failure = OnDeviceLoadFailure.None;
            Error = null;
            Log?.Invoke($"retry: still waiting for the {Backend} load already running");
            return true;
        }

        /// <summary>
        /// Shows a failure without loading: the previous launches died during the load, so the
        /// game waits for REINTENTAR instead of starting it (and maybe crashing) again.
        /// </summary>
        public void Hold(string reason)
        {
            if (IsBusy) return;
            _frozenElapsed = TimeSpan.Zero;
            Stage = OnDeviceLoadStage.Failed;
            Failure = OnDeviceLoadFailure.Held;
            Error = reason;
            Log?.Invoke($"held: {reason}");
        }

        /// <summary>Back to Idle so <see cref="Start"/> loads again (a backend switch). Not while a load runs.</summary>
        public void Forget()
        {
            if (IsBusy) return;
            Stage = OnDeviceLoadStage.Idle;
            Failure = OnDeviceLoadFailure.None;
            Error = null;
        }

        /// <summary>The model timed out on GPU and the native call still runs: only a restart frees the plugin for CPU.</summary>
        public bool GpuHung => IsBusy && Failure == OnDeviceLoadFailure.Timeout && Backend == AccelerationBackend.GPU;

        // The core reports 0.5 once the path is resolved, from whatever thread it is on.
        private sealed class PathProgress : IProgress<float>
        {
            private readonly OnDeviceModelLoader _owner;
            public PathProgress(OnDeviceModelLoader owner) => _owner = owner;
            public void Report(float value)
            {
                if (value >= 0.5f) _owner._pathResolved = true;
            }
        }
    }
}
