using System;

namespace G3MM4.Inference
{
    /// <summary>The player-facing lines for a load, from its state and the texts resource.</summary>
    public static class ModelLoadStatusText
    {
        /// <summary>m:ss, or h:mm:ss past an hour. Negative counts as zero.</summary>
        public static string Elapsed(TimeSpan elapsed)
        {
            long seconds = Math.Max(0L, (long)elapsed.TotalSeconds);
            long h = seconds / 3600, m = seconds / 60 % 60, s = seconds % 60;
            return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m}:{s:00}";
        }

        public static string BackendName(AccelerationBackend backend) =>
            backend == AccelerationBackend.GPU ? "GPU" : backend == AccelerationBackend.NPU ? "NPU" : "CPU";

        /// <summary>The main line: what the load is doing now. Empty when there is nothing to tell.</summary>
        public static string StageLine(IModelLoadTexts texts, OnDeviceModelLoader loader) =>
            Fill(StageTemplate(texts, loader), loader);

        /// <summary>The second line: the fallback, the reason of a failure, or a hint while loading.</summary>
        public static string Detail(IModelLoadTexts texts, OnDeviceModelLoader loader)
        {
            string body = DetailBody(texts, loader);
            if (string.IsNullOrEmpty(loader.Notice)) return body;
            if (string.IsNullOrEmpty(body)) return loader.Notice;
            // A failure's reason comes first; while loading the notice says more than the hint.
            return loader.Stage == OnDeviceLoadStage.Failed ? $"{body}\n{loader.Notice}" : $"{loader.Notice}\n{body}";
        }

        private static string DetailBody(IModelLoadTexts texts, OnDeviceModelLoader loader)
        {
            if (loader.Stage == OnDeviceLoadStage.Failed && loader.Failure == OnDeviceLoadFailure.Held) return string.Empty;
            if (loader.Stage == OnDeviceLoadStage.Failed)
            {
                string reason = Fill(texts.FailedHint, loader);
                return string.IsNullOrEmpty(loader.FallbackReason) ? reason : $"{reason}\n{FillFallback(texts, loader)}";
            }
            if (!loader.IsLoading) return string.Empty;
            return string.IsNullOrEmpty(loader.FallbackReason)
                ? Fill(texts.LoadingHint, loader)
                : FillFallback(texts, loader);
        }

        /// <summary>For a line that waits on the LLM: null when the model is ready (or not hosted).</summary>
        public static string WaitingCaption(IModelLoadTexts texts, OnDeviceModelLoader loader)
        {
            if (loader.Stage == OnDeviceLoadStage.Ready || loader.Stage == OnDeviceLoadStage.Idle) return null;
            string template = loader.Stage switch
            {
                OnDeviceLoadStage.Failed => texts.WaitingAfterFailure,
                OnDeviceLoadStage.NotInstalled => texts.WaitingNotInstalled,
                _ => texts.WaitingWhileLoading
            };
            return Fill(template, loader);
        }

        private static string StageTemplate(IModelLoadTexts texts, OnDeviceModelLoader loader) => loader.Stage switch
        {
            OnDeviceLoadStage.NotInstalled => texts.NotInstalled,
            OnDeviceLoadStage.Searching => texts.Searching,
            OnDeviceLoadStage.StartingEngine => texts.StartingEngine,
            OnDeviceLoadStage.LoadingModel => texts.LoadingModel,
            OnDeviceLoadStage.Ready => texts.Ready,
            OnDeviceLoadStage.Failed => loader.Failure switch
            {
                OnDeviceLoadFailure.Held => texts.Held,
                OnDeviceLoadFailure.Timeout => loader.GpuHung ? texts.TimedOutGpu : texts.TimedOut,
                _ => texts.Failed
            },
            _ => string.Empty
        };

        private static string FillFallback(IModelLoadTexts texts, OnDeviceModelLoader loader) =>
            (texts.FallbackNote ?? string.Empty).Replace("{ERROR}", loader.FallbackReason ?? string.Empty);

        private static string Fill(string template, OnDeviceModelLoader loader) =>
            (template ?? string.Empty)
                .Replace("{BACKEND}", BackendName(loader.Backend))
                .Replace("{TIME}", Elapsed(loader.Elapsed))
                .Replace("{MINUTES}", loader.Timeout.TotalMinutes.ToString("0.#"))
                .Replace("{ERROR}", loader.Error ?? string.Empty);
    }
}
