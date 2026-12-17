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
            Fill(StageTemplate(texts, loader.Stage, loader.Failure), loader);

        /// <summary>The second line: the fallback, the reason of a failure, or a hint while loading.</summary>
        public static string Detail(IModelLoadTexts texts, OnDeviceModelLoader loader)
        {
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
            return Fill(loader.Stage == OnDeviceLoadStage.Failed ? texts.WaitingAfterFailure : texts.WaitingWhileLoading, loader);
        }

        private static string StageTemplate(IModelLoadTexts texts, OnDeviceLoadStage stage, OnDeviceLoadFailure failure) => stage switch
        {
            OnDeviceLoadStage.Searching => texts.Searching,
            OnDeviceLoadStage.StartingEngine => texts.StartingEngine,
            OnDeviceLoadStage.LoadingModel => texts.LoadingModel,
            OnDeviceLoadStage.Ready => texts.Ready,
            OnDeviceLoadStage.Failed => failure == OnDeviceLoadFailure.Timeout ? texts.TimedOut : texts.Failed,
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
