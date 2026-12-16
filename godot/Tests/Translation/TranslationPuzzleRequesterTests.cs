using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Translation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>Retry loop of <c>TranslationPuzzleRequester</c> against a scripted engine.</summary>
    public class TranslationPuzzleRequesterTests
    {
        [Test]
        public async Task Request_RetriesWithReminder_ThenParses()
        {
            var engine = new ScriptedEngine("no tags here\nsecond line", "TRANSLATION=Hola mundo.\nDISTRACTORS=adiós");
            var requester = new TranslationPuzzleRequester(engine, TranslationTopicTag.Street, TranslationDifficulty.Easy);

            var puzzle = await requester.RequestAsync("", CancellationToken.None);

            CollectionAssert.AreEqual(new[] { "Hola", "mundo." }, puzzle.correct_words);
            Assert.AreEqual(2, engine.Prompts.Count);
            StringAssert.Contains("Previous attempt failed", engine.Prompts[1]);
        }

        [Test]
        public async Task Request_SpanishSource_UsesFromSpanishPrompt()
        {
            var engine = new ScriptedEngine("TRANSLATION=Where were you?\nDISTRACTORS=was");
            var requester = new TranslationPuzzleRequester(engine, TranslationTopicTag.Street, TranslationDifficulty.Easy,
                direction: TranslationDirection.SpanishToEnglish);

            var puzzle = await requester.RequestAsync("¿Dónde estabas?", CancellationToken.None);

            StringAssert.Contains("Spanish: ¿Dónde estabas?", engine.Prompts[0]);
            Assert.AreEqual("¿Dónde estabas?", puzzle.source_text);
        }

        [Test]
        public void Request_GivesUpAfterMaxAttempts()
        {
            var engine = new ScriptedEngine("x\ny", "x\ny", "x\ny");
            var requester = new TranslationPuzzleRequester(engine, TranslationTopicTag.Street, TranslationDifficulty.Easy);
            Assert.ThrowsAsync<FormatException>(() => requester.RequestAsync(null, CancellationToken.None));
            Assert.AreEqual(3, engine.Prompts.Count);
        }

        private sealed class ScriptedEngine : IInferenceEngine
        {
            private readonly Queue<string> _replies;
            public ScriptedEngine(params string[] replies) => _replies = new Queue<string>(replies);
            public List<string> Prompts { get; } = new();

            public Task<string> GenerateResponseAsync(string prompt, CancellationToken ct = default)
            {
                Prompts.Add(prompt);
                return Task.FromResult(_replies.Dequeue());
            }

            public ModelLoadState State => ModelLoadState.Ready;
            public bool IsGenerating => false;
            public string LastError => null;
            public Task LoadModelAsync(string modelFileName, InferenceConfig config, IProgress<float> progress = null,
                CancellationToken ct = default) => Task.CompletedTask;
            public void UnloadModel() { }
            public void GenerateResponseStreaming(string prompt, Action<string> onToken, Action<string> onComplete = null,
                Action<Exception> onError = null, CancellationToken ct = default) => throw new NotSupportedException();
            public void ResetSession() { }
            public Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct = default) =>
                throw new NotSupportedException();
            public void Dispose() { }
        }
    }
}
