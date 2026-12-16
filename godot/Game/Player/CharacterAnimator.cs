using G3MM4.Player;
using G3MM4.Shared;
using Godot;

namespace G3MM4.Game.Player
{
    /// <summary>
    /// Plays the G3MM4 AnimatorController on an AnimatedSprite2D: the state logic is
    /// <see cref="CharacterAnimatorStateMachine"/>, the animations are the controller's states in the
    /// converted SpriteFrames (state speed already baked into their fps). A state with a cycle offset
    /// (Walk, 0.26) starts mid-clip like Unity's AnimatorState.cycleOffset.
    /// </summary>
    [GlobalClass]
    public partial class CharacterAnimator : Node
    {
        [Export] public AnimatedSprite2D Sprite { get; set; }

        private readonly CharacterAnimatorStateMachine _machine = new();
        private bool _loopCompleted;

        /// <summary>The controller's IsMoving bool.</summary>
        public bool IsMoving { get; set; }

        public CharacterAnimationState State => _machine.State;

        /// <summary>The controller's Dance trigger.</summary>
        public void TriggerDance() => _machine.TriggerDance();

        public override void _EnterTree()
        {
            if (Sprite == null) return;
            Sprite.AnimationLooped += OnLooped;
            Sprite.AnimationFinished += OnLooped;
        }

        public override void _Ready()
        {
            // Unity's Animator evaluates after every script's Update; run after the controller.
            ProcessPriority = 10;
            if (Sprite != null) Play(_machine.State);
        }

        public override void _ExitTree()
        {
            if (Sprite == null || !IsInstanceValid(Sprite)) return;
            Sprite.AnimationLooped -= OnLooped;
            Sprite.AnimationFinished -= OnLooped;
        }

        public override void _Process(double delta)
        {
            if (Sprite == null) return;
            if (_machine.Update(IsMoving, _loopCompleted)) Play(_machine.State);
        }

        private void OnLooped() => _loopCompleted = true;

        private void Play(CharacterAnimationState state)
        {
            _loopCompleted = false;
            var frames = Sprite.SpriteFrames;
            string name = state.ToString();
            if (frames == null || !frames.HasAnimation(name)) return;

            // Play() alone would carry on when re-entering the same animation (Dance → Dance); Unity restarts it.
            Sprite.Play(name);
            float offset = CycleOffset(frames, name);
            if (offset <= 0f)
            {
                Sprite.SetFrameAndProgress(0, 0f);
                return;
            }

            var durations = new float[frames.GetFrameCount(name)];
            for (int i = 0; i < durations.Length; i++) durations[i] = (float)frames.GetFrameDuration(name, i);
            var (frame, progress) = SpriteAnimationTiming.FrameAt(durations, offset);
            Sprite.SetFrameAndProgress(frame, progress);
        }

        private static float CycleOffset(SpriteFrames frames, string animation)
        {
            if (!frames.HasMeta("cycle_offsets")) return 0f;
            var offsets = frames.GetMeta("cycle_offsets").AsGodotDictionary();
            return offsets.TryGetValue(animation, out var value) ? (float)value.AsDouble() : 0f;
        }
    }
}
