using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// Base-engine behavior through a scripted engine: state guards, the main-thread contract of
    /// streaming callbacks, and the structured-output retry loop.
    /// </summary>
    public class InferenceEngineCoreTests
    {
        public class Answer
        {
            public string answer;
            public float confidence;
        }

        private sealed class ScriptedEngine : InferenceEngineCore
        {
            public readonly Queue<string> Replies = new Queue<string>();
            public readonly List<string> Prompts = new List<string>();
            public int Resets;

            protected override bool RequiresModelFile => false;
            protected override void LoadModelNative(string path, InferenceConfig config) { }
            protected override void UnloadModelNative() { }
            protected override void ResetSessionNative() => Resets++;

            protected override string GenerateResponseNative(string prompt)
            {
                Prompts.Add(prompt);
                return Replies.Dequeue();
            }

            protected override string GenerateResponseStreamingNative(string prompt, Action<string> onToken, CancellationToken ct)
            {
                foreach (var t in new[] { "a", "b", "c" }) onToken(t);
                return "abc";
            }
        }

        /// <summary>Queues posts so the test can check they are not run on the worker thread.</summary>
        private sealed class QueueContext : SynchronizationContext
        {
            public readonly BlockingCollection<Action> Work = new BlockingCollection<Action>();
            public override void Post(SendOrPostCallback d, object state) => Work.Add(() => d(state));
        }

        private static async Task<ScriptedEngine> LoadedEngine()
        {
            var engine = new ScriptedEngine();
            await engine.LoadModelAsync("unused", InferenceConfig.Default);
            return engine;
        }

        [Test]
        public void Generate_BeforeLoad_Throws()
        {
            var engine = new ScriptedEngine();
            Assert.ThrowsAsync<InvalidOperationException>(() => engine.GenerateResponseAsync("x"));
        }

        [Test]
        public async Task Load_SetsReadyAndKeepsConfig()
        {
            var engine = new ScriptedEngine();
            var config = InferenceConfig.Default;
            config.MaxTokens = 512;
            await engine.LoadModelAsync("unused", config);
            Assert.AreEqual(ModelLoadState.Ready, engine.State);
            Assert.AreEqual(512, engine.Config.MaxTokens);
        }

        [Test]
        public async Task Streaming_DeliversEveryCallbackThroughTheContext()
        {
            var engine = await LoadedEngine();
            var ctx = new QueueContext();
            engine.MainThreadContext = ctx;
            var tokens = new List<string>();
            string full = null;
            int testThread = Environment.CurrentManagedThreadId;
            var threads = new HashSet<int>();

            engine.GenerateResponseStreaming("p",
                t => { tokens.Add(t); threads.Add(Environment.CurrentManagedThreadId); },
                f => { full = f; threads.Add(Environment.CurrentManagedThreadId); });

            while (full == null)
            {
                Assert.IsTrue(ctx.Work.TryTake(out var work, 5000), "callbacks never arrived");
                work();
            }
            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, tokens);
            Assert.AreEqual("abc", full);
            CollectionAssert.AreEqual(new[] { testThread }, threads);
            Assert.IsFalse(engine.IsGenerating);
        }

        [Test]
        public async Task Structured_RetriesUntilJsonParses()
        {
            var engine = await LoadedEngine();
            engine.Replies.Enqueue("I cannot answer that.");
            engine.Replies.Enqueue("Sure:\n```json\n{\"answer\":\"yes\",\"confidence\":0.9}\n```");

            var result = await engine.GenerateStructuredAsync<Answer>("Task?", "{}");

            Assert.AreEqual("yes", result.answer);
            Assert.AreEqual(2, engine.Prompts.Count);
            StringAssert.Contains("Your previous response failed to parse", engine.Prompts[1]);
        }

        [Test]
        public async Task Structured_GivesUpAfterThreeAttempts()
        {
            var engine = await LoadedEngine();
            for (int i = 0; i < 3; i++) engine.Replies.Enqueue("no json");
            Assert.ThrowsAsync<FormatException>(() => engine.GenerateStructuredAsync<Answer>("Task?", "{}"));
            Assert.AreEqual(3, engine.Prompts.Count);
            Assert.IsFalse(engine.IsGenerating);
        }

        [Test]
        public async Task ResetSession_ReachesTheNativeRuntime()
        {
            var engine = await LoadedEngine();
            engine.ResetSession();
            Assert.AreEqual(1, engine.Resets);
        }

        [Test]
        public async Task Stub_StreamsTheFirstCannedResponse()
        {
            var stub = new StubEngineCore { TokenDelayMs = 0 };
            await stub.LoadModelAsync("unused", InferenceConfig.Default);
            var done = new TaskCompletionSource<string>();
            stub.MainThreadContext = null;
            stub.GenerateResponseStreaming("hola", _ => { }, full => done.SetResult(full));
            StringAssert.StartsWith("Hola, soy Gemma", await done.Task);
        }
    }
}
