using System;

namespace G3MM4.Game.Inference
{
    /// <summary>An on-device runtime that tells which stage its load reached ("engine", "model"), on the main thread.</summary>
    public interface IReportsLoadStage
    {
        Action<string> StageReported { get; set; }
    }
}
