using TMPro;
using UnityEngine.UI;
using G3MM4.Gameplay.Inference.Runtime;

namespace G3MM4.Gameplay.Interrogation.Runtime.UI
{
    /// <summary>
    /// Renders the status label, send/stop button labels and interactability
    /// based on engine state and the current encounter flags. Owned by
    /// <see cref="InterrogationGameUI"/> — no MonoBehaviour lifecycle here.
    /// </summary>
    public sealed class InterrogationStatusPresenter
    {
        public sealed class Refs
        {
            public TextMeshProUGUI StatusLabel;
            public Button SendButton;
            public Button StopButton;
            public TMP_InputField InputField;
        }

        public readonly struct Snapshot
        {
            public readonly IInferenceEngine Engine;
            public readonly bool IsGenerating;
            public readonly bool InterrogationSucceeded;
            public readonly bool InterrogationFailed;
            public readonly bool CanExit;
            public readonly string NpcName;

            public Snapshot(IInferenceEngine engine, bool isGenerating,
                            bool succeeded, bool failed, bool canExit, string npcName)
            {
                Engine = engine;
                IsGenerating = isGenerating;
                InterrogationSucceeded = succeeded;
                InterrogationFailed = failed;
                CanExit = canExit;
                NpcName = npcName;
            }
        }

        private readonly Refs _refs;

        public InterrogationStatusPresenter(Refs refs)
        {
            _refs = refs;
        }

        public void RefreshStatusLabel(Snapshot s)
        {
            if (_refs.StatusLabel == null) return;
            _refs.StatusLabel.text = ComposeStatusText(s);
        }

        public void UpdateSendStopButtons(bool generating, bool canExit)
        {
            if (_refs.SendButton != null) _refs.SendButton.gameObject.SetActive(!generating);
            if (_refs.StopButton != null)
            {
                bool show = generating || canExit;
                _refs.StopButton.gameObject.SetActive(show);
                SetStopButtonLabel(generating ? "STOP" : "EXIT");
            }
        }

        public void RefreshInteractionState(bool isGenerating, bool interrogationFailed)
        {
            bool canSend = !isGenerating && !interrogationFailed;
            if (_refs.SendButton != null && _refs.SendButton.gameObject.activeSelf)
                _refs.SendButton.interactable = canSend;
            if (_refs.InputField != null) _refs.InputField.interactable = canSend;
        }

        public void SetStatusText(string text)
        {
            if (_refs.StatusLabel != null) _refs.StatusLabel.text = text;
        }

        // ── Internals ────────────────────────────────────────────────────

        private static string ComposeStatusText(Snapshot s)
        {
            if (s.Engine == null) return "Engine: Missing";
            if (s.Engine.State == ModelLoadState.Failed && !string.IsNullOrWhiteSpace(s.Engine.LastError))
                return $"Engine failed: {s.Engine.LastError}";
            if (s.Engine.State != ModelLoadState.Ready) return $"Engine: {s.Engine.State}";
            if (s.IsGenerating) return "NPC is thinking...";
            if (s.InterrogationSucceeded) return "Cooperation maxed: ask anything or exit";
            if (s.InterrogationFailed) return "Interrogation failed";
            return "Type your message in English";
        }

        private void SetStopButtonLabel(string text)
        {
            if (_refs.StopButton == null) return;
            var label = _refs.StopButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = text;
        }
    }
}
