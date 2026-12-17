using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Translation.UI;
using G3MM4.Translation;

namespace G3MM4.Game.Translation.Diagnostics
{
    /// <summary>The waiting line in the signal box: shown on every frame of a request, gone with its end.</summary>
    public partial class DecoderFromCardCheck
    {
        private static bool Waiting(TranslationGameUI decoder) =>
            decoder.SignalWaiting.Visible && decoder.WaitingDimmed.All(c => c.Modulate.A < 0.99f);

        private static bool NotWaiting(TranslationGameUI decoder) =>
            !decoder.SignalWaiting.Visible && decoder.WaitingDimmed.All(c => c.Modulate.A >= 0.99f);

        /// <summary>
        /// Waits for a puzzle, counting every frame of the wait that shows a loading decoder without its
        /// waiting line: a stale reply (closed or replaced request) arriving mid-wait must not hide it.
        /// </summary>
        private async Task<bool> WaitForPuzzle(TranslationGameUI decoder, string what)
        {
            int loading = 0, unshown = 0;
            bool arrived = await WaitUntil(() =>
            {
                if (decoder.Phase != TranslationDecoderPhase.Loading) return decoder.Phase == TranslationDecoderPhase.Solving;
                loading++;
                if (!Waiting(decoder)) unshown++;
                return false;
            });
            if (!arrived) return false;
            Check(unshown == 0, $"{what}: the waiting line shows and the board dims on every frame of the wait ({loading} frames, {unshown} without)");
            Check(NotWaiting(decoder), $"{what}: the puzzle hides the waiting line and lights the board");
            return true;
        }
    }
}
