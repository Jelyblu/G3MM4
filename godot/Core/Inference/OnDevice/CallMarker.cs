using System;

namespace G3MM4.Inference
{
    /// <summary>
    /// A file that exists only while a risky native call runs, so a launch that finds it knows the
    /// previous run died inside that call. While the app is in the background it is taken away
    /// (and put back on return): Android killing a backgrounded app is not a crash of the call.
    /// Thread-safe; IO errors are reported and ignored, since a missing marker only costs the
    /// crash detection, never the load.
    /// </summary>
    public sealed class CallMarker
    {
        private readonly object _lock = new object();
        private readonly Action<string> _write;
        private readonly Action _delete;
        private string _armedWith;
        private bool _suspended;

        public CallMarker(Action<string> write, Action delete)
        {
            _write = write;
            _delete = delete;
        }

        public Action<string> OnError { get; set; }

        public bool IsArmed { get { lock (_lock) return _armedWith != null; } }

        public void Arm(string what)
        {
            lock (_lock)
            {
                _armedWith = what ?? "";
                if (!_suspended) Try(() => _write(_armedWith));
            }
        }

        public void Disarm()
        {
            lock (_lock)
            {
                bool was = _armedWith != null;
                _armedWith = null;
                if (was && !_suspended) Try(_delete);
            }
        }

        public void Suspend()
        {
            lock (_lock)
            {
                if (_suspended) return;
                _suspended = true;
                if (_armedWith != null) Try(_delete);
            }
        }

        public void Resume()
        {
            lock (_lock)
            {
                if (!_suspended) return;
                _suspended = false;
                if (_armedWith != null) Try(() => _write(_armedWith));
            }
        }

        private void Try(Action io)
        {
            try { io(); }
            catch (Exception ex) { OnError?.Invoke($"marker: {ex.GetType().Name}: {ex.Message}"); }
        }
    }
}
