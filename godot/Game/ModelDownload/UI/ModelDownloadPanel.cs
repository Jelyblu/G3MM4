using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Game.Inference;
using G3MM4.Game.Shared;
using G3MM4.ModelDownload;
using Godot;

namespace G3MM4.Game.ModelDownload.UI
{
    /// <summary>
    /// First-launch download of the on-device model, as a window over the Lobby. On the phone it
    /// opens by itself while the model is missing, and <see cref="AllowsEnteringCase"/> keeps the
    /// player out of a case until it is installed. Off the phone (Ollama) it never shows, unless
    /// <see cref="ForceOnDesktop"/> is set for a debug run. The download runs on a worker thread
    /// (<see cref="ModelDownloader"/>); this node polls its snapshot each frame.
    /// </summary>
    [GlobalClass]
    public partial class ModelDownloadPanel : Control
    {
        private readonly ModelDownloadFlow _flow = new ModelDownloadFlow();
        private ModelFiles _files;
        private ModelDownloader _downloader;
        private CancellationTokenSource _cts;
        private Task<ModelDownloadPhase> _task;
        private ModelDownloadCommand _afterStop;
        private bool _keptScreenOn;
        private long _freeBytes = -1, _neededBytes;
        private string _crash;
        private double _sinceRender;

        /// <summary>True on the phone, or in a debug run that forces the download.</summary>
        public bool IsActive => ModelStorage.OnDevice || ForceOnDesktop;
        public ModelDownloadScreen Screen => _flow.Screen;
        public ModelDownloadSnapshot Snapshot => _downloader?.Snapshot ?? ModelDownloadSnapshot.Idle;
        public bool IsRunning => _task != null;
        public ModelFiles Files => _files;
        public bool IsInstalled => _files != null && _files.IsInstalled(Config.SizeBytes);

        public override void _EnterTree()
        {
            if (PrimaryButton != null) PrimaryButton.Pressed += OnPrimary;
            if (SecondaryButton != null) SecondaryButton.Pressed += OnSecondary;
        }

        public override void _ExitTree()
        {
            if (PrimaryButton != null) PrimaryButton.Pressed -= OnPrimary;
            if (SecondaryButton != null) SecondaryButton.Pressed -= OnSecondary;
            // Leaving the scene stops the transfer; the partial stays and the next launch resumes it.
            // A short wait so the worker is not still writing when the game shuts down.
            _cts?.Cancel();
            try { _task?.Wait(TimeSpan.FromSeconds(2)); }
            catch (AggregateException) { /* cancelled or crashed: either way it has stopped */ }
            RestoreScreenKeepOn();
        }

        public override void _Ready()
        {
            RequiredWire.Check(this, Config, nameof(Config));
            RequiredWire.Check(this, Texts, nameof(Texts));
            Launch();
        }

        /// <summary>Looks at the files on disk and picks the first screen (the check scene calls it again).</summary>
        public void Launch()
        {
            if (!IsActive || Config == null) { Visible = false; SetProcess(false); return; }
            _files = new ModelFiles(ModelStorage.BaseDir(DesktopDir), Config.RelativePath);
            Execute(_flow.Launch(IsInstalled, _files.HasPartial, _files.IsPaused));
            Render();
        }

        /// <summary>The Lobby asks before entering a case. False opens this window with the reason.</summary>
        public bool AllowsEnteringCase()
        {
            if (!IsActive || Config == null) return true;
            bool allowed = _flow.AllowCase(IsInstalled);
            Render();
            return allowed;
        }

        public void PressPrimary() => OnPrimary();
        public void PressSecondary() => OnSecondary();

        private void OnPrimary() => Execute(_flow.PressPrimary());
        private void OnSecondary() => Execute(_flow.PressSecondary());

        private void Execute(ModelDownloadCommand command)
        {
            switch (command)
            {
                case ModelDownloadCommand.Start: Start(); break;
                case ModelDownloadCommand.Pause:
                case ModelDownloadCommand.Cancel: Stop(command); break;
            }
            Render();
        }

        private void Start()
        {
            if (_task != null) return;
            _crash = null;
            if (IsInstalled) { _flow.DownloaderChanged(ModelDownloadPhase.Completed); return; }
            _freeBytes = ModelStorage.FreeBytes(_files.Directory);
            _neededBytes = ModelFiles.BytesNeeded(Config.SizeBytes, _files.PartBytes, Config.FreeSpaceMarginBytes);
            bool enough = _freeBytes < 0 || _freeBytes >= _neededBytes;
            _flow.SpaceChecked(enough);
            if (!enough) return;

            _downloader = new ModelDownloader(Config, _files, new GodotRangeHttpSource());
            _cts = new CancellationTokenSource();
            var downloader = _downloader;
            var token = _cts.Token;
            _task = Task.Run(() => downloader.Run(token), token);
            _afterStop = ModelDownloadCommand.None;
            KeepScreenOn();
            SetProcess(true);
        }

        // The worker stops at its next chunk; the file is touched only once it has.
        private void Stop(ModelDownloadCommand why)
        {
            if (_task == null)
            {
                Apply(why);
                return;
            }
            _afterStop = why;
            _cts.Cancel();
        }

        public override void _Process(double delta)
        {
            if (_task == null) { SetProcess(false); return; }
            if (!_task.IsCompleted)
            {
                if (_afterStop == ModelDownloadCommand.None) _flow.DownloaderChanged(Snapshot.Phase);
                // Ten times a second is enough for the labels and spares a string per frame.
                if ((_sinceRender += delta) < 0.1) return;
                _sinceRender = 0;
                Render();
                return;
            }

            bool faulted = _task.IsFaulted;
            if (faulted)
            {
                var error = _task.Exception?.GetBaseException();
                _crash = $"{error?.GetType().Name}: {error?.Message}";
                GD.PushError($"[ModelDownloadPanel] Download crashed: {error}");
            }
            _task = null;
            _cts.Dispose();
            _cts = null;
            RestoreScreenKeepOn();
            // A pause or cancel that landed just after the last byte: the model is installed anyway.
            if (IsInstalled) _flow.DownloaderChanged(ModelDownloadPhase.Completed);
            else if (_afterStop != ModelDownloadCommand.None) Apply(_afterStop);
            else _flow.DownloaderChanged(faulted ? ModelDownloadPhase.Failed : Snapshot.Phase);
            _afterStop = ModelDownloadCommand.None;
            // The model starts loading the moment it lands, not when the player enters a case.
            if (IsInstalled) OnDeviceModel.Resolve(this)?.Preload();
            Render();
        }

        private void Apply(ModelDownloadCommand stopped)
        {
            if (stopped == ModelDownloadCommand.Pause) _files.SetPaused(true);
            else if (stopped == ModelDownloadCommand.Cancel) _files.DeletePartial();
        }

        private void KeepScreenOn()
        {
            if (_keptScreenOn) return;
            _keptScreenOn = !DisplayServer.ScreenIsKeptOn();
            if (_keptScreenOn) DisplayServer.ScreenSetKeepOn(true);
        }

        private void RestoreScreenKeepOn()
        {
            if (!_keptScreenOn) return;
            _keptScreenOn = false;
            DisplayServer.ScreenSetKeepOn(false);
        }
    }
}
