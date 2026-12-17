using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Inference.Diagnostics;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Device test for on-device inference (scene Scenes/Test/AndroidInferenceTest.tscn). Uses
    /// the scene's <see cref="GemmaEngine"/>, as the game scenes do, times the model load and three
    /// streamed prompts, and shows a report on screen and in the log so it can be pasted back.
    /// </summary>
    public partial class InferenceSmokeTest : Control
    {
        [Export] public float LoadTimeoutSeconds { get; set; } = 240f;
        [Export] public float PromptTimeoutSeconds { get; set; } = 120f;

        [ExportGroup("Nodes")]
        [Export] public GemmaEngine InferenceEngine { get; set; }
        [Export] public Button RepeatButton { get; set; }
        [Export] public Button CopyButton { get; set; }
        [Export] public Label ReportLabel { get; set; }

        private static readonly (string Name, string Prompt)[] Prompts =
        {
            ("Corto", "Reply with one short English sentence that greets a detective robot."),
            ("Interrogatorio", "You are Aegis-7, a nervous security robot being questioned about a missing data core. " +
                               "Answer the detective in two short English sentences without admitting guilt.\nDetective: Where were you at midnight?"),
            ("Pista", "Explain in neutral Spanish, in at most two sentences, what the English word \"consent\" means."),
        };

        private readonly List<InferenceProbeRun> _runs = new List<InferenceProbeRun>();
        private string _report = "Preparando la prueba...";
        private string _apiReport = string.Empty;
        private bool _running;

        public override void _EnterTree()
        {
            RepeatButton.Pressed += OnRepeatPressed;
            CopyButton.Pressed += OnCopyPressed;
        }

        public override void _Ready()
        {
            _apiReport = string.Join("\n", AndroidApiProbe.Run());
            RunAll();
        }

        public override void _ExitTree()
        {
            RepeatButton.Pressed -= OnRepeatPressed;
            CopyButton.Pressed -= OnCopyPressed;
        }

        private void OnRepeatPressed()
        {
            if (!_running) RunAll();
        }

        private void OnCopyPressed() => DisplayServer.ClipboardSet(_report);

        private async void RunAll()
        {
            _running = true;
            RepeatButton.Disabled = true;
            _runs.Clear();

            var clock = Stopwatch.StartNew();
            // On the phone a GPU failure leaves the engine Failed for a moment before the CPU attempt.
            while (InferenceEngine.State != ModelLoadState.Ready
                   && (InferenceEngine.State != ModelLoadState.Failed || ModelWait.ShouldWait(this, InferenceEngine) && OnDeviceModel.Resolve(this)?.Loader?.IsLoading == true)
                   && clock.Elapsed.TotalSeconds < LoadTimeoutSeconds)
            {
                SetReport($"Cargando el modelo... {clock.Elapsed.TotalSeconds:0} s");
                if (!await NextFrame()) return;
            }
            double loadSeconds = clock.Elapsed.TotalSeconds;
            string loadError = InferenceEngine.State == ModelLoadState.Ready ? null
                : InferenceEngine.State == ModelLoadState.Failed ? InferenceEngine.LastError ?? "error desconocido"
                : "se agotó el tiempo de carga";

            if (loadError == null)
            {
                foreach (var entry in Prompts)
                {
                    SetReport($"Generando: {entry.Name}...");
                    if (!await RunPrompt(entry.Name, entry.Prompt)) return;
                }
            }

            SetReport(InferenceProbeReport.Format(EngineName(), ModelLabel(), loadSeconds, loadError,
                          AndroidApiProbe.ReadMemoryKb(), _runs)
                      + "\n== Runtime en Android ==\n" + _apiReport);
            GD.Print("[G3MM4 Prueba]\n" + _report);
            _running = false;
            RepeatButton.Disabled = false;
        }

        /// <summary>False when the scene was freed while waiting.</summary>
        private async Task<bool> RunPrompt(string name, string prompt)
        {
            var text = new StringBuilder();
            var clock = Stopwatch.StartNew();
            double firstToken = -1;
            bool done = false;
            string error = null;

            try
            {
                InferenceEngine.ResetSession();
                InferenceEngine.GenerateResponseStreaming(prompt,
                    token => { if (firstToken < 0) firstToken = clock.Elapsed.TotalSeconds; text.Append(token); },
                    full => { if (text.Length == 0 && full != null) text.Append(full); done = true; },
                    ex => { error = ex.Message; done = true; });
            }
            catch (Exception ex)
            {
                error = ex.Message;
                done = true;
            }

            while (!done && clock.Elapsed.TotalSeconds < PromptTimeoutSeconds)
                if (!await NextFrame()) return false;
            if (!done) error = "se agotó el tiempo de respuesta";
            _runs.Add(new InferenceProbeRun(name, firstToken, clock.Elapsed.TotalSeconds, text.ToString(), error));
            return true;
        }

        private async Task<bool> NextFrame()
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            return IsInstanceValid(this);
        }

        private void SetReport(string report)
        {
            _report = report;
            ReportLabel.Text = report;
        }

        private static string EngineName() =>
            GemmaEngine.RunsOnDevice ? "GemmaEngine (LiteRT-LM)" : "GemmaEngine (Ollama)";

        private string ModelLabel() =>
            GemmaEngine.RunsOnDevice ? GemmaEngine.DefaultAndroidModel : "Ollama local";
    }
}
