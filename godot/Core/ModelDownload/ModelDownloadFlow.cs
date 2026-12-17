namespace G3MM4.ModelDownload
{
    public enum ModelDownloadScreen
    {
        Hidden,
        /// <summary>Explains the download, its size and Wi-Fi; DESCARGAR / MÁS TARDE.</summary>
        Confirm,
        NoSpace,
        /// <summary>Connecting, downloading or waiting to retry; PAUSAR / CANCELAR.</summary>
        Transfer,
        Paused,
        Verifying,
        Failed,
        Done
    }

    /// <summary>What a button press asks the Godot side to do.</summary>
    public enum ModelDownloadCommand
    {
        None,
        /// <summary>Check free space, then run the downloader.</summary>
        Start,
        /// <summary>Stop the downloader, keep the partial, leave the pause marker.</summary>
        Pause,
        /// <summary>Stop the downloader and delete the partial.</summary>
        Cancel,
        /// <summary>Hide the panel.</summary>
        Close
    }

    /// <summary>The button roles a screen shows; the view maps them to labels.</summary>
    public enum ModelDownloadButton { None, Download, Later, Pause, Cancel, Resume, Retry, CheckAgain, Continue }

    /// <summary>
    /// Which screen the download panel shows and what each button does. Two buttons per screen:
    /// a primary (right) and a secondary (left), as in the Lobby's other windows.
    /// </summary>
    public sealed class ModelDownloadFlow
    {
        public ModelDownloadScreen Screen { get; private set; } = ModelDownloadScreen.Hidden;

        /// <summary>True when the player tried to enter a case without the model.</summary>
        public bool OpenedByGate { get; private set; }

        /// <summary>Screen at launch. A partial without the pause marker resumes on its own: the player already agreed.</summary>
        public ModelDownloadCommand Launch(bool installed, bool hasPartial, bool paused)
        {
            OpenedByGate = false;
            if (installed) { Screen = ModelDownloadScreen.Hidden; return ModelDownloadCommand.None; }
            if (hasPartial && !paused) return ModelDownloadCommand.Start;
            Screen = hasPartial ? ModelDownloadScreen.Paused : ModelDownloadScreen.Confirm;
            return ModelDownloadCommand.None;
        }

        /// <summary>The player asked to enter a case. True lets them in.</summary>
        public bool AllowCase(bool installed)
        {
            if (installed) return true;
            OpenedByGate = true;
            if (Screen == ModelDownloadScreen.Hidden) Screen = ModelDownloadScreen.Confirm;
            return false;
        }

        /// <summary>Result of the free-space check that precedes every start.</summary>
        public void SpaceChecked(bool enough) =>
            Screen = enough ? ModelDownloadScreen.Transfer : ModelDownloadScreen.NoSpace;

        public void DownloaderChanged(ModelDownloadPhase phase)
        {
            switch (phase)
            {
                case ModelDownloadPhase.Connecting:
                case ModelDownloadPhase.Downloading:
                case ModelDownloadPhase.WaitingToRetry: Screen = ModelDownloadScreen.Transfer; break;
                case ModelDownloadPhase.Verifying: Screen = ModelDownloadScreen.Verifying; break;
                case ModelDownloadPhase.Completed: Screen = ModelDownloadScreen.Done; OpenedByGate = false; break;
                case ModelDownloadPhase.Failed: Screen = ModelDownloadScreen.Failed; break;
            }
        }

        public ModelDownloadButton Primary => Screen switch
        {
            ModelDownloadScreen.Confirm => ModelDownloadButton.Download,
            ModelDownloadScreen.NoSpace => ModelDownloadButton.CheckAgain,
            ModelDownloadScreen.Transfer => ModelDownloadButton.Pause,
            ModelDownloadScreen.Paused => ModelDownloadButton.Resume,
            ModelDownloadScreen.Failed => ModelDownloadButton.Retry,
            ModelDownloadScreen.Done => ModelDownloadButton.Continue,
            _ => ModelDownloadButton.None
        };

        public ModelDownloadButton Secondary => Screen switch
        {
            ModelDownloadScreen.Confirm or ModelDownloadScreen.NoSpace
                or ModelDownloadScreen.Paused or ModelDownloadScreen.Failed => ModelDownloadButton.Later,
            ModelDownloadScreen.Transfer => ModelDownloadButton.Cancel,
            _ => ModelDownloadButton.None
        };

        public ModelDownloadCommand PressPrimary()
        {
            switch (Primary)
            {
                case ModelDownloadButton.Download:
                case ModelDownloadButton.CheckAgain:
                case ModelDownloadButton.Resume:
                case ModelDownloadButton.Retry: return ModelDownloadCommand.Start;
                case ModelDownloadButton.Pause: Screen = ModelDownloadScreen.Paused; return ModelDownloadCommand.Pause;
                case ModelDownloadButton.Continue: return Close();
                default: return ModelDownloadCommand.None;
            }
        }

        public ModelDownloadCommand PressSecondary()
        {
            switch (Secondary)
            {
                case ModelDownloadButton.Later: return Close();
                case ModelDownloadButton.Cancel: Screen = ModelDownloadScreen.Confirm; return ModelDownloadCommand.Cancel;
                default: return ModelDownloadCommand.None;
            }
        }

        private ModelDownloadCommand Close()
        {
            Screen = ModelDownloadScreen.Hidden;
            OpenedByGate = false;
            return ModelDownloadCommand.Close;
        }
    }
}
