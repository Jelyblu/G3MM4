using System;

namespace G3MM4.Gameplay.Inference.Runtime
{
    /// <summary>
    /// Configuration parameters for on-device LLM inference.
    /// Maps to LiteRT-LM / MediaPipe LLM Inference configuration options.
    /// </summary>
    [Serializable]
    public struct InferenceConfig
    {
        /// <summary>Maximum number of output tokens to generate.</summary>
        public int MaxTokens;

        /// <summary>Sampling temperature. Higher values produce more random output.</summary>
        public float Temperature;

        /// <summary>Top-K sampling: number of highest-probability tokens to consider.</summary>
        public int TopK;

        /// <summary>Random seed for reproducible generation. 0 = non-deterministic.</summary>
        public int RandomSeed;

        /// <summary>
        /// Preferred hardware backend for inference acceleration.
        /// </summary>
        public AccelerationBackend Backend;

        public static InferenceConfig Default => new InferenceConfig
        {
            MaxTokens   = 2048,
            Temperature = 0.8f,
            TopK        = 40,
            RandomSeed  = 0,
            Backend     = AccelerationBackend.Auto
        };
    }

    public enum AccelerationBackend
    {
        /// <summary>Let the runtime pick the best available backend (GPU > NPU > CPU).</summary>
        Auto,
        CPU,
        GPU,
        /// <summary>Neural Processing Unit (Tensor, Qualcomm, MediaTek).</summary>
        NPU
    }

    public enum ModelLoadState
    {
        Unloaded,
        Loading,
        Ready,
        Failed
    }
}
