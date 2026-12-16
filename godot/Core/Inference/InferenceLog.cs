using System;

namespace G3MM4.Inference
{
    /// <summary>
    /// Warning and error sink for the engine-free inference code. The game routes it to
    /// GD.PushWarning / GD.PushError; tests and tools fall back to stderr.
    /// </summary>
    public static class InferenceLog
    {
        public static Action<string> Warning { get; set; } = message => Console.Error.WriteLine(message);
        public static Action<string> Error { get; set; } = message => Console.Error.WriteLine(message);

        internal static void Warn(string message) => Warning?.Invoke(message);
        internal static void Fail(string message) => Error?.Invoke(message);
    }
}
