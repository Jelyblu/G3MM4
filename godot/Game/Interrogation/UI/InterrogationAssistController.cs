using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Game.Prompts;
using G3MM4.Game.Shared;
using G3MM4.Game.Shared.UI;
using G3MM4.Inference;
using G3MM4.Interrogation;
using G3MM4.Game.Inference;
using Godot;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>
    /// Applies the Lobby difficulty to an interrogation: Easy shows three
    /// model-written lines to pick from, Medium a clickable word bank, Hard
    /// leaves free typing untouched. Sits in the interrogation UI and
    /// listens to <see cref="InterrogationGameUI"/> turn events. Unity's
    /// OnEnable/OnDisable followed the Canvas being shown or hidden; here
    /// that is this node becoming visible in the tree.
    /// </summary>
    [GlobalClass]
    public partial class InterrogationAssistController : Control
    {
        [Export] public InterrogationGameUI Interrogation { get; set; }
        /// <summary>Used when the scene is played without coming from the Lobby.</summary>
        [Export] public InterrogationDifficulty DifficultyWhenNoLobby { get; set; } = InterrogationDifficulty.Hard;

        [ExportGroup("Easy: phrase options")]
        [Export] public Control PhrasesPanel { get; set; }
        [Export] public Godot.Collections.Array<BaseButton> PhraseButtons { get; set; } = new();

        [ExportGroup("Medium: word bank")]
        [Export] public Control WordBankPanel { get; set; }
        [Export] public Container WordBankContainer { get; set; }
        [Export] public PackedScene WordTileScene { get; set; }
        [Export] public BaseButton DeleteWordButton { get; set; }
        [Export(PropertyHint.Range, "4,20")] public int ModelWordCount { get; set; } = 10;
        /// <summary>Words always in the bank, so any question can be built.</summary>
        [Export] public string[] AlwaysIncludedWords { get; set; } = { "I", "you", "the", "did", "what", "where", "who", "?" };

        [ExportGroup("Shared")]
        [Export] public Label AssistStatusLabel { get; set; }
        /// <summary>Shown in the panel, in place of the options, while the model writes them.</summary>
        [Export] public ThinkingIndicator AssistWaiting { get; set; }
        /// <summary>Panel background; hidden in Hard so the room looks as it always did.</summary>
        [Export] public CanvasItem PanelBackground { get; set; }
        /// <summary>Chat scroll area; its bottom edge moves down in Hard to use the freed space.</summary>
        [Export] public Control ChatArea { get; set; }
        [Export] public float ChatBottomWithAssist { get; set; } = 340f;
        [Export] public float ChatBottomWithoutAssist { get; set; } = 190f;
        [Export] public PromptAsset PhrasesPromptOverride { get; set; }
        [Export] public PromptAsset WordBankPromptOverride { get; set; }
        [ExportGroup("Texts")]
        [Export] public string WaitingStatus { get; set; } = "// AYUDA";
        [Export] public string EasyReadyStatus { get; set; } = "// Elige qué decir. Solo una opción es buena.";
        [Export] public string MediumReadyStatus { get; set; } = "// Toca palabras para armar tu frase.";
        [Export] public string FailedStatus { get; set; } = "// No pude generar ayuda. Escribe tu frase o vuelve a intentarlo.";

        private InterrogationDifficulty _difficulty;
        private CancellationTokenSource _cts;
        private bool _pending;
        private bool _enabled;
        private readonly List<Action> _phraseHandlers = new List<Action>();

        public InterrogationDifficulty Difficulty => _difficulty;

        public override void _EnterTree()
        {
            RequiredWire.Check(this, AssistWaiting, nameof(AssistWaiting));
            if (RequiredWire.Check(this, Interrogation, nameof(Interrogation)))
            {
                Interrogation.EncounterStarted += RequestAssist;
                Interrogation.TurnFinished += RequestAssist;
            }
            if (DeleteWordButton != null) DeleteWordButton.Pressed += DeleteLastWord;
            _phraseHandlers.Clear();
            for (int i = 0; i < PhraseButtons.Count; i++)
            {
                Action handler = MakePhraseHandler(i);
                _phraseHandlers.Add(handler);
                if (PhraseButtons[i] != null) PhraseButtons[i].Pressed += handler;
            }
            VisibilityChanged += SyncEnabled;
            // _ExitTree disabled the assist; Unity's reparenting never ran OnDisable, so a visible
            // panel comes back enabled. On the first entry _Ready does this.
            if (IsNodeReady()) SyncEnabled();
        }

        public override void _ExitTree()
        {
            VisibilityChanged -= SyncEnabled;
            if (Interrogation != null && IsInstanceValid(Interrogation))
            {
                Interrogation.EncounterStarted -= RequestAssist;
                Interrogation.TurnFinished -= RequestAssist;
            }
            if (DeleteWordButton != null) DeleteWordButton.Pressed -= DeleteLastWord;
            for (int i = 0; i < PhraseButtons.Count && i < _phraseHandlers.Count; i++)
                if (PhraseButtons[i] != null) PhraseButtons[i].Pressed -= _phraseHandlers[i];
            _phraseHandlers.Clear();
            Disable();
        }

        public override void _Ready() => SyncEnabled();

        private void SyncEnabled()
        {
            bool shown = IsVisibleInTree();
            if (shown == _enabled) return;
            if (!shown) { Disable(); return; }
            _enabled = true;
            if (Interrogation == null) return;
            ApplyMode();
            RequestAssist();
        }

        private void Disable()
        {
            _enabled = false;
            _cts?.Cancel();
            _pending = false;
            SetWaiting(false);
        }

        private void ApplyMode()
        {
            _difficulty = InterrogationDifficultySession.Resolve(DifficultyWhenNoLobby);
            if (PhrasesPanel != null) PhrasesPanel.Visible = _difficulty == InterrogationDifficulty.Easy;
            if (WordBankPanel != null) WordBankPanel.Visible = _difficulty == InterrogationDifficulty.Medium;
            bool assisted = _difficulty != InterrogationDifficulty.Hard;
            if (AssistStatusLabel != null) AssistStatusLabel.Visible = assisted;
            if (PanelBackground != null) PanelBackground.Visible = assisted;
            // Unity's offsetMin.y counts up from the bottom anchor; Godot's offset_bottom counts down.
            if (ChatArea != null) ChatArea.OffsetBottom = -(assisted ? ChatBottomWithAssist : ChatBottomWithoutAssist);
            Interrogation.InputReadOnly = _difficulty != InterrogationDifficulty.Hard;
        }

        // Several events can fire in one frame (encounter start + enable), so coalesce them.
        private void RequestAssist()
        {
            if (_difficulty == InterrogationDifficulty.Hard || !_enabled || !IsVisibleInTree()) return;
            if (_pending) return;
            _pending = true;
            ShowWaitingForHelp();
            RequestWhenEngineFree();
        }

        private async void RequestWhenEngineFree()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (!IsInstanceValid(this) || !_pending) return;
            var engine = Interrogation.Engine;
            ulong deadline = Time.GetTicksMsec() + 30000;
            // The model loading (on the phone, at game start) has no deadline: the indicator says so.
            while (engine != null && (ModelWait.ShouldWait(this, engine)
                   || (engine.IsGenerating || Interrogation.IsGenerating) && Time.GetTicksMsec() < deadline))
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!IsInstanceValid(this) || !_pending) return;
            }
            _pending = false;
            if (engine == null || Interrogation.HasFailedResult) { SetWaiting(false); SetStatus(""); return; }
            Fetch(engine);
        }
    }
}
