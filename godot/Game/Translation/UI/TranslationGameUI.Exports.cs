using G3MM4.Game.Inference;
using G3MM4.Game.Prompts;
using G3MM4.Game.Shared.UI;
using G3MM4.Game.Speech.UI;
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
        /// <summary>«Escuchar» on the signal: allowed only while it shows an English source (EN→ES).</summary>
        [Export] public SpeakTextButton SourceSpeakButton { get; set; }
        /// <summary>Caption over the source: an intercepted signal, or the player's own sentence on HACK.</summary>
        [Export] public Label SourceCaption { get; set; }
        /// <summary>Shrinks the board for long signals; refitted on every new puzzle.</summary>
        [Export] public DecoderLayoutFrame LayoutFrame { get; set; }
        [Export] public Label StatusLabel { get; set; }
        [Export] public Label ResultLabel { get; set; }
        [Export] public Label SolutionLabel { get; set; }
        /// <summary>Under the answer: how to move tiles at the start, then the hint after a wrong DESCIFRAR.</summary>
        [Export] public Label HintLabel { get; set; }
        [Export] public WordDropZone BankZone { get; set; }
        /// <summary>Holds one <see cref="WordSlot"/> per answer word, instanced from <see cref="WordSlotScene"/>.</summary>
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

        [ExportGroup("Attempts")]
        /// <summary>Wrong DESCIFRAR presses per round; each but the last gives a hint, the last ends the round.</summary>
        [Export(PropertyHint.Range, "1,10,1")] public int MaxWrongAttempts { get; set; } = 4;
        /// <summary>From this wrong attempt on, the hint also puts one right word in place.</summary>
        [Export(PropertyHint.Range, "1,10,1")] public int RevealFromWrongAttempt { get; set; } = 2;

        [ExportGroup("Prefilled Words")]
        /// <summary>Share of the answer slots already filled and locked when a round starts; one slot always stays empty.</summary>
        [Export(PropertyHint.Range, "0,1,0.05")] public float PrefillEasy { get; set; } = 0.75f;
        [Export(PropertyHint.Range, "0,1,0.05")] public float PrefillMedium { get; set; } = 0.5f;
        [Export(PropertyHint.Range, "0,1,0.05")] public float PrefillHard { get; set; } = 0.25f;

        [ExportGroup("Tracer Mechanic")]
        [Export] public ProgressBar TracerBar { get; set; }
        [Export] public Color TimerSafeColor { get; set; } = new(0f, 1f, 1f);
        [Export] public Color TimerDangerColor { get; set; } = new(1f, 0f, 0f);

        [ExportSubgroup("Time per signal (see TranslationTimeBudget)")]
        [Export] public float TimeBaseSeconds { get; set; } = 15f;
        [Export] public float TimePerWord { get; set; } = 6f;
        [Export] public float TimePerLongWord { get; set; } = 2f;
        [Export] public int LongWordLetters { get; set; } = 8;
        [Export] public float TimePerDistractor { get; set; } = 2f;
        [Export] public float ReadingTimePerChar { get; set; } = 0.1f;
        [Export] public float EasyTimeMultiplier { get; set; } = 1.3f;
        [Export] public float MediumTimeMultiplier { get; set; } = 1f;
        [Export] public float HardTimeMultiplier { get; set; } = 0.8f;
        [Export] public float MinTimeSeconds { get; set; } = 45f;
        [Export] public float MaxTimeSeconds { get; set; } = 600f;

        private TranslationTimeBudget TimeBudget() => new()
        {
            BaseSeconds = TimeBaseSeconds,
            SecondsPerWord = TimePerWord,
            SecondsPerLongWord = TimePerLongWord,
            LongWordLetters = LongWordLetters,
            SecondsPerDistractor = TimePerDistractor,
            ReadingSecondsPerChar = ReadingTimePerChar,
            EasyMultiplier = EasyTimeMultiplier,
            MediumMultiplier = MediumTimeMultiplier,
            HardMultiplier = HardTimeMultiplier,
            MinSeconds = MinTimeSeconds,
            MaxSeconds = MaxTimeSeconds,
        };
    }
}
