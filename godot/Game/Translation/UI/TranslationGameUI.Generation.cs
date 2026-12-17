using System;
using System.Threading;
using System.Threading.Tasks;
using G3MM4.Inference;
using G3MM4.Translation;
using Godot;

namespace G3MM4.Game.Translation.UI
{
    /// <summary>
    /// Asking the model for a puzzle. Every request gets a serial; a reply whose serial is no
    /// longer current (the decoder was closed or another request replaced it) is dropped,
    /// because the engine call cannot be cancelled once it runs.
    /// </summary>
    public partial class TranslationGameUI
    {
        private readonly record struct PendingRequest(string Source, TranslationDirection Direction);

        private int _request;
        private PendingRequest? _pending;
        private bool _waitingShown;

        private void OnNewPuzzle()
        {
            if (!_round.CanRequestNew) return;
            Request(null, TranslationDirection.EnglishToSpanish);
        }

        private void Request(string sourceText, TranslationDirection direction)
        {
            _request++;
            _cts?.Cancel();
            _tracer.Stop();
            _board.Clear();
            _round.BeginLoading();
            _view.ShowLoading();
            _waitingShown = false;
            _pending = new PendingRequest(sourceText, direction);
            TryStartPending();
        }

        private void TryStartPending()
        {
            if (_pending is not PendingRequest next) return;
            var state = _engine?.State ?? ModelLoadState.Unloaded;
            if (state == ModelLoadState.Ready && !_engine.IsGenerating)
            {
                _pending = null;
                _ = Generate(next);
            }
            else if (state == ModelLoadState.Ready || state == ModelLoadState.Loading)
            {
                if (_waitingShown) return;
                _waitingShown = true;
                _view.SetStatus("Señal entrante · el cuervo atiende otro enlace", TranslationLabels.Cyan);
            }
            else
            {
                _pending = null;
                _round.LoadFailed();
                _view.ShowLoadFailed("El motor de lenguaje no está disponible. Prueba con NUEVA SEÑAL más tarde.");
            }
        }

        private async Task Generate(PendingRequest next)
        {
            int request = _request;
            _direction = next.Direction;
            _view.ShowLoading();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();

            try
            {
                var requester = new TranslationPuzzleRequester(
                    _engine, Topic, Difficulty, maxAttempts: 3,
                    freeGenerationOverride: FreeGenerationPromptOverride,
                    fromSourceOverride: FromSourcePromptOverride,
                    direction: next.Direction);
                var puzzle = await requester.RequestAsync(next.Source, _cts.Token);
                if (!IsInstanceValid(this) || request != _request) return;
                if (!_round.Start(puzzle))
                {
                    _round.LoadFailed();
                    _view.ShowLoadFailed("La señal llegó vacía. Prueba con NUEVA SEÑAL.");
                    return;
                }
                ShowPuzzle(puzzle);
            }
            catch (OperationCanceledException)
            {
                if (IsInstanceValid(this) && request == _request) FailRequest();
            }
            catch (Exception ex)
            {
                if (!IsInstanceValid(this)) return;
                GD.PushError($"[TranslationGameUI] {ex.Message}");
                if (request == _request) FailRequest();
            }
        }

        // The technical reason goes to the log; G3MM4's UI speaks Spanish (GDD §3).
        private void FailRequest()
        {
            _round.LoadFailed();
            _view.ShowLoadFailed("No se pudo interceptar la señal. Prueba con NUEVA SEÑAL.");
        }

        private void ShowPuzzle(TranslationPuzzle puzzle)
        {
            _board.Clear();
            _view.ShowPuzzle(puzzle, _direction);
            _tracer.StartCountdown(GetTimeLimit());
            _board.Show(puzzle);
            LayoutFrame?.Refit();
            _view.SetCheckEnabled(true);
        }

        private float GetTimeLimit() => Difficulty switch
        {
            TranslationDifficulty.Easy => BaseTimeLimit * 1.5f,
            TranslationDifficulty.Medium => BaseTimeLimit,
            TranslationDifficulty.Hard => BaseTimeLimit * 0.7f,
            _ => BaseTimeLimit
        };
    }
}
