using G3MM4.Game.Speech.Data;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// Marks who says a label's text, so its «Escuchar» button reads it in that speaker's voice.
    /// Stored as metadata on the label because the TranslatableTextBinder adds the buttons to
    /// labels it finds anywhere; the code that fills the label (a chat bubble, the inspection card)
    /// knows the speaker and tags it. An untagged label speaks with the default voice.
    /// </summary>
    public static class SpeakerVoice
    {
        public const string MetaKey = "speaker_voice";

        /// <summary>Tags <paramref name="label"/>; null removes the tag.</summary>
        public static void Set(Control label, VoiceProfile voice)
        {
            if (label == null || !GodotObject.IsInstanceValid(label)) return;
            if (voice != null) label.SetMeta(MetaKey, voice);
            else if (label.HasMeta(MetaKey)) label.RemoveMeta(MetaKey);
        }

        /// <summary>The voice tagged on <paramref name="label"/>, or null.</summary>
        public static VoiceProfile Of(Control label) =>
            label != null && GodotObject.IsInstanceValid(label) && label.HasMeta(MetaKey)
                ? label.GetMeta(MetaKey).As<VoiceProfile>()
                : null;
    }
}
