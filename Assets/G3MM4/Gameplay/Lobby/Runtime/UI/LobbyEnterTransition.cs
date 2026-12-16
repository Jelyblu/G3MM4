using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace G3MM4.Gameplay.Lobby.Runtime.UI
{
    /// <summary>
    /// Fades the Lobby to black and names the case before the scene load, which blocks for a
    /// moment: the wait reads as G3MM4 connecting instead of the game freezing.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class LobbyEnterTransition : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private AudioSource _music;
        [SerializeField] private float _duration = 0.6f;

        private CanvasGroup _group;
        private bool _running;
        private float _musicVolume;

        private void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
        }

        public void Play(string caseTitle, Action onCovered)
        {
            if (_running) return;
            _running = true;
            if (_label != null)
                _label.text = $"CONECTANDO CON EL EXPEDIENTE\n<size=70%><color=#FFC85C>{caseTitle}</color></size>";
            StartCoroutine(Run(onCovered));
        }

        private IEnumerator Run(Action onCovered)
        {
            _group.blocksRaycasts = true;   // no second click while fading out
            float startVolume = _musicVolume = _music != null ? _music.volume : 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / _duration)
            {
                _group.alpha = t;
                // The label waits for the black to cover the Lobby, or the two texts overlap.
                if (_label != null) _label.alpha = Mathf.Clamp01((t - 0.5f) * 2f);
                if (_music != null) _music.volume = startVolume * (1f - t);
                yield return null;
            }
            _group.alpha = 1f;
            if (_label != null) _label.alpha = 1f;
            // Hold the black long enough to read the case name before the load stalls the frame.
            yield return new WaitForSecondsRealtime(0.4f);
            // Two frames so the black screen and its label are actually presented before the load stalls.
            yield return null;
            yield return null;
            onCovered?.Invoke();
        }

        /// <summary>Back to the Lobby when the load was refused, instead of leaving a black screen.</summary>
        public void Cancel()
        {
            StopAllCoroutines();
            _running = false;
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            if (_music != null) _music.volume = _musicVolume;
        }
    }
}
