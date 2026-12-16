using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>Label helpers and Unity's named colours (Godot's differ: Unity yellow is not pure yellow).</summary>
    public static class TranslationLabels
    {
        public static readonly Color Yellow = new(1f, 0.92156863f, 0.015686275f);
        public static readonly Color Cyan = new(0f, 1f, 1f);
        public static readonly Color Red = new(1f, 0f, 0f);
        public static readonly Color Green = new(0f, 1f, 0f);
        public static readonly Color Gray = new(0.5f, 0.5f, 0.5f);

        public static void Set(Label label, string text, Color color)
        {
            if (label == null || !GodotObject.IsInstanceValid(label)) return;
            label.Text = text;
            label.AddThemeColorOverride("font_color", color);
        }

        /// <summary>The key bound to an input action, for prompts like "Press T to begin".</summary>
        public static string KeyName(StringName action)
        {
            if (action == null || !InputMap.HasAction(action)) return action?.ToString() ?? "";
            foreach (InputEvent e in InputMap.ActionGetEvents(action))
            {
                if (e is InputEventKey key)
                {
                    Key code = key.Keycode != Key.None ? key.Keycode : key.PhysicalKeycode;
                    return OS.GetKeycodeString(code);
                }
            }
            return action.ToString();
        }
    }
}
