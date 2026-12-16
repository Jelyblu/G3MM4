using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// The Android engine core over a fake <see cref="IOnDeviceLlm"/>: platform model override,
    /// delegation to the runtime, and structured output through the prompt + retry path.
    /// </summary>
    public class OnDeviceEngineCoreTests
    {
        public class Answer
        {
            public string answer;
        }

        private sealed class FakeLlm : IOnDeviceLlm
        {
            public readonly Queue<string> Replies = new Queue<string>();
            public readonly List<string> Prompts = new List<string>();
            public string LoadedPath;
            public InferenceConfig LoadedConfig;
            public int Resets;
            public int Disposals;

            public void Load(string modelPath, InferenceConfig config)
            {
                LoadedPath = modelPath;
                LoadedConfig = config;
            }

            public string Generate(string prompt, InferenceConfig config)
            {
                Prompts.Add(prompt);
                return Replies.Dequeue();
            }

            public string GenerateStreaming(string prompt, InferenceConfig config, Action<string> onToken, CancellationToken ct)
            {
                Prompts.Add(prompt);
                foreach (var t in new[] { "Hel", "lo" }) onToken(t);
                return "Hello";
            }

            public void ResetSession() => Resets++;
            public void Dispose() => Disposals++;
        }

        private static OnDeviceEngineCore Engine(FakeLlm llm, string platformFile, List<string> resolved)
        {
            var engine = new OnDeviceEngineCore(llm, platformFile)
            {
                MainThreadContext = null,
                ModelPathResolver = (path, progress, ct) =>
                {
                    resolved.Add(path);
                    return Task.FromResult("/abs/" + path);
                }
            };
            return engine;
        }

        [Test]
        public async Task Load_UsesPlatformModelFileInsteadOfConfigured()
        {
            var llm = new FakeLlm();
            var resolved = new List<string>();
            var config = new InferenceConfig { MaxTokens = 512, Temperature = 0.5f, TopK = 10 };
            await Engine(llm, "Models/gemma.litertlm", resolved).LoadModelAsync("Models/other.task", config);

            CollectionAssert.AreEqual(new[] { "Models/gemma.litertlm" }, resolved);
            Assert.AreEqual("/abs/Models/gemma.litertlm", llm.LoadedPath);
            Assert.AreEqual(512, llm.LoadedConfig.MaxTokens);
        }

        [Test]
        public async Task Load_KeepsConfiguredFileWithoutOverride_AndReadsOverrideAtEachLoad()
        {
            var llm = new FakeLlm();
            var resolved = new List<string>();
            var engine = Engine(llm, null, resolved);
            await engine.LoadModelAsync("Models/other.task", InferenceConfig.Default);
            engine.PlatformModelFile = "Models/late.litertlm";
            await engine.LoadModelAsync("Models/other.task", InferenceConfig.Default);

            CollectionAssert.AreEqual(new[] { "Models/other.task", "Models/late.litertlm" }, resolved);
            Assert.AreEqual(1, llm.Disposals, "the second load unloads the first model");
        }

        [Test]
        public async Task Generate_Streaming_Reset_And_Unload_ReachTheRuntime()
        {
            var llm = new FakeLlm();
            var engine = Engine(llm, null, new List<string>());
            await engine.LoadModelAsync("m", InferenceConfig.Default);

            llm.Replies.Enqueue("plain answer");
            Assert.AreEqual("plain answer", await engine.GenerateResponseAsync("q1"));

            var done = new TaskCompletionSource<string>();
            var tokens = new List<string>();
            engine.GenerateResponseStreaming("q2", tokens.Add, full => done.TrySetResult(full), ex => done.TrySetException(ex));
            Assert.AreEqual("Hello", await done.Task);
            CollectionAssert.AreEqual(new[] { "Hel", "lo" }, tokens);

            engine.ResetSession();
            Assert.AreEqual(1, llm.Resets);

            engine.UnloadModel();
            Assert.AreEqual(1, llm.Disposals);
            Assert.AreEqual(ModelLoadState.Unloaded, engine.State);
            CollectionAssert.AreEqual(new[] { "q1", "q2" }, llm.Prompts);
        }

        [Test]
        public async Task Structured_UsesPromptPathWithRetry()
        {
            var llm = new FakeLlm();
            var engine = Engine(llm, null, new List<string>());
            await engine.LoadModelAsync("m", InferenceConfig.Default);
            llm.Replies.Enqueue("no json here");
            llm.Replies.Enqueue("Sure: {\"answer\":\"Paris\"} done");

            var result = await engine.GenerateStructuredAsync<Answer>("Capital of France?", "{\"type\":\"object\"}");

            Assert.AreEqual("Paris", result.answer);
            Assert.AreEqual(2, llm.Prompts.Count);
            StringAssert.Contains("{\"type\":\"object\"}", llm.Prompts[0]);
            StringAssert.Contains("Response did not contain a JSON object.", llm.Prompts[1]);
            Assert.IsFalse(engine.IsGenerating);
        }

        [TestCase(AccelerationBackend.Auto, "CPU")]
        [TestCase(AccelerationBackend.CPU, "CPU")]
        [TestCase(AccelerationBackend.GPU, "GPU")]
        [TestCase(AccelerationBackend.NPU, "CPU")]
        public void BackendName_RunsAutoOnCpu(AccelerationBackend backend, string expected)
        {
            Assert.AreEqual(expected, AndroidRuntime.BackendName(backend));
        }
    }
}
