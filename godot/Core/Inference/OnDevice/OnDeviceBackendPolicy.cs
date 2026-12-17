using System.Collections.Generic;

namespace G3MM4.Inference
{
    /// <summary>
    /// Which backends a load tries, in order. GPU first: on the same .litertlm file LiteRT-LM's
    /// model card measures ~6× the prefill speed and under half the CPU memory of the CPU backend,
    /// and the game's prompts are long (prefill-bound). CPU always follows as the fallback, because
    /// GPU init fails on some phones. A GPU load that never finished last time (the app died in
    /// it) means GPU crashes natively on this phone, so it is skipped from then on.
    /// </summary>
    public static class OnDeviceBackendPolicy
    {
        public static IReadOnlyList<AccelerationBackend> Attempts(AccelerationBackend preference, bool gpuBlocked)
        {
            if (preference == AccelerationBackend.CPU || gpuBlocked)
                return new[] { AccelerationBackend.CPU };
            return new[] { AccelerationBackend.GPU, AccelerationBackend.CPU };
        }
    }
}
