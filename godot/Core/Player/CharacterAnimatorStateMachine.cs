namespace G3MM4.Player
{
    public enum CharacterAnimationState { Idle, Walk, Dance }

    /// <summary>
    /// The G3MM4 AnimatorController (G3MM4.controller) without the engine: Idle is the default
    /// state, an IsMoving bool switches Idle and Walk, a Dance trigger enters Dance from any state
    /// (itself included) and Dance returns to Idle after one full loop. As in Unity, a trigger
    /// stays armed until a transition consumes it, and any-state transitions are checked first.
    /// </summary>
    public sealed class CharacterAnimatorStateMachine
    {
        private bool _danceTrigger;

        public CharacterAnimationState State { get; private set; } = CharacterAnimationState.Idle;

        public void TriggerDance() => _danceTrigger = true;

        /// <summary>
        /// Evaluate the transitions once per frame. <paramref name="loopCompleted"/> is whether the
        /// current state's clip has played through at least once (Unity's exit time 1).
        /// Returns true when it entered a state, which then has to start playing.
        /// </summary>
        public bool Update(bool isMoving, bool loopCompleted)
        {
            if (_danceTrigger)
            {
                _danceTrigger = false;
                return Enter(CharacterAnimationState.Dance);
            }

            switch (State)
            {
                case CharacterAnimationState.Idle when isMoving:
                    return Enter(CharacterAnimationState.Walk);
                case CharacterAnimationState.Walk when !isMoving:
                    return Enter(CharacterAnimationState.Idle);
                case CharacterAnimationState.Dance when loopCompleted:
                    return Enter(CharacterAnimationState.Idle);
                default:
                    return false;
            }
        }

        private bool Enter(CharacterAnimationState state)
        {
            State = state;
            return true;
        }
    }
}
