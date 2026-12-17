using System;
using System.Collections.Generic;
using System.Threading;
using G3MM4.Inference;
using G3MM4.Interrogation;
using Godot;
using G3MM4.Game.Shared;
using G3MM4.Game.Shared.UI;

namespace G3MM4.Game.Interrogation.UI
{
    /// <summary>Asks the model for the help and shows it.</summary>
    public partial class InterrogationAssistController
    {
        private async void Fetch(IInferenceEngine engine)
        {
            _cts?.Cancel();
            var cts = _cts = new CancellationTokenSource();
            var ct = cts.Token;
            var requester = new InterrogationAssistRequester(engine, 2, PhrasesPromptOverride, WordBankPromptOverride);
            string bio = Interrogation.NpcProfile != null ? Interrogation.NpcProfile.ShortBio : "";
            var history = new List<string>(Interrogation.ConversationHistory);
            SetPhrasesInteractable(false);
            ShowWaitingForHelp();
            try
            {
                if (_difficulty == InterrogationDifficulty.Easy)
                {
                    var phrases = await requester.RequestPhrasesAsync(Interrogation.NpcDisplayName, bio, history, ct);
                    if (!IsInstanceValid(this) || _cts != cts) return;
                    SetWaiting(false);
                    ShowPhrases(phrases);
                }
                else
                {
                    var words = await requester.RequestWordsAsync(Interrogation.NpcDisplayName, bio, history, ModelWordCount, ct);
                    if (!IsInstanceValid(this) || _cts != cts) return;
                    SetWaiting(false);
                    ShowWords(words);
                }
                if (!ct.IsCancellationRequested)
                    SetStatus(_difficulty == InterrogationDifficulty.Easy ? EasyReadyStatus : MediumReadyStatus);
            }
            catch (OperationCanceledException)
            {
                // Only this request's own cancel hides the line: a newer request may already own it.
                if (IsInstanceValid(this) && _cts == cts) SetWaiting(false);
            }
            catch (Exception ex)
            {
                if (!IsInstanceValid(this)) return;
                SetWaiting(false);
                GD.PushWarning($"[InterrogationAssistController] Assist request failed: {ex.Message}");
                SetStatus(FailedStatus);
                if (Interrogation != null && IsInstanceValid(Interrogation)) Interrogation.InputReadOnly = false;
            }
        }

        private void ShowPhrases(List<InterrogationPhraseOption> options)
        {
            for (int i = options.Count - 1; i > 0; i--)
            {
                int j = Random.Shared.Next(0, i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            for (int i = 0; i < PhraseButtons.Count; i++)
            {
                var button = PhraseButtons[i];
                if (button == null) continue;
                bool has = i < options.Count;
                button.Visible = has;
                var label = LabelOf(button);
                if (label != null) label.Text = has ? options[i].Text : "";
            }
            SetPhrasesInteractable(true);
        }

        private void ShowWords(List<string> modelWords)
        {
            if (WordBankContainer == null || WordTileScene == null) return;
            foreach (Node child in NodeChildren.Of(WordBankContainer))
            {
                WordBankContainer.RemoveChild(child);
                child.QueueFree();
            }
            var words = new List<string>(modelWords);
            foreach (var w in AlwaysIncludedWords)
                if (!string.IsNullOrWhiteSpace(w) && !words.Exists(x => string.Equals(x, w, StringComparison.OrdinalIgnoreCase)))
                    words.Add(w);
            foreach (var word in words)
            {
                var tile = WordTileScene.Instantiate<HelpTokenTile>();
                WordBankContainer.AddChild(tile);
                tile.Visible = true;
                tile.Setup(word, "");
                tile.OnTokenClicked += AppendWord;
            }
        }

        private Action MakePhraseHandler(int index) => () =>
        {
            var button = index < PhraseButtons.Count ? PhraseButtons[index] : null;
            var label = button != null ? LabelOf(button) : null;
            if (label == null || string.IsNullOrWhiteSpace(label.Text) || Interrogation.IsGenerating) return;
            SetPhrasesInteractable(false);
            Interrogation.SubmitPlayerLine(label.Text);
        };

        private void AppendWord(string word)
        {
            var input = Interrogation.InputField;
            if (input != null) input.Text = InterrogationWordBankText.Append(input.Text, word);
        }

        private void DeleteLastWord()
        {
            var input = Interrogation.InputField;
            if (input != null) input.Text = InterrogationWordBankText.RemoveLast(input.Text);
        }

        private void SetPhrasesInteractable(bool on)
        {
            foreach (var b in PhraseButtons) if (b != null) b.Disabled = !on;
        }

        /// <summary>
        /// The header turns neutral while the indicator below tells the wait, so the two don't say it twice.
        /// Also used while the assist waits for the engine to go free, before its request starts.
        /// </summary>
        private void ShowWaitingForHelp()
        {
            SetStatus(WaitingStatus);
            SetWaiting(true);
        }

        /// <summary>While waiting, the indicator takes the place of the options of the current mode.</summary>
        private void SetWaiting(bool waiting)
        {
            if (waiting && AssistWaiting != null && IsInstanceValid(AssistWaiting)) AssistWaiting.ShowWaiting();
            else ThinkingIndicator.HideIfAlive(AssistWaiting);
            if (PhrasesPanel != null) PhrasesPanel.Visible = !waiting && _difficulty == InterrogationDifficulty.Easy;
            if (WordBankPanel != null) WordBankPanel.Visible = !waiting && _difficulty == InterrogationDifficulty.Medium;
        }

        private void SetStatus(string text)
        {
            if (AssistStatusLabel != null) AssistStatusLabel.Text = text;
        }

        private static Label LabelOf(Node button) => button.GetNodeOrNull<Label>("Label");
    }
}
