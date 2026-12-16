using UnityEngine;

namespace G3MM4.Gameplay.Shared.Runtime.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class ButtonClickAudioBus : MonoBehaviour
    {
        private static ButtonClickAudioBus _instance;

        [SerializeField] private AudioSource _audioSource;

        private void Reset()
        {
            _audioSource = GetComponent<AudioSource>();
            ConfigureAudioSource();
        }

        private void Awake()
        {
            _instance = this;

            if (_audioSource == null)
                _audioSource = GetComponent<AudioSource>();

            ConfigureAudioSource();
        }

        public static bool TryPlay(AudioClip clip, float volume, Vector2 pitchRange)
        {
            if (clip == null)
                return false;

            if (_instance == null)
                _instance = FindFirstObjectByType<ButtonClickAudioBus>();

            if (_instance == null)
                return false;

            _instance.Play(clip, volume, pitchRange);
            return true;
        }

        private void Play(AudioClip clip, float volume, Vector2 pitchRange)
        {
            if (_audioSource == null)
                return;

            ConfigureAudioSource();
            _audioSource.pitch = GetRandomPitch(pitchRange);
            _audioSource.PlayOneShot(clip, volume);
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

        private static float GetRandomPitch(Vector2 pitchRange)
        {
            float minPitch = Mathf.Min(pitchRange.x, pitchRange.y);
            float maxPitch = Mathf.Max(pitchRange.x, pitchRange.y);

            if (Mathf.Approximately(minPitch, maxPitch))
                return minPitch;

            return Random.Range(minPitch, maxPitch);
        }
    }
}
