using System;
using System.Globalization;

namespace G3MM4.ModelDownload
{
    /// <summary>
    /// Spanish sizes, speeds and times for the download screen: decimal comma, dot for thousands,
    /// decimal units (2 481 831 936 bytes read as «2,5 GB», as the phone's storage settings show).
    /// Formatted by hand so it does not depend on the device's culture data.
    /// </summary>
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

        public static string TimeLeft(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return "calculando…";
            if (seconds < 60) return "menos de 1 min";
            long minutes = (long)Math.Ceiling(seconds / 60);
            if (minutes < 60) return $"{minutes} min";
            return $"{minutes / 60} h {minutes % 60:00} min";
        }

        public static string Percent(float fraction) =>
            ((int)Math.Floor(Math.Clamp(fraction, 0f, 1f) * 100f)).ToString(CultureInfo.InvariantCulture) + " %";

        private static string Decimal(double value) =>
            value.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',');

        private static string Thousands(long value) =>
            value.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
