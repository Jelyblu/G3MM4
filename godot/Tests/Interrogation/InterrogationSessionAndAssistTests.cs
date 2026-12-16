using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Interrogation;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests
{
    /// <summary>
    /// New tests for Core pieces Unity left untested: the session resetter's
    /// guardrails, the assist requester's retry, the status line, the
    /// difficulty session and the response DTO parsing.
    /// </summary>
    public class InterrogationSessionAndAssistTests
    {
        [Test]
        public void Resetter_ResetsOncePerEncounter()
        {
            var engine = new FakeEngine();
            var resetter = new InterrogationSessionResetter(true);

            Assert.IsTrue(resetter.EnsureReset(engine, null));
            Assert.IsTrue(resetter.EnsureReset(engine, null));
            Assert.AreEqual(1, engine.Resets);

            resetter.MarkNewEncounter();
            Assert.IsTrue(resetter.EnsureReset(engine, null));
            Assert.AreEqual(2, engine.Resets);
        }

        [Test]
        public void Resetter_ReportsWhenEngineIsBusyOrLoading()
        {
            var resetter = new InterrogationSessionResetter(true);
            string blocked = null;

            Assert.IsFalse(resetter.EnsureReset(new FakeEngine { State = ModelLoadState.Loading }, m => blocked = m));
            Assert.AreEqual("Cannot clear model context while engine is Loading. Wait for it to finish loading.", blocked);
            Assert.IsFalse(resetter.EnsureReset(new FakeEngine { IsGenerating = true }, m => blocked = m));
            Assert.AreEqual("Cannot clear model context while a response is still generating.", blocked);
            Assert.IsFalse(resetter.EnsureReset(null, m => blocked = m));
            Assert.AreEqual("Cannot clear model context: inference engine is not configured.", blocked);
        }

        [Test]
        public void Resetter_SilentAttemptLogsNothingWhenDeferred_AndDisabledNeverResets()
        {
            var warnings = new List<string>();
            new InterrogationSessionResetter(true).TryResetSilently(
                new FakeEngine { State = ModelLoadState.Loading }, warnings.Add);
            Assert.IsEmpty(warnings);

            var engine = new FakeEngine();
            var disabled = new InterrogationSessionResetter(false);
            Assert.IsTrue(disabled.EnsureReset(engine, null));
            Assert.AreEqual(0, engine.Resets);
        }

        [Test]
        public async Task AssistRequester_RetriesWithReminder_ThenParses()
        {
            var engine = new FakeEngine("nonsense", "GOOD=Who hired you?\nWRONG1=Who hire you?");
            var requester = new InterrogationAssistRequester(engine);

            var options = await requester.RequestPhrasesAsync("Aegis-7", "", null, CancellationToken.None);

            Assert.AreEqual(2, options.Count);
            Assert.AreEqual(2, engine.Prompts.Count);
            StringAssert.DoesNotContain("did not follow the format", engine.Prompts[0]);
            StringAssert.Contains("Your previous answer did not follow the format.", engine.Prompts[1]);
        }

        [Test]
        public void AssistRequester_GivesUpAfterMaxAttempts()
        {
            var engine = new FakeEngine("x", "y", "z");
            var requester = new InterrogationAssistRequester(engine, 2);
            Assert.ThrowsAsync<FormatException>(() =>
                requester.RequestWordsAsync("Aegis-7", "", null, 10, CancellationToken.None));
            Assert.AreEqual(2, engine.Prompts.Count);
        }

        [Test]
        public void StatusText_FollowsEngineThenEncounterState()
        {
            Assert.AreEqual("Engine: Missing", InterrogationStatusText.Compose(null, false, false, false));
            Assert.AreEqual("Engine: Loading",
                InterrogationStatusText.Compose(new FakeEngine { State = ModelLoadState.Loading }, false, false, false));
            Assert.AreEqual("Engine failed: boom", InterrogationStatusText.Compose(
                new FakeEngine { State = ModelLoadState.Failed, LastError = "boom" }, false, false, false));
            Assert.AreEqual("NPC is thinking...", InterrogationStatusText.Compose(new FakeEngine(), true, false, false));
            Assert.AreEqual("Cooperation maxed: ask anything or exit",
                InterrogationStatusText.Compose(new FakeEngine(), false, true, false));
            Assert.AreEqual("Interrogation failed", InterrogationStatusText.Compose(new FakeEngine(), false, false, true));
            Assert.AreEqual("Type your message in English", InterrogationStatusText.Compose(new FakeEngine(), false, false, false));
        }

        [Test]
        public void DifficultySession_FallsBackUntilTheLobbySetsIt()
        {
            InterrogationDifficultySession.Clear();
            Assert.AreEqual(InterrogationDifficulty.Hard, InterrogationDifficultySession.Resolve(InterrogationDifficulty.Hard));
            InterrogationDifficultySession.Set(InterrogationDifficulty.Easy);
            Assert.AreEqual(InterrogationDifficulty.Easy, InterrogationDifficultySession.Resolve(InterrogationDifficulty.Hard));
            InterrogationDifficultySession.Clear();
        }

        [Test]
        public void Response_ParsesLeniently_LikeJsonUtility()
        {
            var r = LenientJson.FromJson<InterrogationResponse>(
                "{\"npc_dialogue\":\"Access denied.\",\"tension_level\":-0.4,\"extra\":1}");
            Assert.AreEqual("Access denied.", r.npc_dialogue);
            Assert.AreEqual(-0.4f, r.tension_level, 1e-6f);
            Assert.IsNull(r.grammar_feedback);
        }

        private sealed class FakeEngine : IInferenceEngine
        {
            private readonly Queue<string> _replies;
            public FakeEngine(params string[] replies) => _replies = new Queue<string>(replies);
            public List<string> Prompts { get; } = new();
            public int Resets { get; private set; }
            public ModelLoadState State { get; set; } = ModelLoadState.Ready;
            public bool IsGenerating { get; set; }
            public string LastError { get; set; }
            public Task<string> GenerateResponseAsync(string prompt, CancellationToken ct = default)
            {
                Prompts.Add(prompt);
                return Task.FromResult(_replies.Dequeue());
            }
            public void ResetSession() => Resets++;
            public Task LoadModelAsync(string modelFileName, InferenceConfig config, IProgress<float> progress = null,
                CancellationToken ct = default) => Task.CompletedTask;
            public void UnloadModel() { }
            public void GenerateResponseStreaming(string prompt, Action<string> onToken, Action<string> onComplete = null,
                Action<Exception> onError = null, CancellationToken ct = default) => throw new NotSupportedException();
            public Task<T> GenerateStructuredAsync<T>(string prompt, string jsonSchema, CancellationToken ct = default) =>
                throw new NotSupportedException();
            public void Dispose() { }
        }
    }
}
