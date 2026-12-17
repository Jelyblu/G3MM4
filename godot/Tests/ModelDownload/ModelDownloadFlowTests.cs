using G3MM4.ModelDownload;
using NUnit.Framework;
using NUnit.Framework.Legacy;

namespace G3MM4.Tests.ModelDownload
{
    public class ModelDownloadFlowTests
    {
        [Test]
        public void An_installed_model_hides_everything()
        {
            var flow = new ModelDownloadFlow();
            Assert.AreEqual(ModelDownloadCommand.None, flow.Launch(installed: true, hasPartial: false, paused: false));
            Assert.AreEqual(ModelDownloadScreen.Hidden, flow.Screen);
            Assert.IsTrue(flow.AllowCase(installed: true));
        }

        [Test]
        public void First_launch_asks_before_downloading()
        {
            var flow = new ModelDownloadFlow();
            flow.Launch(false, false, false);
            Assert.AreEqual(ModelDownloadScreen.Confirm, flow.Screen);
            Assert.AreEqual(ModelDownloadButton.Download, flow.Primary);
            Assert.AreEqual(ModelDownloadButton.Later, flow.Secondary);
            Assert.AreEqual(ModelDownloadCommand.Start, flow.PressPrimary());
            flow.SpaceChecked(enough: true);
            Assert.AreEqual(ModelDownloadScreen.Transfer, flow.Screen);
        }

        [Test]
        public void A_partial_resumes_on_its_own_unless_the_player_paused_it()
        {
            Assert.AreEqual(ModelDownloadCommand.Start, new ModelDownloadFlow().Launch(false, hasPartial: true, paused: false));
            var paused = new ModelDownloadFlow();
            Assert.AreEqual(ModelDownloadCommand.None, paused.Launch(false, hasPartial: true, paused: true));
            Assert.AreEqual(ModelDownloadScreen.Paused, paused.Screen);
            Assert.AreEqual(ModelDownloadButton.Resume, paused.Primary);
        }

        [Test]
        public void Not_enough_space_offers_to_check_again()
        {
            var flow = new ModelDownloadFlow();
            flow.Launch(false, false, false);
            flow.PressPrimary();
            flow.SpaceChecked(enough: false);
            Assert.AreEqual(ModelDownloadScreen.NoSpace, flow.Screen);
            Assert.AreEqual(ModelDownloadButton.CheckAgain, flow.Primary);
            Assert.AreEqual(ModelDownloadCommand.Start, flow.PressPrimary());
        }

        [Test]
        public void Pause_cancel_and_later()
        {
            var flow = new ModelDownloadFlow();
            flow.Launch(false, false, false);
            flow.PressPrimary();
            flow.SpaceChecked(true);
            Assert.AreEqual(ModelDownloadCommand.Pause, flow.PressPrimary());
            Assert.AreEqual(ModelDownloadScreen.Paused, flow.Screen);
            Assert.AreEqual(ModelDownloadCommand.Start, flow.PressPrimary());
            flow.SpaceChecked(true);
            Assert.AreEqual(ModelDownloadCommand.Cancel, flow.PressSecondary());
            Assert.AreEqual(ModelDownloadScreen.Confirm, flow.Screen);
            Assert.AreEqual(ModelDownloadCommand.Close, flow.PressSecondary());
            Assert.AreEqual(ModelDownloadScreen.Hidden, flow.Screen);
        }

        [Test]
        public void Downloader_phases_drive_the_screen()
        {
            var flow = new ModelDownloadFlow();
            flow.DownloaderChanged(ModelDownloadPhase.WaitingToRetry);
            Assert.AreEqual(ModelDownloadScreen.Transfer, flow.Screen);
            flow.DownloaderChanged(ModelDownloadPhase.Verifying);
            Assert.AreEqual(ModelDownloadScreen.Verifying, flow.Screen);
            Assert.AreEqual(ModelDownloadButton.None, flow.Primary);
            flow.DownloaderChanged(ModelDownloadPhase.Failed);
            Assert.AreEqual(ModelDownloadButton.Retry, flow.Primary);
            flow.DownloaderChanged(ModelDownloadPhase.Completed);
            Assert.AreEqual(ModelDownloadButton.Continue, flow.Primary);
            Assert.AreEqual(ModelDownloadCommand.Close, flow.PressPrimary());
        }

        [Test]
        public void The_gate_opens_the_panel_and_refuses_the_case()
        {
            var flow = new ModelDownloadFlow();
            flow.Launch(false, false, false);
            flow.PressSecondary();
            Assert.IsFalse(flow.AllowCase(installed: false));
            Assert.IsTrue(flow.OpenedByGate);
            Assert.AreEqual(ModelDownloadScreen.Confirm, flow.Screen);
        }

        [TestCase(2_481_831_936L, "2,5 GB")]
        [TestCase(812_400_000L, "812 MB")]
        [TestCase(1_500L, "2 KB")]
        public void Sizes(long bytes, string text) => Assert.AreEqual(text, ModelDownloadFormat.Size(bytes));

        [Test]
        public void Progress_speed_time_and_percent()
        {
            Assert.AreEqual("812 / 2.482 MB", ModelDownloadFormat.Progress(812_999_999, 2_481_831_936));
            Assert.AreEqual("3,4 MB/s", ModelDownloadFormat.Speed(3_400_000));
            Assert.AreEqual("850 KB/s", ModelDownloadFormat.Speed(850_000));
            Assert.AreEqual("—", ModelDownloadFormat.Speed(-1));
            var words = new TimeLeftWords { Unknown = "calculando…", UnderMinute = "menos de 1 min", Minutes = "{M} min", Hours = "{H} h {MM} min" };
            Assert.AreEqual("calculando…", ModelDownloadFormat.TimeLeft(-1, words));
            Assert.AreEqual("menos de 1 min", ModelDownloadFormat.TimeLeft(30, words));
            Assert.AreEqual("9 min", ModelDownloadFormat.TimeLeft(500, words));
            Assert.AreEqual("1 h 05 min", ModelDownloadFormat.TimeLeft(3900, words));
            Assert.AreEqual("32 %", ModelDownloadFormat.Percent(0.329f));
        }

        [Test]
        public void Rate_meter_uses_a_sliding_window()
        {
            var meter = new TransferRateMeter(windowSeconds: 2);
            meter.Add(0, 0);
            Assert.AreEqual(-1, meter.BytesPerSecond);
            meter.Add(1, 1000);
            Assert.AreEqual(1000, meter.BytesPerSecond, 1e-6);
            meter.Add(10, 1000);
            meter.Add(11, 5000);
            Assert.AreEqual(4000, meter.BytesPerSecond, 1e-6);
            Assert.AreEqual(2, meter.EtaSeconds(8000), 1e-6);
            meter.Reset();
            Assert.AreEqual(-1, meter.EtaSeconds(8000));
        }
    }
}
