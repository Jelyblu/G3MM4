using System;

namespace G3MM4.ModelDownload
{
    /// <summary>Reads raw "Name: value" header lines, as Godot's HTTPClient returns them.</summary>
    public static class HttpHeaderLines
    {
        public static string Find(string[] lines, string name)
        {
            if (lines == null || string.IsNullOrEmpty(name)) return null;
            foreach (var line in lines)
            {
                if (line == null) continue;
                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                if (string.Equals(line.Substring(0, colon).Trim(), name, StringComparison.OrdinalIgnoreCase))
                    return line.Substring(colon + 1).Trim();
            }
            return null;
        }

        /// <summary>A Location header resolved against the URL that answered with it.</summary>
        public static string ResolveRedirect(string requestUrl, string location)
        {
            if (string.IsNullOrWhiteSpace(location)) return null;
            location = location.Trim();
            // Absolute targets go out verbatim: re-serialising a signed CDN query could change its escaping.
            if (location.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || location.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return location;
            return Uri.TryCreate(new Uri(requestUrl), location, out var target) ? target.AbsoluteUri : null;
        }

        public static bool IsRedirect(int status) =>
            status == 301 || status == 302 || status == 303 || status == 307 || status == 308;
    }
}
