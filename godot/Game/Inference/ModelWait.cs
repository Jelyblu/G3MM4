using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Whether a request should wait for the model rather than give up. Before the shared
    /// on-device model, a request made while it loaded was dropped in silence (an empty comment
    /// from Marius, a briefing that never came). Now it waits: during any load, and on the phone
    /// also after a failed one, which REINTENTAR on the load status can still fix.
    /// </summary>
    public static class ModelWait
    {
        public static bool ShouldWait(Node from, IInferenceEngine engine)
        {
            if (engine == null) return false;
            if (engine.State == ModelLoadState.Loading) return true;
            var host = OnDeviceModel.Resolve(from);
            return host != null && host.IsActive && host.Hosts(engine) && engine.State != ModelLoadState.Ready;
        }

        /// <summary>What to tell the player while waiting on the shared model, or null if it is ready (or off the phone).</summary>
        public static string Caption(Node from) => OnDeviceModel.Resolve(from)?.WaitingCaption();
    }
}
