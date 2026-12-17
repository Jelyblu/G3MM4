using G3MM4.Inference;

namespace G3MM4.Interrogation
{
    /// <summary>
    /// The status line under the cooperation bar. Unity composed it inside
    /// <c>InterrogationStatusPresenter</c>; it reads no UI, so it lives in
    /// Core where it can be tested.
    /// </summary>
    public static class InterrogationStatusText
    {
        public static string Compose(IInferenceEngine engine, bool isGenerating, bool succeeded, bool failed)
        {
            if (engine == null) return "Engine: Missing";
            if (engine.State == ModelLoadState.Failed && !string.IsNullOrWhiteSpace(engine.LastError))
                return $"Engine failed: {engine.LastError}";
            if (engine.State != ModelLoadState.Ready) return $"Engine: {engine.State}";
            // The wait is told in the chat by the reply indicator, with the NPC's name; saying it here too
            // would repeat it, in English, as a generic "NPC".
            if (isGenerating) return string.Empty;
            if (succeeded) return "Cooperation maxed: ask anything or exit";
            if (failed) return "Interrogation failed";
            return "Type your message in English";
        }

        /// <summary>Label shown on the stop button: STOP while generating, EXIT otherwise.</summary>
        public static string StopButtonLabel(bool generating) => generating ? "STOP" : "EXIT";
    }
}
