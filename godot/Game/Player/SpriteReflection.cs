using Godot;

namespace G3MM4.Game.Player
{
    /// <summary>
    /// Keeps a mirrored floor reflection in step with the character: every frame it copies the frame and
    /// facing of the source sprite. Without it the reflection kept the first idle pose while she walked.
    /// </summary>
    [GlobalClass]
    public partial class SpriteReflection : Sprite2D
    {
        [Export] public AnimatedSprite2D Source { get; set; }

        public override void _Ready()
        {
            // Unity ran this in LateUpdate, after the Animator picked the frame.
            ProcessPriority = 100;
        }

        public override void _Process(double delta)
        {
            if (Source == null || !IsInstanceValid(Source) || Source.SpriteFrames == null) return;
            Texture = Source.SpriteFrames.GetFrameTexture(Source.Animation, Source.Frame);
            FlipH = Source.FlipH;
        }
    }
}
