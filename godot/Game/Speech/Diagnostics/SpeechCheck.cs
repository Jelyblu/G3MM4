using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Interrogation;
using G3MM4.Game.Interrogation.UI;
using G3MM4.Game.Speech.Data;
using G3MM4.Game.Speech.UI;
using G3MM4.Game.Translation.UI;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech.Diagnostics
{
    /// <summary>
    /// Headless check (Scenes/Test/SpeechCheck.tscn) of the «Escuchar» buttons over a silent
    /// <see cref="ScriptedTextToSpeech"/>: the binder puts them on English text and not on
    /// player_language UI, a tap speaks the cleaned text, a second tap stops it, a tap on another
    /// text replaces it, the end of the line resets the button, hiding the panel silences it, the decoder's signal button stays
    /// hidden without an English signal, and with no English voice no button shows or is added.
    /// Speakers: the NPC's line uses its profile's voice, G3MM4's own line hers (her preferred ids are
    /// missing here, so the default voice with her pitch), untagged text the default voice.
    /// Then the same lines through Flite (SpeechCheck.Flite.cs).
    /// User args: --quit-when-done, --shots-dir=/abs (windowed runs only), --pcm-dir=/abs.
    /// </summary>
    public partial class SpeechCheck : Node
    {
        private const string Tag = "[SpeechCheck]";
        private const string NpcLine = "Well, detective... I was home all night. Ask the night porter.";
        private const string PlayerLine = "Where were you when the lights went out?";

        [Export] public ChatBubble NpcBubble { get; set; }
        [Export] public ChatBubble PlayerBubble { get; set; }
        /// <summary>The shipped data: the NPC speaks with its profile's voice, G3MM4 with hers.</summary>
        [Export] public NPCProfile Npc { get; set; }
        [Export] public VoiceProfile G3mm4Voice { get; set; }
        /// <summary>A real InterrogationChatView over these: G3MM4's Spanish system line vs her English grammar note.</summary>
        [Export] public PackedScene ChatBubbleScene { get; set; }
        [Export] public Container ChatContent { get; set; }
        [Export] public RichTextLabel Sign { get; set; }
        [Export] public Label SpanishLine { get; set; }
        [Export] public Control World { get; set; }
        [Export] public TranslationGameUI Decoder { get; set; }

        private bool _ok = true;
        private string _npcVoiceId;
        private readonly ScriptedTextToSpeech _tts = new();
        private SpeechService _speech;

        public override async void _Ready()
        {
            GetWindow().Size = new Vector2I(1920, 1080);
            try { await Run(); }
            catch (Exception ex) { GD.PrintErr($"{Tag} {ex}"); _ok = false; }
            GD.Print(_ok ? $"{Tag} OK" : $"{Tag} FAILED");
            if (!OS.GetCmdlineUserArgs().Contains("--quit-when-done")) return;
            await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
            if (IsInstanceValid(this)) GetTree().Quit(_ok ? 0 : 1);
        }

        private async Task Run()
        {
            _speech = SpeechService.Resolve(this);
            if (!Check(_speech != null, "the SpeechService autoload is there")) return;
            var npcVoice = Npc?.Voice;
            if (!Check(npcVoice != null && G3mm4Voice != null && npcVoice != G3mm4Voice, "the NPC and G3MM4 have their own voices")) return;
            _tts.Voices.Add(new SpeechVoice("es", "Spanish", "es_ES"));
            _tts.Voices.Add(new SpeechVoice("gb", "English", "en_GB"));
            // The NPC's first preferred id, read from the data so retuning it keeps the check; generic
            // "en" so the default pick stays "gb".
            _npcVoiceId = npcVoice.ToStyle().PreferredVoiceIds.FirstOrDefault() ?? "gb";
            if (_npcVoiceId != "gb") _tts.Voices.Add(new SpeechVoice(_npcVoiceId, "English (NPC)", "en"));
            _speech.UseForDiagnostics(_tts);
            Check(_speech.IsAvailable, "an English voice makes speech available");
            NpcBubble.Setup(ChatBubble.Role.Npc, NpcLine, npcVoice);
            PlayerBubble.Setup(ChatBubble.Role.Player, PlayerLine, G3mm4Voice);
            await Seconds(1.2);

            var npc = SpeakOn(NpcBubble.Label);
            var sign = SpeakOn(Sign);
            Check(npc != null && sign != null, "English world text gets «Escuchar»");
            Check(NpcBubble.Label.HasNode(TranslatableTextButton.ButtonName), "…next to «Traducir»");
            Check(SpeakOn(SpanishLine) == null && !SpanishLine.HasNode(TranslatableTextButton.ButtonName), "player_language UI gets neither");
            if (npc == null || sign == null) return;

            Check(!npc.Visible, "the button waits for the pointer, like «Traducir»");
            Hover(NpcBubble.Label);
            Check(npc.Visible && npc.Caption.Text == npc.ListenText, "hovering the line shows «Escuchar»");

            Tap(npc);
            var last = _tts.Spoken.LastOrDefault();
            Check(last.Text == NpcLine && last.Voice == _npcVoiceId && Mathf.IsEqualApprox(last.Pitch, npcVoice.ToStyle().Pitch)
                && Mathf.IsEqualApprox(last.Rate, _speech.Rate * npcVoice.RateScale),
                $"a tap speaks the NPC's line in its voice ({last.Text}|{last.Voice}|{last.Pitch}|{last.Rate})");
            Check(npc.Caption.Text == npc.StopText, "while it speaks the button reads «Detener»");

            Tap(npc);
            Check(_tts.StopCount == 1 && !_speech.IsSpeaking && npc.Caption.Text == npc.ListenText, "a second tap stops it");

            Tap(npc);
            Hover(Sign);
            Tap(sign);
            last = _tts.Spoken.Last();
            Check(last.Text == "NO ENTRY beyond this point." && last.Voice == "gb" && Mathf.IsEqualApprox(last.Pitch, 1f)
                && Mathf.IsEqualApprox(last.Rate, _speech.Rate), $"the sign is read without markup in the default voice ({last.Text}|{last.Voice})");
            Check(_tts.Spoken.Count == 3 && sign.Caption.Text == sign.StopText && npc.Caption.Text == npc.ListenText,
                "a tap on another text replaces the line");
            await Shot("speech_buttons.png");

            _tts.Finish();
            Check(!_speech.IsSpeaking && sign.Caption.Text == sign.ListenText, "the end of the line resets the button");

            await CheckPlayerVoice(npcVoice);
            await CheckGrammarLines();

            Tap(npc);
            int stops = _tts.StopCount;
            NpcBubble.Visible = false;
            Check(!_speech.IsSpeaking && _tts.StopCount == stops + 1, "hiding the panel around the line silences it");
            NpcBubble.Visible = true;

            var signal = Decoder.SourceSpeakButton;
            Check(signal != null && !signal.Allowed && !signal.Visible, "the decoder's signal button stays hidden with no English signal");

            _tts.Voices.RemoveAll(v => EnglishVoicePicker.IsEnglish(v.Language));
            _speech.Refresh();
            Hover(NpcBubble.Label);
            Check(!_speech.IsAvailable && !npc.Visible, "with no English voice the button hides");
            var late = new Label { Text = "A late line in English, after the voice went away." };
            World.AddChild(late);
            await Seconds(1.2);
            Check(late.HasNode(TranslatableTextButton.ButtonName) && SpeakOn(late) == null, "…and new English text gets only «Traducir»");
            await CheckFlite();
        }

        private async Task CheckPlayerVoice(VoiceProfile npcVoice)
        {
            await Seconds(0.7);
            var player = SpeakOn(PlayerBubble.Label);
            if (!Check(player != null, "G3MM4's own line gets «Escuchar»")) return;
            Hover(PlayerBubble.Label);
            Tap(player);
            var line = _tts.Spoken.Last();
            // Her ids are not on the fake speaker unless she shares the NPC's first one: then the fallback is moot.
            string expected = G3mm4Voice.ToStyle().PreferredVoiceIds.Contains(_npcVoiceId) ? _npcVoiceId : "gb";
            Check(line.Text == PlayerLine && line.Voice == expected && Mathf.IsEqualApprox(line.Pitch, G3mm4Voice.ToStyle().Pitch)
                && Mathf.IsEqualApprox(line.Rate, _speech.Rate * G3mm4Voice.RateScale),
                $"G3MM4's line: a missing preferred voice falls back to the default one, with her pitch ({line.Voice}|{line.Pitch}|{line.Rate})");
            Check(line.Voice != _npcVoiceId || !Mathf.IsEqualApprox(line.Pitch, npcVoice.ToStyle().Pitch),
                "…and she does not sound like the NPC (another voice or pitch)");
            _tts.Finish();
        }

        private async Task CheckGrammarLines()
        {
            var view = new InterrogationChatView(ChatBubbleScene, ChatContent, null, null) { VoiceOf = _ => G3mm4Voice };
            var spanish = view.Add(ChatBubble.Role.Grammar, "-- MÓDULOS ACTIVOS -- SERVICE, CLEAN", playerLanguage: true);
            var english = view.Add(ChatBubble.Role.Grammar, "Use 'could you' instead of 'can you me'.");
            await Seconds(1.2);
            Check(SpeakerVoice.Of(spanish.Label) == null && SpeakOn(spanish.Label) == null
                && !spanish.Label.HasNode(TranslatableTextButton.ButtonName), "G3MM4's Spanish system line gets no voice, «Escuchar» or «Traducir»");
            Check(SpeakerVoice.Of(english.Label) == G3mm4Voice && SpeakOn(english.Label) != null,
                "her English grammar note gets «Escuchar» in her voice");
            view.Clear();
        }

        private static SpeakTextButton SpeakOn(Control label) => label.GetNodeOrNull<SpeakTextButton>(SpeakTextButton.ButtonName);

        private static void Hover(Control label) => label.EmitSignal(Control.SignalName.MouseEntered);

        private static void Tap(SpeakTextButton button) => button.EmitSignal(BaseButton.SignalName.Pressed);

        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok" : "FAIL")}: {what}");
            _ok &= condition;
            return condition;
        }

        private async Task Seconds(double s)
        {
            await ToSignal(GetTree().CreateTimer(s), SceneTreeTimer.SignalName.Timeout);
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null || DisplayServer.GetName() == "headless") return;
            for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }
    }
}
