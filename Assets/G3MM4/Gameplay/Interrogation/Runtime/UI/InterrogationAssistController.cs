using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using G3MM4.Gameplay.Interrogation.Data;
using G3MM4.Gameplay.Prompts.Data;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// Applies the Lobby difficulty to an interrogation: Easy shows three
    /// model-written lines to pick from, Medium a clickable word bank, Hard
    /// leaves free typing untouched. Sits on the interrogation Canvas and
    /// listens to <see cref="InterrogationGameUI"/> turn events.
    /// </summary>
    public class InterrogationAssistController : MonoBehaviour
    {
        [SerializeField] private InterrogationGameUI _interrogation;

        [Tooltip("Used when the scene is played without coming from the Lobby.")]
        [SerializeField] private InterrogationDifficulty _difficultyWhenNoLobby = InterrogationDifficulty.Hard;

        [Header("Easy: phrase options")]
        [SerializeField] private GameObject _phrasesPanel;
        [SerializeField] private Button[] _phraseButtons = new Button[3];

        [Header("Medium: word bank")]
        [SerializeField] private GameObject _wordBankPanel;
        [SerializeField] private Transform _wordBankContainer;
        [SerializeField] private HelpTokenTile _wordTilePrefab;
        [SerializeField] private Button _deleteWordButton;
        [Range(4, 20)] [SerializeField] private int _modelWordCount = 10;
        [Tooltip("Words always in the bank, so any question can be built.")]
        [SerializeField] private string[] _alwaysIncludedWords = { "I", "you", "the", "did", "what", "where", "who", "?" };

        [Header("Shared")]
        [SerializeField] private TextMeshProUGUI _assistStatusLabel;
        [Tooltip("Panel background; hidden in Hard so the room looks as it always did.")]
        [SerializeField] private GameObject _panelBackground;
        [Tooltip("Chat scroll area; its bottom edge moves down in Hard to use the freed space.")]
        [SerializeField] private RectTransform _chatArea;
        [SerializeField] private float _chatBottomWithAssist = 340f;
        [SerializeField] private float _chatBottomWithoutAssist = 190f;
        [SerializeField] private PromptAsset _phrasesPromptOverride;
        [SerializeField] private PromptAsset _wordBankPromptOverride;

        private InterrogationDifficulty _difficulty;
        private CancellationTokenSource _cts;
        private Coroutine _pending;

        public InterrogationDifficulty Difficulty => _difficulty;

        private void OnEnable()
        {
            if (_interrogation == null) _interrogation = GetComponentInParent<InterrogationGameUI>(true)
                ?? FindFirstObjectByType<InterrogationGameUI>(FindObjectsInactive.Include);
            if (_interrogation == null) return;

            _interrogation.EncounterStarted += RequestAssist;
            _interrogation.TurnFinished += RequestAssist;
            if (_deleteWordButton != null) _deleteWordButton.onClick.AddListener(DeleteLastWord);
            for (int i = 0; i < _phraseButtons.Length; i++)
                if (_phraseButtons[i] != null) _phraseButtons[i].onClick.AddListener(MakePhraseHandler(i));

            ApplyMode();
            RequestAssist();
        }

        private void OnDisable()
        {
            if (_interrogation != null)
            {
                _interrogation.EncounterStarted -= RequestAssist;
                _interrogation.TurnFinished -= RequestAssist;
            }
            if (_deleteWordButton != null) _deleteWordButton.onClick.RemoveListener(DeleteLastWord);
            foreach (var b in _phraseButtons) if (b != null) b.onClick.RemoveAllListeners();
            _cts?.Cancel();
            _pending = null;
        }

        private void ApplyMode()
        {
            _difficulty = InterrogationDifficultySession.Resolve(_difficultyWhenNoLobby);
            if (_phrasesPanel != null) _phrasesPanel.SetActive(_difficulty == InterrogationDifficulty.Easy);
            if (_wordBankPanel != null) _wordBankPanel.SetActive(_difficulty == InterrogationDifficulty.Medium);
            bool assisted = _difficulty != InterrogationDifficulty.Hard;
            if (_assistStatusLabel != null) _assistStatusLabel.gameObject.SetActive(assisted);
            if (_panelBackground != null) _panelBackground.SetActive(assisted);
            if (_chatArea != null)
                _chatArea.offsetMin = new Vector2(_chatArea.offsetMin.x, assisted ? _chatBottomWithAssist : _chatBottomWithoutAssist);
            var input = _interrogation.InputField;
            if (input != null) input.readOnly = _difficulty != InterrogationDifficulty.Hard;
        }

        // Several events can fire in one frame (encounter start + enable), so coalesce them.
        private void RequestAssist()
        {
            if (_difficulty == InterrogationDifficulty.Hard || !isActiveAndEnabled) return;
            if (_pending != null) return;
            _pending = StartCoroutine(RequestWhenEngineFree());
        }

        private IEnumerator RequestWhenEngineFree()
        {
            yield return null;
            var engine = _interrogation.Engine;
            float deadline = Time.unscaledTime + 30f;
            while (engine != null && (engine.IsGenerating || _interrogation.IsGenerating) && Time.unscaledTime < deadline)
                yield return null;
            _pending = null;
            if (engine == null || _interrogation.HasFailedResult) { SetStatus(""); yield break; }
            Fetch(engine);
        }

        private async void Fetch(Inference.Runtime.IInferenceEngine engine)
        {
            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;
            var requester = new InterrogationAssistRequester(engine, 2, _phrasesPromptOverride, _wordBankPromptOverride);
            string bio = _interrogation.NpcProfile != null ? _interrogation.NpcProfile.ShortBio : "";
            var history = new List<string>(_interrogation.ConversationHistory);
            SetPhrasesInteractable(false);
            SetStatus(_difficulty == InterrogationDifficulty.Easy ? "// Gemma está redactando opciones..." : "// Gemma está preparando palabras...");
            try
            {
                if (_difficulty == InterrogationDifficulty.Easy)
                    ShowPhrases(await requester.RequestPhrasesAsync(_interrogation.NpcDisplayName, bio, history, ct));
                else
                    ShowWords(await requester.RequestWordsAsync(_interrogation.NpcDisplayName, bio, history, _modelWordCount, ct));
                if (!ct.IsCancellationRequested)
                    SetStatus(_difficulty == InterrogationDifficulty.Easy ? "// Elige qué decir. Solo una opción es buena." : "// Toca palabras para armar tu frase.");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                if (this == null) return;
                Debug.LogWarning($"[InterrogationAssistController] Assist request failed: {ex.Message}", this);
                SetStatus("// No pude generar ayuda. Escribe tu frase o vuelve a intentarlo.");
                if (_interrogation != null && _interrogation.InputField != null) _interrogation.InputField.readOnly = false;
            }
        }

        private void ShowPhrases(List<InterrogationPhraseOption> options)
        {
            if (this == null) return;
            for (int i = options.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (options[i], options[j]) = (options[j], options[i]);
            }
            for (int i = 0; i < _phraseButtons.Length; i++)
            {
                var button = _phraseButtons[i];
                if (button == null) continue;
                bool has = i < options.Count;
                button.gameObject.SetActive(has);
                var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) label.text = has ? options[i].Text : "";
            }
            SetPhrasesInteractable(true);
        }

        private void ShowWords(List<string> modelWords)
        {
            if (this == null || _wordBankContainer == null || _wordTilePrefab == null) return;
            foreach (Transform child in _wordBankContainer) Destroy(child.gameObject);
            var words = new List<string>(modelWords);
            foreach (var w in _alwaysIncludedWords)
                if (!string.IsNullOrWhiteSpace(w) && !words.Exists(x => string.Equals(x, w, StringComparison.OrdinalIgnoreCase)))
                    words.Add(w);
            foreach (var word in words)
            {
                var tile = Instantiate(_wordTilePrefab, _wordBankContainer);
                tile.gameObject.SetActive(true);
                tile.Setup(word, "");
                tile.OnTokenClicked += AppendWord;
            }
        }

        private UnityEngine.Events.UnityAction MakePhraseHandler(int index) => () =>
        {
            var label = _phraseButtons[index] != null ? _phraseButtons[index].GetComponentInChildren<TextMeshProUGUI>(true) : null;
            if (label == null || string.IsNullOrWhiteSpace(label.text) || _interrogation.IsGenerating) return;
            SetPhrasesInteractable(false);
            _interrogation.SubmitPlayerLine(label.text);
        };

        private void AppendWord(string word)
        {
            var input = _interrogation.InputField;
            if (input != null) input.text = InterrogationWordBankText.Append(input.text, word);
        }

        private void DeleteLastWord()
        {
            var input = _interrogation.InputField;
            if (input != null) input.text = InterrogationWordBankText.RemoveLast(input.text);
        }

        private void SetPhrasesInteractable(bool on)
        {
            foreach (var b in _phraseButtons) if (b != null) b.interactable = on;
        }

        private void SetStatus(string text)
        {
            if (_assistStatusLabel != null) _assistStatusLabel.text = text;
        }
    }
}
