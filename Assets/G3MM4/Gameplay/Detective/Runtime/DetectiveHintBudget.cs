namespace G3MM4.Gameplay.Detective.Runtime
{
    /// <summary>
    /// Per-case question budget. The detective is "pedagogía, no muleta"
    /// (GDD §7): every question costs one charge, so the player learns to
    /// read the scene before asking. Plain class so it can be unit-tested.
    /// </summary>
    public sealed class DetectiveHintBudget
    {
        private int _capacity;

        public DetectiveHintBudget(int capacity)
        {
            Reset(capacity);
        }

        public int Capacity => _capacity;
        public int Remaining { get; private set; }
        public bool HasHints => Remaining > 0;

        public bool TryConsume()
        {
            if (Remaining <= 0) return false;
            Remaining--;
            return true;
        }

        public void Reset(int capacity)
        {
            _capacity = capacity < 0 ? 0 : capacity;
            Remaining = _capacity;
        }
    }
}
