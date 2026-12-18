using System;
using System.Collections.Generic;

namespace G3MM4.Speech
{
    /// <summary>
    /// Chooses the voice for one speaker: the first of its preferred ids that this device has as
    /// an English voice, else the voice <see cref="EnglishVoicePicker"/> picks for everyone. So a
    /// speaker always gets a voice when any English voice exists.
    /// </summary>
    public static class VoiceStylePicker
    {
        /// <summary>The voice id for <paramref name="style"/>, or null when no voice is English.</summary>
        public static string Pick(IReadOnlyList<SpeechVoice> voices, SpeechVoiceStyle style,
            string preferredLocale = EnglishVoicePicker.DefaultLocale) =>
            PickFrom(voices, (style ?? SpeechVoiceStyle.Default).PreferredVoiceIds, preferredLocale);

        /// <summary>The first of <paramref name="preferredIds"/> that is an English voice here, else the default English voice.</summary>
        public static string PickFrom(IReadOnlyList<SpeechVoice> voices, IReadOnlyList<string> preferredIds,
            string preferredLocale = EnglishVoicePicker.DefaultLocale)
        {
            if (voices == null) return null;
            foreach (string wanted in preferredIds ?? Array.Empty<string>())
            {
                foreach (var voice in voices)
                {
                    // A preferred id that is not English would read English with the wrong sounds.
                    if (string.Equals(voice.Id, wanted, StringComparison.OrdinalIgnoreCase)
                        && EnglishVoicePicker.IsEnglish(voice.Language))
                        return voice.Id;
                }
            }
            return EnglishVoicePicker.Pick(voices, preferredLocale);
        }
    }
}
