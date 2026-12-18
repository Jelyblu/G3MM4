using G3MM4.Game.Inference;
using G3MM4.Game.Shared;
using G3MM4.Game.Shared.UI;
using G3MM4.Game.Speech;
using G3MM4.Game.Speech.Data;
using Godot;

namespace G3MM4.Game.Cases.UI
{
    /// <summary>
    /// Full-screen inspection card shown after a <see cref="CaseInterestObject2D"/>
    /// is scanned. Renders the object's preview, badge, inspection info, and
    /// streams a detective commentary from the LLM into the detective label.
    /// Streaming + typing audio delegated to <see cref="DetectiveNarratorRequest"/>
    /// and <see cref="TypingAudioLoop"/>. Lives on the card's CanvasLayer
    /// (res://Scenes/UI/CaseInterestInspectionUI.tscn).
    /// </summary>
    [GlobalClass]
    public partial class CaseInterestInspectionUI : CanvasLayer
    {
        [ExportGroup("Inference")]
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("View")]
        [Export] public Control Root { get; set; }
        [Export] public TextureRect PhotoImage { get; set; }
        /// <summary>Tinted with the state colour through SelfModulate.</summary>
        [Export] public CanvasItem BadgeImage { get; set; }
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label BadgeLabel { get; set; }
        [Export] public Label InfoLabel { get; set; }
        [Export] public Label DetectiveLabel { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public BaseButton CloseButton { get; set; }
        /// <summary>Shown in the comment box until Marius's first word arrives.</summary>
        [Export] public ThinkingIndicator MariusWaiting { get; set; }

        [ExportGroup("Speech")]
        /// <summary>G3MM4 reading her own scan: title, badge, info and status.</summary>
        [Export] public VoiceProfile ScanVoice { get; set; }
        /// <summary>Marius's voice: the comment is the only place he speaks English aloud, so it lives here and not on Marius.tres.</summary>
        [Export] public VoiceProfile DetectiveVoice { get; set; }

        [ExportGroup("Audio")]
        [Export] public AudioStreamPlayer TypingAudioSource { get; set; }
        [Export] public Vector2 TypingPitchRange { get; set; } = new Vector2(0.94f, 1.06f);

        [ExportGroup("State Colors")]
        [Export] public Color UsefulColor { get; set; } = new Color(0.35f, 1f, 0.52f, 1f);
        [Export] public Color TrashColor { get; set; } = new Color(0.85f, 0.86f, 0.88f, 1f);

        private DetectiveNarratorRequest _narrator;
        private TypingAudioLoop _typingAudio;

        public override void _EnterTree()
        {
            if (CloseButton != null) CloseButton.Pressed += Hide;
        }

        public override void _Ready()
        {
            RequiredWire.Check(this, MariusWaiting, nameof(MariusWaiting));
            TagVoices();
            EnsureHelpers();
            Hide();
        }

        // Leaving the tree only silences the typing: a reparent (exit + enter) keeps the narration
        // running, and only freeing cancels it.
        public override void _ExitTree()
        {
            _typingAudio?.Stop();
            if (CloseButton != null && IsInstanceValid(CloseButton)) CloseButton.Pressed -= Hide;
        }

        public override void _Notification(int what)
        {
            if (what == NotificationPredelete) _narrator?.Cancel();
        }

        public void Show(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            if (interestObject == null || !HasRequiredReferences()) return;

            Root.Visible = true;
            ApplyPreviewSprite(interestObject);
            ApplyLabels(interestObject, shardWasNew);

            EnsureHelpers();
            _narrator.RequestStreaming(InferenceEngineBase.Find(this, InferenceEngine),
                interestObject.BuildDetectivePrompt(shardWasNew));
        }

        /// <summary>
        /// Closes the card and cancels the narration. It hides <see cref="CanvasLayer.Hide"/>, which
        /// only toggles the layer: call it through a <see cref="CaseInterestInspectionUI"/> reference,
        /// since a call through <c>CanvasLayer</c> or <c>Node</c> runs the engine method and skips the cancel.
        /// </summary>
        public new void Hide()
        {
            _narrator?.Cancel();
            _typingAudio?.Stop();
            if (Root != null && IsInstanceValid(Root)) Root.Visible = false;
        }

        public void ShowDetectiveMessage(string title, string information, string detectiveComment, string status)
        {
            if (!HasRequiredReferences()) return;
            _narrator?.Cancel();
            _typingAudio?.Stop();
            Root.Visible = true;

            PhotoImage.Texture = null;
            PhotoImage.Visible = false;
            PhotoImage.SelfModulate = Colors.Transparent;

            TitleLabel.Text = string.IsNullOrWhiteSpace(title) ? "Case Update" : title;
            BadgeImage.SelfModulate = UsefulColor;
            BadgeLabel.Text = "READY";
            InfoLabel.Text = information ?? string.Empty;
            DetectiveLabel.Text = detectiveComment ?? string.Empty;
            StatusLabel.Text = status ?? string.Empty;
        }

        private void EnsureHelpers()
        {
            _typingAudio ??= new TypingAudioLoop(TypingAudioSource, TypingPitchRange);
            _narrator ??= new DetectiveNarratorRequest(DetectiveLabel, _typingAudio, MariusWaiting);
        }

        private void ApplyPreviewSprite(CaseInterestObject2D interestObject)
        {
            Texture2D sprite = interestObject.PreviewSprite;
            PhotoImage.Texture = sprite;
            PhotoImage.Visible = sprite != null;
            PhotoImage.SelfModulate = sprite != null ? interestObject.PreviewColor : Colors.Transparent;
            PhotoImage.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        }

        private void ApplyLabels(CaseInterestObject2D interestObject, bool shardWasNew)
        {
            bool useful = interestObject.IsUseful;
            Color stateColor = useful ? UsefulColor : TrashColor;

            TitleLabel.Text = interestObject.DisplayName;
            BadgeImage.SelfModulate = stateColor;
            BadgeLabel.Text = useful ? "RELEVANT" : "IRRELEVANT";
            InfoLabel.Text = interestObject.BuildInspectionInfo();
            DetectiveLabel.Text = string.Empty;
            StatusLabel.Text = shardWasNew
                ? "Shard added to inventory"
                : useful ? "Shard already registered" : "No language shard";
        }

        // The «Escuchar» buttons the decoder's binder adds to these labels read the tag.
        private void TagVoices()
        {
            if (RequiredWire.Check(this, ScanVoice, nameof(ScanVoice)))
                foreach (var label in new[] { TitleLabel, BadgeLabel, InfoLabel, StatusLabel })
                    SpeakerVoice.Set(label, ScanVoice);
            if (RequiredWire.Check(this, DetectiveVoice, nameof(DetectiveVoice)))
                SpeakerVoice.Set(DetectiveLabel, DetectiveVoice);
        }

        private bool HasRequiredReferences()
        {
            if (Root != null && PhotoImage != null && BadgeImage != null
                && TitleLabel != null && BadgeLabel != null && InfoLabel != null
                && DetectiveLabel != null && StatusLabel != null && CloseButton != null)
                return true;

            GD.PushError(
                "[CaseInterestInspectionUI] Scene UI references are missing. " +
                "Use res://Scenes/UI/CaseInterestInspectionUI.tscn or wire the exported properties.");
            return false;
        }
    }
}
