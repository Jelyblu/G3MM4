using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Speech;
using G3MM4.Game.Speech.UI;
using G3MM4.Game.Translation.UI;
using Godot;

namespace G3MM4.Game.Cases.Diagnostics
{
    public partial class Case01FlowTestDriver
    {
        // The real chat, not hand-made bubbles: G3MM4's lines carry her voice, the NPC's its profile's,
        // and her Spanish system lines (active modules) get neither «Traducir» nor «Escuchar» (speech.md).
        private async Task CheckBubbleVoices(InterrogationGameUI ui, string who)
        {
            await ToSignal(GetTree().CreateTimer(0.8), SceneTreeTimer.SignalName.Timeout);
            var bubbles = (ui.ChatBubbles ?? new List<ChatBubble>()).Where(IsInstanceValid).ToList();
            var spanish = bubbles.Where(b => b.IsInGroup(TranslatableTextBinder.PlayerLanguageGroup)).ToList();
            var english = bubbles.Except(spanish).ToList();
            var npcVoice = ui.NpcProfile?.Voice;

            Check(ui.PlayerVoice != null && npcVoice != null && npcVoice != ui.PlayerVoice,
                  $"{who} and G3MM4 have their own voices");
            Check(english.Any(b => b.CurrentRole == ChatBubble.Role.Player) && english.Any(b => b.CurrentRole == ChatBubble.Role.Npc),
                  $"the {who} chat has a YOU and an NPC bubble ({bubbles.Count} bubbles)");
            Check(english.All(b => SpeakerVoice.Of(b.Label) == (b.CurrentRole == ChatBubble.Role.Npc ? npcVoice : ui.PlayerVoice)),
                  $"YOU and GRAMMAR bubbles speak with G3MM4's voice, NPC bubbles with {who}'s");
            Check(spanish.All(b => SpeakerVoice.Of(b.Label) == null && !b.Label.HasNode(SpeakTextButton.ButtonName)
                      && !b.Label.HasNode(TranslatableTextButton.ButtonName)),
                  $"G3MM4's Spanish system lines get no voice and no buttons ({spanish.Count})");
        }
    }
}
