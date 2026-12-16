using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace G3MM4.Gameplay.Inference.Runtime.Diagnostics
{
    /// <summary>
    /// Device test for on-device inference. Uses <see cref="GemmaEngine"/>, as
    /// the game scenes do, and times the model load and three streamed prompts,
    /// and prints a report on screen and in the log so it can be pasted back.
    /// Uses OnGUI so the test scene needs no prefabs or canvas.
    /// </summary>
    public class InferenceSmokeTest : MonoBehaviour
    {

        [SerializeField] private float _loadTimeoutSeconds = 240f;
        [SerializeField] private float _promptTimeoutSeconds = 120f;

        private static readonly (string Name, string Prompt)[] Prompts =
        {
            ("Corto", "Reply with one short English sentence that greets a detective robot."),
            ("Interrogatorio", "You are Aegis-7, a nervous security robot being questioned about a missing data core. " +
                               "Answer the detective in two short English sentences without admitting guilt.\nDetective: Where were you at midnight?"),
            ("Pista", "Explain in neutral Spanish, in at most two sentences, what the English word \"consent\" means."),
        };

        private readonly List<InferenceProbeRun> _runs = new List<InferenceProbeRun>();
        private GemmaEngine _engine;
        private string _report = "Preparando la prueba...";
        private string _apiReport = string.Empty;
        private Vector2 _scroll;
        private bool _running;

        private IEnumerator Start()
        {
            _apiReport = string.Join("\n", AndroidApiProbe.Run());
            yield return RunAll();
        }

        private IEnumerator RunAll()
        {
            _running = true;
            _runs.Clear();
            if (_engine == null) _engine = CreateEngine();

            var clock = Stopwatch.StartNew();
            while (_engine.State != ModelLoadState.Ready && _engine.State != ModelLoadState.Failed
                   && clock.Elapsed.TotalSeconds < _loadTimeoutSeconds)
            {
                _report = $"Cargando el modelo... {clock.Elapsed.TotalSeconds:0} s";
                yield return null;
            }
            double loadSeconds = clock.Elapsed.TotalSeconds;
            string loadError = _engine.State == ModelLoadState.Ready ? null
                : _engine.State == ModelLoadState.Failed ? _engine.LastError ?? "error desconocido"
                : "se agotó el tiempo de carga";

            if (loadError == null)
            {
                foreach (var entry in Prompts)
                {
                    _report = $"Generando: {entry.Name}...";
                    yield return RunPrompt(entry.Name, entry.Prompt);
                }
            }

            _report = InferenceProbeReport.Format(EngineName(), ModelLabel(), loadSeconds, loadError, ReadMemoryKb(), _runs)
                      + "\n== Runtime en Android ==\n" + _apiReport;
            UnityEngine.Debug.Log("[G3MM4 Prueba]\n" + _report);
            _running = false;
        }

        private IEnumerator RunPrompt(string name, string prompt)
        {
            var text = new StringBuilder();
            var clock = Stopwatch.StartNew();
            double firstToken = -1;
            bool done = false;
            string error = null;

            try
            {
                _engine.ResetSession();
                _engine.GenerateResponseStreaming(prompt,
                    token => { if (firstToken < 0) firstToken = clock.Elapsed.TotalSeconds; text.Append(token); },
                    full => { if (text.Length == 0 && full != null) text.Append(full); done = true; },
                    ex => { error = ex.Message; done = true; });
            }
            catch (Exception ex)
            {
                error = ex.Message;
                done = true;
            }

            while (!done && clock.Elapsed.TotalSeconds < _promptTimeoutSeconds) yield return null;
            if (!done) error = "se agotó el tiempo de respuesta";
            _runs.Add(new InferenceProbeRun(name, firstToken, clock.Elapsed.TotalSeconds, text.ToString(), error));
        }

        // The same engine the game scenes use: Ollama in the Editor, LiteRT-LM on
        // Android. It auto-loads on Start with its default model path.
        private GemmaEngine CreateEngine() => gameObject.AddComponent<GemmaEngine>();

#if UNITY_ANDROID && !UNITY_EDITOR
        private static string EngineName() => "GemmaEngine (LiteRT-LM)";
        private string ModelLabel() => _engine.AndroidModelFileName;
#else
        private static string EngineName() => "GemmaEngine (Ollama)";
        private static string ModelLabel() => "Ollama local";
#endif

        private static long ReadMemoryKb()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var debug = new AndroidJavaClass("android.os.Debug"))
                    return debug.CallStatic<long>("getPss");
            }
            catch (Exception) { return 0; }
#else
            return 0;
#endif
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(1f, Screen.dpi / 160f);
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(14 * scale), wordWrap = true };
            var button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(16 * scale) };
            float pad = 10 * scale, buttonHeight = 48 * scale;

            GUILayout.BeginArea(new Rect(pad, pad, Screen.width - 2 * pad, Screen.height - 2 * pad));
            GUILayout.BeginHorizontal();
            GUI.enabled = !_running;
            if (GUILayout.Button("Repetir", button, GUILayout.Height(buttonHeight))) StartCoroutine(RunAll());
            GUI.enabled = true;
            if (GUILayout.Button("Copiar resultado", button, GUILayout.Height(buttonHeight)))
                GUIUtility.systemCopyBuffer = _report;
            GUILayout.EndHorizontal();
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label(_report, style);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
