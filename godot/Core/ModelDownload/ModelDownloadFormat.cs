using System;
using System.Globalization;

namespace G3MM4.ModelDownload
{
    /// <summary>
    /// Spanish sizes, speeds and times for the download screen: decimal comma, dot for thousands,
    /// decimal units (2 481 831 936 bytes read as «2,5 GB», as the phone's storage settings show).
    /// Formatted by hand so it does not depend on the device's culture data.
    /// </summary>
    /// <summary>Words for the time left: {M} minutes, {H} hours, {MM} two-digit minutes.</summary>
    public sealed class TimeLeftWords
    {
        public string Unknown { get; init; } = "";
        public string UnderMinute { get; init; } = "";
        public string Minutes { get; init; } = "{M}";
        public string Hours { get; init; } = "{H}:{MM}";
    }

    public static class ModelDownloadFormat
    {
        private const double Kb = 1000, Mb = 1000 * 1000, Gb = 1000 * 1000 * 1000;

        public static string Size(long bytes)
        {
            if (bytes >= Gb) return Decimal(bytes / Gb) + " GB";
            if (bytes >= Mb) return Thousands((long)Math.Round(bytes / Mb)) + " MB";
            return Thousands((long)Math.Round(Math.Max(0, bytes) / Kb)) + " KB";
        }

        /// <summary>«812 / 2.482 MB»: both in MB so the line does not jump when a unit changes.</summary>
        public static string Progress(long done, long total) =>
            $"{Thousands((long)Math.Floor(Math.Max(0, done) / Mb))} / {Thousands((long)Math.Round(total / Mb))} MB";

        public static string Speed(double bytesPerSecond)
        {
            if (bytesPerSecond <= 0) return "—";
            return bytesPerSecond >= Mb ? Decimal(bytesPerSecond / Mb) + " MB/s" : Thousands((long)Math.Round(bytesPerSecond / Kb)) + " KB/s";
        }

        /// <summary>Time left in the words of <paramref name="words"/> (designer data, not code).</summary>
        public static string TimeLeft(double seconds, TimeLeftWords words)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return words.Unknown;
            if (seconds < 60) return words.UnderMinute;
            long minutes = (long)Math.Ceiling(seconds / 60);
            if (minutes < 60) return words.Minutes.Replace("{M}", minutes.ToString(CultureInfo.InvariantCulture));
            return words.Hours.Replace("{H}", (minutes / 60).ToString(CultureInfo.InvariantCulture))
                .Replace("{MM}", (minutes % 60).ToString("00", CultureInfo.InvariantCulture));
        }

        public static string Percent(float fraction) =>
            ((int)Math.Floor(Math.Clamp(fraction, 0f, 1f) * 100f)).ToString(CultureInfo.InvariantCulture) + " %";

        private static string Decimal(double value) =>
            value.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        private static string Thousands(long value) =>
            value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
