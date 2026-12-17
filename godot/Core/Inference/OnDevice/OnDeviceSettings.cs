using System.Collections.Generic;

namespace G3MM4.Inference
{
    /// <summary>
    /// What the phone remembers about the on-device model between launches: the player's backend
    /// choice (USAR CPU / PROBAR GPU), why GPU is off if it is, and how many launches in a row died
    /// while the model loaded. The game stores it in user://llm/settings.cfg.
    /// </summary>
    public sealed class OnDeviceSettings
    {
        /// <summary>Launches in a row that died during the preload before the game stops starting it by itself.</summary>
        public const int CrashLoopLimit = 2;

        /// <summary>Auto (GPU, then CPU) or CPU.</summary>
        public AccelerationBackend PlayerBackend { get; set; } = AccelerationBackend.Auto;
        /// <summary>Why GPU is off on this phone (a GPU crash, error or hang), or null. PROBAR GPU clears it.</summary>
        public string GpuBlockedReason { get; set; }
        public int CrashedPreloads { get; set; }

        /// <summary>
        /// Errors that come from the APK, not the phone (a stale plugin AAR, a missing plugin): they
        /// fail on CPU just the same, so they say nothing about the GPU and never turn it off.
        /// Seen 2026-12-17: an APK built with old AARs marked "GPU off" on an S24 Ultra.
        /// </summary>
        public static bool IsBuildProblem(string error) =>
            error != null && (error.Contains("speaks protocol") || error.Contains("plugin is not in this build"));

        /// <summary>Turns GPU off for this phone, unless the failure is the build's fault.</summary>
        public bool BlockGpu(string reason)
        {
            if (IsBuildProblem(reason)) return false;
            GpuBlockedReason = reason;
            return true;
        }

        /// <summary>A block a previous, broken build left (see <see cref="IsBuildProblem"/>) is lifted on load.</summary>
        public bool ForgetBuildProblemBlock()
        {
            if (!IsBuildProblem(GpuBlockedReason)) return false;
            GpuBlockedReason = null;
            return true;
        }

        public bool UsesCpuOnly => PlayerBackend == AccelerationBackend.CPU || GpuBlockedReason != null;

        /// <summary>The previous launch died in the middle of the preload two times in a row: wait for the player.</summary>
        public bool HoldAutostart => CrashedPreloads >= CrashLoopLimit;

        /// <summary>Backends to try, given the designer's export (CPU forces CPU) and what the phone learned.</summary>
        public IReadOnlyList<AccelerationBackend> Attempts(AccelerationBackend designer) =>
            OnDeviceBackendPolicy.Attempts(designer == AccelerationBackend.CPU || UsesCpuOnly ? AccelerationBackend.CPU : AccelerationBackend.Auto, false);

        /// <summary>
        /// At launch, from the markers the previous run left: a preload it never finished, and a
        /// GPU call (init or reply) that never returned. Returns a log line, or null.
        /// </summary>
        public string ApplyLaunchMarkers(bool preloadDied, string gpuCallDied)
        {
            // A launch that never preloaded (held, then closed) neither adds nor clears: only a finished preload clears.
            if (preloadDied) CrashedPreloads++;
            if (gpuCallDied != null) GpuBlockedReason = gpuCallDied;
            if (!preloadDied && gpuCallDied == null) return null;
            return $"the last run died {(gpuCallDied != null ? "inside a GPU call (" + gpuCallDied + ")" : "while the model loaded")}: " +
                   $"{CrashedPreloads} preload(s) in a row{(HoldAutostart ? ", so it will not start by itself" : "")}{(GpuBlockedReason != null ? ", GPU off" : "")}";
        }

        /// <summary>A preload that reached Ready or failed cleanly ends a crash streak.</summary>
        public void PreloadFinished() => CrashedPreloads = 0;

        public void UseCpu() => PlayerBackend = AccelerationBackend.CPU;

        public void TryGpu()
        {
            PlayerBackend = AccelerationBackend.Auto;
            GpuBlockedReason = null;
        }
    }
}
