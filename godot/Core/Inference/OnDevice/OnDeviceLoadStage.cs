namespace G3MM4.Inference
{
    /// <summary>
    /// What the shared on-device model is doing, in the order a load goes through it. LiteRT-LM
    /// reports no percentage, so the stages are all the progress there is.
    /// </summary>
    public enum OnDeviceLoadStage
    {
        /// <summary>Nothing asked yet (off the phone the host never leaves this).</summary>
        Idle,
        /// <summary>The model file is not on the phone yet: the download window handles it.</summary>
        NotInstalled,
        /// <summary>Resolving the model file on disk.</summary>
        Searching,
        /// <summary>The plugin received the load and is starting the runtime on a backend.</summary>
        StartingEngine,
        /// <summary>The runtime reads the weights (LiteRT-LM's Engine.initialize).</summary>
        LoadingModel,
        Ready,
        Failed
    }

    public enum OnDeviceLoadFailure
    {
        None,
        /// <summary>The load threw (a backend that would not start, a bad file, a missing plugin…).</summary>
        Error,
        /// <summary>The load did not answer within the timeout; the native call may still finish.</summary>
        Timeout,
        /// <summary>Not started: the last launches died while it loaded, so it waits for the player.</summary>
        Held
    }
}
