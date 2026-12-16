using System;
using G3MM4.Inference;

namespace G3MM4.Interrogation
{
    /// <summary>
    /// Wraps the "clear the model's conversation state at the start of a new
    /// encounter" flow with all the guardrails: skip when disabled, only run
    /// once per encounter, respect engine load/generation state, and
    /// distinguish silent deferrals (Awake, before the engine finished loading)
    /// from user-facing failures (send button pressed but reset couldn't run).
    /// </summary>
    public sealed class InterrogationSessionResetter
    {
        private readonly bool _resetOnEncounter;
        private bool _resetForEncounter;

        public InterrogationSessionResetter(bool resetOnEncounter)
        {
            _resetOnEncounter = resetOnEncounter;
        }

        /// <summary>Reset the completed flag; call at StartNewEncounter.</summary>
        public void MarkNewEncounter() => _resetForEncounter = false;

        /// <summary>
        /// Idempotent: returns true if the reset already ran (or isn't needed);
        /// otherwise attempts it and returns whether it succeeded.
        /// </summary>
        public bool EnsureReset(IInferenceEngine engine, Action<string> reportBlocked)
        {
            if (!_resetOnEncounter || _resetForEncounter) return true;
            return TryReset(engine, reportBlocked, silent: false);
        }

        /// <summary>
        /// Attempt the reset silently — used from Awake / OnBegin. Unity logged
        /// through Debug.LogWarning; the caller passes its warning sink.
        /// </summary>
        public void TryResetSilently(IInferenceEngine engine, Action<string> logWarning, string ownerContext = "InterrogationGameUI")
        {
            if (!_resetOnEncounter) { _resetForEncounter = true; return; }
            TryReset(engine, blocked => logWarning?.Invoke($"[{ownerContext}] Deferred model session reset: {blocked}"), silent: true);
        }

        private bool TryReset(IInferenceEngine engine, Action<string> reportBlocked, bool silent)
        {
            if (!_resetOnEncounter) { _resetForEncounter = true; return true; }

            if (engine == null)
            {
                if (!silent) reportBlocked?.Invoke("Cannot clear model context: inference engine is not configured.");
                return false;
            }
            if (engine.State != ModelLoadState.Ready)
            {
                if (!silent) reportBlocked?.Invoke(
                    $"Cannot clear model context while engine is {engine.State}. Wait for it to finish loading.");
                return false;
            }
            if (engine.IsGenerating)
            {
                if (!silent) reportBlocked?.Invoke("Cannot clear model context while a response is still generating.");
                return false;
            }

            try
            {
                engine.ResetSession();
                _resetForEncounter = true;
                return true;
            }
            catch (Exception ex)
            {
                reportBlocked?.Invoke(silent
                    ? ex.Message
                    : $"Could not clear model context: {ex.Message}");
                return false;
            }
        }
    }
}
