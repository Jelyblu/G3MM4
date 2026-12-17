using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Tests.Support;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.Inference
{
    public class ModelLoadStatusTextTests
    {
        private sealed class Texts : IModelLoadTexts
        {
            public string Searching => "buscando";
            public string StartingEngine => "motor {BACKEND}";
            public string LoadingModel => "cargando {BACKEND} {TIME}";
            public string Ready => "listo {BACKEND} {TIME}";
            public string Failed => "falló";
            public string TimedOut => "sin respuesta en {MINUTES} min";
            public string LoadingHint => "paciencia";
            public string FallbackNote => "GPU falló ({ERROR})";
            public string FailedHint => "motivo: {ERROR}";
            public string WaitingWhileLoading => "aún carga {TIME}";
            public string WaitingAfterFailure => "caído";
            public string TimedOutGpu => "gpu colgada";
            public string Held => "en espera";
            public string NotInstalled => "no instalado";
            public string WaitingNotInstalled => "falta el modelo";
        }

        [TestCase(0, "0:00")]
        [TestCase(7.9, "0:07")]
        [TestCase(83, "1:23")]
        [TestCase(725, "12:05")]
        [TestCase(3723, "1:02:03")]
        [TestCase(-5, "0:00")]
        public void Elapsed_is_minutes_and_seconds(double seconds, string expected) =>
            Assert.AreEqual(expected, ModelLoadStatusText.Elapsed(TimeSpan.FromSeconds(seconds)));

        [Test]
        public void Lines_follow_the_load()
        {
            var llm = new ScriptedOnDeviceLlm();
            var core = new OnDeviceEngineCore(llm) { MainThreadContext = null, ModelPathResolver = (p, pr, ct) => Task.FromResult(p) };
            var clock = new FakeClock();
            var loader = new OnDeviceModelLoader(core, clock.Read, TimeSpan.FromMinutes(5));
            var texts = new Texts();

            Assert.IsNull(ModelLoadStatusText.WaitingCaption(texts, loader), "idle (desktop): nothing to say");
            loader.Start("m", InferenceConfig.Default, new[] { AccelerationBackend.GPU, AccelerationBackend.CPU });
            Assert.AreEqual("buscando", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("paciencia", ModelLoadStatusText.Detail(texts, loader));
            loader.ReportNativeStage(OnDeviceLoadStage.LoadingModel);
            clock.Advance(65);
            Assert.AreEqual("cargando GPU 1:05", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("aún carga 1:05", ModelLoadStatusText.WaitingCaption(texts, loader));

            clock.Advance(240);
            loader.Tick();
            Assert.AreEqual("gpu colgada", ModelLoadStatusText.StageLine(texts, loader), "a GPU load that hangs: only a restart frees the plugin");
            StringAssert.StartsWith("motivo: ", ModelLoadStatusText.Detail(texts, loader));
            Assert.AreEqual("caído", ModelLoadStatusText.WaitingCaption(texts, loader));

            loader.Rearm();
            llm.Finish();
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (loader.Stage != OnDeviceLoadStage.Ready && DateTime.UtcNow < deadline) { loader.Tick(); Thread.Sleep(2); }
            Assert.AreEqual("listo GPU 5:05", ModelLoadStatusText.StageLine(texts, loader));
            Assert.IsNull(ModelLoadStatusText.WaitingCaption(texts, loader));
            Assert.AreEqual("", ModelLoadStatusText.Detail(texts, loader));
            loader.Notice = "aviso";
            Assert.AreEqual("aviso", ModelLoadStatusText.Detail(texts, loader), "a notice shows even when ready");
        }

        [Test]
        public void Held_and_not_installed_have_their_own_lines()
        {
            var llm = new ScriptedOnDeviceLlm();
            bool missing = true;
            var core = new OnDeviceEngineCore(llm)
            {
                MainThreadContext = null,
                ModelPathResolver = (p, pr, ct) => missing ? throw new System.IO.FileNotFoundException("no", p) : Task.FromResult(p)
            };
            var loader = new OnDeviceModelLoader(core, new FakeClock().Read, TimeSpan.FromMinutes(5));
            var texts = new Texts();

            loader.Start("m", InferenceConfig.Default, new[] { AccelerationBackend.CPU });
            var deadline = DateTime.UtcNow.AddSeconds(5);
            while (loader.IsBusy && DateTime.UtcNow < deadline) { loader.Tick(); Thread.Sleep(2); }
            Assert.AreEqual(OnDeviceLoadStage.NotInstalled, loader.Stage);
            Assert.AreEqual("no instalado", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("falta el modelo", ModelLoadStatusText.WaitingCaption(texts, loader), "a request says the model is missing, not that it is loading");

            loader.Hold("2 launches died");
            Assert.AreEqual(OnDeviceLoadFailure.Held, loader.Failure);
            Assert.AreEqual("en espera", ModelLoadStatusText.StageLine(texts, loader));
            Assert.AreEqual("", ModelLoadStatusText.Detail(texts, loader));
            Assert.AreEqual("caído", ModelLoadStatusText.WaitingCaption(texts, loader));
            Assert.IsTrue(loader.WouldStart, "REINTENTAR can still load");
            missing = false;
        }
    }
}
