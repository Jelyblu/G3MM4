using UnityEngine;
using UnityEngine.UI;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class ButtonClickAudio : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioClip _clip;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.8f;
        [SerializeField] private Vector2 _pitchRange = new Vector2(0.94f, 1.06f);

        private void Reset()
        {
            _button = GetComponent<Button>();
            _audioSource = GetComponent<AudioSource>();
        }

        private void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();

            ConfigureAudioSource();
        }

        private void OnEnable()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            if (_button == null)
                return;

            _button.onClick.RemoveListener(PlayClickSound);
            _button.onClick.AddListener(PlayClickSound);
        }

        private void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(PlayClickSound);
        }

        private void PlayClickSound()
        {
            if (_clip == null)
                return;

            if (ButtonClickAudioBus.TryPlay(_clip, _volume, _pitchRange))
                return;

            if (_audioSource == null)
                return;

            ConfigureAudioSource();
            _audioSource.pitch = GetRandomPitch();
            _audioSource.PlayOneShot(_clip, _volume);
        }

        private void ConfigureAudioSource()
        {
            if (_audioSource == null)
                return;

            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.dopplerLevel = 0f;
        }

        private float GetRandomPitch()
        {
            float minPitch = Mathf.Min(_pitchRange.x, _pitchRange.y);
            float maxPitch = Mathf.Max(_pitchRange.x, _pitchRange.y);

            if (Mathf.Approximately(minPitch, maxPitch))
                return minPitch;

            return Random.Range(minPitch, maxPitch);
        }
    }
}
