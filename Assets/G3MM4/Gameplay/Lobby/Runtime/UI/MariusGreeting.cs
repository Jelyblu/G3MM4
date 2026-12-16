using System.Collections;
using G3MM4.Gameplay.Lobby.Data;
using TMPro;
using UnityEngine;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// Marius's line in the Lobby header, typed out through his crow-drone link.
    /// The situation comes from the save (<see cref="MariusGreetingPicker"/>); the words from a <see cref="MariusLineSet"/>.
    /// </summary>
    public class MariusGreeting : MonoBehaviour
    {
        [SerializeField] private MariusLineSet _lines;
        [SerializeField] private TextMeshProUGUI _label;
        [Tooltip("Looping typewriter sound, played only while letters appear.")]
        [SerializeField] private AudioSource _typingAudio;
        [SerializeField] private float _charactersPerSecond = 38f;
        [SerializeField] private float _startDelay = 0.7f;
        [SerializeField] private string _speakerPrefix = "<color=#7FE6FF>MARIUS ›</color> ";

        private IEnumerator Start()
        {
            if (_lines == null || _label == null) yield break;
            LobbyController controller;
            while ((controller = LobbyController.Active) == null) yield return null;

            string line = PickLine(controller);
            if (string.IsNullOrEmpty(line)) { _label.text = ""; yield break; }

            _label.text = _speakerPrefix + "«" + line + "»";
            _label.ForceMeshUpdate();
            int total = _label.textInfo.characterCount;
            int prefixLength = _label.GetParsedText().IndexOf('«');
            _label.maxVisibleCharacters = Mathf.Max(0, prefixLength);

            yield return new WaitForSecondsRealtime(_startDelay);
            if (_typingAudio != null) _typingAudio.Play();
            float shown = _label.maxVisibleCharacters;
            while (_label.maxVisibleCharacters < total)
            {
                shown += _charactersPerSecond * Time.unscaledDeltaTime;
                _label.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                yield return null;
            }
            if (_typingAudio != null) _typingAudio.Stop();
        }

        private string PickLine(LobbyController controller)
        {
            var state = controller.State;
            int total = controller.Registry != null ? controller.Registry.Cases.Count : 0;
            int completed = state != null ? state.completedCaseIds.Count : 0;
            bool open = state != null && !string.IsNullOrEmpty(state.lastActiveCaseId)
                        && !state.completedCaseIds.Contains(state.lastActiveCaseId);

            string[] pool;
            switch (MariusGreetingPicker.Pick(completed, total, open))
            {
                case MariusSituation.AllCasesDone: pool = _lines.AllCasesDone; break;
                case MariusSituation.CaseInProgress: pool = _lines.CaseInProgress; break;
                case MariusSituation.AfterCase: pool = _lines.AfterCase; break;
                default: pool = _lines.FirstVisit; break;
            }
            return pool == null || pool.Length == 0 ? null : pool[Random.Range(0, pool.Length)];
        }
    }
}
