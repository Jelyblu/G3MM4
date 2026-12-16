using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    /// <summary>
    /// A cancel must free the engine at once without ever dropping an Ollama connection mid-answer
    /// (that can hang Ollama 0.40.19's runner until the model unloads).
    /// </summary>
    public class OllamaCancelTests
    {
        public class Answer
        {
            public string answer;
            public float confidence;
        }

        private static async Task<OllamaEngineCore> Engine(FakeOllamaServer server)
        {
            var engine = new OllamaEngineCore { OllamaUrl = server.Url, MainThreadContext = null, TimeoutSeconds = 10 };
            await engine.LoadModelAsync("unused", InferenceConfig.Default);
            return engine;
        }

        private static Task<string> Stream(OllamaEngineCore engine, CancellationToken ct, Action<string> onToken = null)
        {
            var done = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            engine.GenerateResponseStreaming("p", t => onToken?.Invoke(t), f => done.TrySetResult(f),
                ex => done.TrySetException(ex), ct);
            return done.Task;
        }

        [Test]
        public async Task MidStreamCancel_FreesTheEngineAndReadsTheAnswerToTheEnd()
        {
            using var server = new FakeOllamaServer();
            var engine = await Engine(server);
            using var cts = new CancellationTokenSource();
            var firstToken = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            int tokensAfterCancel = 0;

            _ = Stream(engine, cts.Token, _ => { if (cts.IsCancellationRequested) tokensAfterCancel++; firstToken.TrySetResult(true); });
            await firstToken.Task;
            cts.Cancel();

            Assert.IsFalse(engine.IsGenerating, "the engine is free as soon as the cancel lands");
            Assert.IsTrue(await server.WaitForCompleted(1));
            Assert.AreEqual(0, server.DroppedAnswers, "the connection must not be dropped mid-answer");
            Assert.AreEqual(0, tokensAfterCancel);

            StringAssert.StartsWith("t0 t1 ", await Stream(engine, CancellationToken.None));
        }

        [Test]
        public async Task CancelJustAfterStart_NeverDropsAConnection()
        {
            using var server = new FakeOllamaServer { Chunks = 5, ChunkDelayMs = 5 };
            var engine = await Engine(server);
            int started = 0;
            for (int i = 0; i < 20; i++)
            {
                using var cts = new CancellationTokenSource();
                _ = Stream(engine, cts.Token);
                await Task.Delay(i % 4 * 5);
                cts.Cancel();
                Assert.IsFalse(engine.IsGenerating);
                started++;
            }

            Assert.AreEqual("t0 t1 t2 t3 t4 ", await Stream(engine, CancellationToken.None));
            Assert.AreEqual(0, server.DroppedAnswers);
            Assert.Greater(started, 0);
        }

        [Test]
        public async Task StructuredCancel_ReturnsAtOnceAndLetsTheAnswerFinish()
        {
            using var server = new FakeOllamaServer { Chunks = 20, ChunkDelayMs = 10 };
            var engine = await Engine(server);
            using var cts = new CancellationTokenSource();

            var call = engine.GenerateStructuredAsync<Answer>("p", "{}", cts.Token);
            await Task.Delay(30);
            cts.Cancel();

            Assert.CatchAsync<OperationCanceledException>(async () => await call);
            Assert.IsFalse(engine.IsGenerating);
            Assert.IsTrue(await server.WaitForCompleted(1));
            Assert.AreEqual(0, server.DroppedAnswers);
            Assert.AreEqual("yes", (await engine.GenerateStructuredAsync<Answer>("p", "{}")).answer);
        }

        [Test]
        public void Handler_DoesNotDrainHalfReadAnswersInTheBackground()
        {
            using var handler = OllamaHttp.CreateHandler();
            Assert.AreEqual(TimeSpan.Zero, handler.ResponseDrainTimeout);
            Assert.AreEqual(0, handler.MaxResponseDrainSize);
        }

        [Test]
        public void StreamReader_StopsTokensOnCancelButReadsEveryLine()
        {
            var lines = "{\"response\":\"a\",\"done\":false}\n{\"response\":\"b\",\"done\":false}\n" +
                        "{\"response\":\"c\",\"done\":false}\n{\"response\":\"\",\"done\":true}\n";
            var reader = new StringReader(lines);
            using var cts = new CancellationTokenSource();
            var seen = "";

            Assert.Throws<OperationCanceledException>(() =>
                OllamaStreamReader.ReadAll(reader, t => { seen += t; cts.Cancel(); }, cts.Token));
            Assert.AreEqual("a", seen);
            Assert.AreEqual(-1, reader.Peek(), "the rest of the answer is still consumed");
        }

        [Test]
        public void StreamReader_ReturnsTheWholeAnswer()
        {
            var reader = new StringReader("{\"response\":\"Hi \",\"done\":false}\n\n{\"response\":\"there\",\"done\":true}\n");
            Assert.AreEqual("Hi there", OllamaStreamReader.ReadAll(reader, null, CancellationToken.None));
        }

        [Test]
        public async Task AwaitOrAbandon_ThrowsOnCancelWhileTheWorkRuns()
        {
            var work = new TaskCompletionSource<int>();
            using var cts = new CancellationTokenSource();
            var wait = OllamaHttp.AwaitOrAbandon(work.Task, cts.Token);
            cts.Cancel();
            Assert.CatchAsync<OperationCanceledException>(async () => await wait);
            work.SetException(new IOException("late failure is discarded"));
            Assert.AreEqual(5, await OllamaHttp.AwaitOrAbandon(Task.FromResult(5), CancellationToken.None));
        }
    }
}
