using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using G3MM4.Gameplay.Translation.Runtime;
using G3MM4.Gameplay.Translation.Runtime.UI;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// The "HACK" button beside the interrogation input. The player writes
    /// what they mean in Spanish, the decoder turns it into an English word
    /// puzzle, and a solved puzzle leaves the English line in the input,
    /// ready to send. Free and unlimited by design: it teaches, it doesn't
    /// cost anything.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class InterrogationHackButton : MonoBehaviour
    {
        [SerializeField] private InterrogationGameUI _interrogation;
        [Tooltip("Decoder to open. Found in the scene when left empty.")]
        [SerializeField] private TranslationGameUI _decoder;
        [Tooltip("Seconds the decoder stays open to show the result before closing on success.")]
        [SerializeField] private float _closeDelay = 1.2f;

        private Button _button;
        private bool _waiting;

        private void Awake()
        {
            _button = GetComponent<Button>();
            if (_interrogation == null) _interrogation = GetComponentInParent<InterrogationGameUI>(true)
                ?? FindFirstObjectByType<InterrogationGameUI>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            _button.onClick.AddListener(OnHack);
            ResolveDecoder();
            if (_decoder != null) _decoder.PuzzleChecked += OnPuzzleChecked;
        }

        private void OnDisable()
        {
            _button.onClick.RemoveListener(OnHack);
            if (_decoder != null) _decoder.PuzzleChecked -= OnPuzzleChecked;
            _waiting = false;
        }

        private void ResolveDecoder()
        {
            if (_decoder == null) _decoder = FindFirstObjectByType<TranslationGameUI>(FindObjectsInactive.Include);
        }

        private void OnHack()
        {
            var input = _interrogation != null ? _interrogation.InputField : null;
            if (input == null || _decoder == null) return;
            string spanish = input.text.Trim();
            if (spanish.Length == 0)
            {
                input.ActivateInputField();
                return;
            }
            _waiting = true;
            _decoder.TranslateText(spanish, TranslationDirection.SpanishToEnglish);
        }

        private void OnPuzzleChecked(TranslationPuzzle puzzle, TranslationDirection direction, bool correct)
        {
            if (!_waiting || direction != TranslationDirection.SpanishToEnglish) return;
            if (!correct) return; // Stay waiting: the player can read the solution and press HACK again.
            _waiting = false;
            var input = _interrogation != null ? _interrogation.InputField : null;
            if (input != null && puzzle?.correct_words != null)
                input.text = string.Join(" ", puzzle.correct_words);
            StartCoroutine(CloseDecoderSoon());
        }

        private IEnumerator CloseDecoderSoon()
        {
            yield return new WaitForSecondsRealtime(_closeDelay);
            if (_decoder != null) _decoder.SetVisible(false);
            if (_interrogation != null && _interrogation.InputField != null)
                _interrogation.InputField.ActivateInputField();
        }
    }
}
