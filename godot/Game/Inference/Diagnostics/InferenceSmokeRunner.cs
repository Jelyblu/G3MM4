using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using G3MM4.Inference;
using Godot;

namespace G3MM4.Game.Inference.Diagnostics
{
    /// <summary>
    /// Headless live check (Scenes/Test/InferenceSmoke.tscn): one plain, one streamed and one
    /// structured request against the scene's engine, printed to stdout. Quits with exit code 0
    /// when all three succeed and 1 otherwise, so it can gate a shell script.
    /// </summary>
    public partial class InferenceSmokeRunner : Node
    {
        private const string StructuredSchema = @"{
  ""type"": ""object"",
  ""properties"": {
    ""answer"": { ""type"": ""string"" },
    ""confidence"": { ""type"": ""number"", ""minimum"": 0, ""maximum"": 1 }
  },
  ""required"": [""answer"", ""confidence""]
}";

        [Export] public InferenceEngineBase InferenceEngine { get; set; }
        [Export] public float LoadTimeoutSeconds { get; set; } = 30f;

        /// <summary>DTO in Unity's public-field style, to exercise the same parsing path as the game's.</summary>
        public class SmokeAnswer
        {
            public string answer;
            public float confidence;
        }

        public override async void _Ready()
        {
            int failures = 0;
            try
            {
                if (!await WaitForLoad()) { Quit(1); return; }
                failures += await Check("plain", async () =>
                    await InferenceEngine.GenerateResponseAsync("Reply with one short English sentence that greets a detective robot."));
                if (!Alive()) { Quit(1); return; }
                failures += await Check("streaming", Streamed);
                if (!Alive()) { Quit(1); return; }
                failures += await Check("structured", async () =>
                {
                    var result = await InferenceEngine.GenerateStructuredAsync<SmokeAnswer>(
                        "Is Paris the capital of France? Answer in a few words and rate your confidence.", StructuredSchema);
                    return $"answer=\"{result.answer}\" confidence={result.confidence}";
                });
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[InferenceSmoke] {ex}");
                failures++;
            }
            if (!IsInstanceValid(this)) return;
            GD.Print(failures == 0 ? "[InferenceSmoke] OK" : $"[InferenceSmoke] FAILED ({failures})");
            Quit(failures == 0 ? 0 : 1);
        }

        private async Task<bool> WaitForLoad()
        {
            var clock = Stopwatch.StartNew();
            while (InferenceEngine.State != ModelLoadState.Ready && InferenceEngine.State != ModelLoadState.Failed
                   && clock.Elapsed.TotalSeconds < LoadTimeoutSeconds)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                if (!Alive()) return false;
            }
            GD.Print($"[InferenceSmoke] {InferenceEngine.GetType().Name} {InferenceEngine.State} after {clock.Elapsed.TotalSeconds:0.0} s {InferenceEngine.LastError}");
            return InferenceEngine.State == ModelLoadState.Ready;
        }

        private Task<string> Streamed()
        {
            var done = new TaskCompletionSource<string>();
            var tokens = new StringBuilder();
            int count = 0;
            int mainThread = System.Environment.CurrentManagedThreadId;
            InferenceEngine.GenerateResponseStreaming(
                "Count from one to five in English words, separated by commas.",
                token =>
                {
                    if (System.Environment.CurrentManagedThreadId != mainThread)
                        done.TrySetException(new InvalidOperationException("token callback off the main thread"));
                    count++;
                    tokens.Append(token);
                },
                full => done.TrySetResult($"{count} tokens, same text as returned: {tokens.ToString() == full}: {full}"),
                ex => done.TrySetException(ex));
            return done.Task;
        }

        private static async Task<int> Check(string name, Func<Task<string>> run)
        {
            var clock = Stopwatch.StartNew();
            try
            {
                string result = await run();
                bool ok = !string.IsNullOrWhiteSpace(result);
                GD.Print($"[InferenceSmoke] {name} {(ok ? "ok" : "EMPTY")} in {clock.Elapsed.TotalSeconds:0.0} s: {result?.Trim()}");
                return ok ? 0 : 1;
            }
            catch (Exception ex)
            {
                GD.PrintErr($"[InferenceSmoke] {name} FAILED in {clock.Elapsed.TotalSeconds:0.0} s: {ex.Message}");
                return 1;
            }
        }

        /// <summary>False once this node or its engine was freed during an await.</summary>
        private bool Alive() => IsInstanceValid(this) && IsInstanceValid(InferenceEngine);

        private void Quit(int code)
        {
            if (IsInstanceValid(this)) GetTree().Quit(code);
        }
    }
}
