using G3MM4.Game.Inference;
using G3MM4.Game.Prompts;
using G3MM4.Game.Shared.UI;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>Inspector fields of the decoder, kept apart from its puzzle flow.</summary>
    public partial class TranslationGameUI
    {
        [ExportGroup("Generation Settings")]
        [Export] public TranslationTopicTag Topic { get; set; } = TranslationTopicTag.Corporate;
        [Export] public TranslationDifficulty Difficulty { get; set; } = TranslationDifficulty.Medium;
        [Export] public InferenceEngineBase InferenceEngine { get; set; }

        [ExportGroup("Prompt Overrides (optional)")]
        /// <summary>Placeholders: {Topic}, {Difficulty}, {WordTarget}, {DistractorCount}, {RetryReminder}.</summary>
        [Export] public PromptAsset FreeGenerationPromptOverride { get; set; }
        /// <summary>Placeholders: {SourceText}, {Topic}, {Difficulty}, {DistractorCount}, {RetryReminder}.</summary>
        [Export] public PromptAsset FromSourcePromptOverride { get; set; }

        [ExportGroup("Controls")]
        [Export] public StringName NewPuzzleAction { get; set; } = "translation_new_puzzle";
        [Export] public StringName CloseAction { get; set; } = "ui_cancel";
        [Export] public bool HideCanvasOnReady { get; set; }

        [ExportGroup("UI References")]
        [Export] public Label TitleLabel { get; set; }
        [Export] public Label SourceLabel { get; set; }
        /// <summary>Caption over the source: an intercepted signal, or the player's own sentence on HACK.</summary>
        [Export] public Label SourceCaption { get; set; }
        /// <summary>Shrinks the board for long signals; refitted on every new puzzle.</summary>
        [Export] public DecoderLayoutFrame LayoutFrame { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Label ResultLabel { get; set; }
        [Export] public Label SolutionLabel { get; set; }
        [Export] public WordDropZone AnswerZone { get; set; }
        [Export] public WordDropZone BankZone { get; set; }
        [Export] public Control AnswerSlotsZone { get; set; }
        [Export] public Button CheckBtn { get; set; }
        [Export] public Button NewBtn { get; set; }
        /// <summary>Header close: clickable in every state, the result card included.</summary>
        [Export] public Button CloseBtn { get; set; }
        [Export] public Button RetryBtn { get; set; }
        [Export] public Button ResultNewBtn { get; set; }
        [Export] public Button ResultCloseBtn { get; set; }
        [Export] public Control ResultPanel { get; set; }

        [ExportGroup("Waiting")]
        /// <summary>The in-world line shown in the signal box while the model builds the puzzle (or waits for a busy engine).</summary>
        [Export] public ThinkingIndicator SignalWaiting { get; set; }
        /// <summary>The empty board, dimmed while waiting so the eye goes to the signal box.</summary>
        [Export] public Godot.Collections.Array<Control> WaitingDimmed { get; set; } = new();
        [Export(PropertyHint.Range, "0,1,0.05")] public float WaitingDimAlpha { get; set; } = 0.3f;

        [ExportGroup("Scenes")]
        [Export] public PackedScene WordTileScene { get; set; }
        [Export] public PackedScene WordSlotScene { get; set; }

        [ExportGroup("Tracer Mechanic")]
        [Export] public ProgressBar TracerBar { get; set; }
        [Export] public float BaseTimeLimit { get; set; } = 30f;
        [Export] public Color TimerSafeColor { get; set; } = new(0f, 1f, 1f);
        [Export] public Color TimerDangerColor { get; set; } = new(1f, 0f, 0f);
    }
}
