using System;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference
{
    /// <summary>
    /// Diagnostic lines of the on-device LLM (backend, model path and size, load time, first token,
    /// tokens/s, failures). Printed with the <c>[G3MM4 LLM]</c> tag, so they land in logcat
    /// (<c>adb logcat -s godot</c>) and in Godot's log file (user://logs/godot.log), and kept in
    /// <see cref="Book"/> for the report the player can share. Real diagnostics, not dev logging:
    /// without them a phone with no cable tells us nothing.
    /// </summary>
    public static class LlmLog
    {
        public const string Tag = "[G3MM4 LLM]";

        public static readonly LlmLogBook Book = new LlmLogBook(240);

        /// <summary>Callable from any thread: GD.Print is thread-safe.</summary>
        public static void Info(string message)
        {
            string line = $"{DateTime.Now:HH:mm:ss.f} {message}";
            Book.Add(line);
            GD.Print($"{Tag} {message}");
        }
    }
}
