namespace G3MM4.Inference
{
    /// <summary>
    /// Everything the player reads about the on-device model load. The game's resource is
    /// ModelLoadTexts.tres; placeholders: {BACKEND}, {TIME}, {MINUTES}, {ERROR}.
    /// </summary>
    public interface IModelLoadTexts
    {
        string Searching { get; }
        string StartingEngine { get; }
        string LoadingModel { get; }
        string Ready { get; }
        string Failed { get; }
        string TimedOut { get; }
        /// <summary>Timed out on GPU with the native call still running: only a restart frees the plugin for CPU.</summary>
        string TimedOutGpu { get; }
        /// <summary>Not started because the last launches died while it loaded ({ERROR} is the reason).</summary>
        string Held { get; }
        string NotInstalled { get; }
        string LoadingHint { get; }
        string FallbackNote { get; }
        string FailedHint { get; }
        /// <summary>A line that waits on the LLM while the model still loads (thinking indicator, decoder, interrogation).</summary>
        string WaitingWhileLoading { get; }
        /// <summary>The same, when the load failed.</summary>
        string WaitingAfterFailure { get; }
        string WaitingNotInstalled { get; }
    }
}
