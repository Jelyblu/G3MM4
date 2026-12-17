using System;
using System.Collections.Generic;
using System.Text;

namespace G3MM4.Inference
{
    /// <summary>
    /// The last diagnostic lines of the LLM (load stages, backend, timings, errors), kept in
    /// memory so the shared report has them even when the log file is unreadable or rotated.
    /// Thread-safe: the plugin client logs from workers.
    /// </summary>
    public sealed class LlmLogBook
    {
        private readonly object _lock = new object();
        private readonly Queue<string> _lines = new Queue<string>();
        private readonly int _capacity;

        public LlmLogBook(int capacity = 200) => _capacity = Math.Max(1, capacity);

        public void Add(string line)
        {
            lock (_lock)
            {
                _lines.Enqueue(line ?? string.Empty);
                while (_lines.Count > _capacity) _lines.Dequeue();
            }
        }

        public string[] Lines()
        {
            lock (_lock) return _lines.ToArray();
        }

        /// <summary>
        /// The report to paste or share: header lines, the kept LLM lines and the tail of the game
        /// log, cut so the whole fits in <paramref name="maxChars"/> (a WhatsApp message holds 65 536).
        /// The tail loses its oldest lines first; the header and LLM lines are kept whole.
        /// </summary>
        public static string BuildReport(IEnumerable<string> header, IEnumerable<string> llmLines, string logTail, int maxChars)
        {
            var head = new StringBuilder();
            foreach (var h in header) head.Append(h).Append('\n');
            string llmTitle = "\n-- [G3MM4 LLM] --\n";
            // The header always fits; the LLM lines lose their oldest first, then the log tail.
            var lines = new List<string>(llmLines);
            int llmChars = 0;
            foreach (var l in lines) llmChars += l.Length + 1;
            int first = 0;
            while (first < lines.Count && head.Length + llmTitle.Length + llmChars > maxChars)
                llmChars -= lines[first++].Length + 1;
            head.Append(llmTitle);
            for (int i = first; i < lines.Count; i++) head.Append(lines[i]).Append('\n');

            string tailTitle = "\n-- godot.log (tail) --\n";
            int room = maxChars - head.Length - tailTitle.Length;
            if (room <= 0 || string.IsNullOrEmpty(logTail)) return head.ToString();
            string tail = logTail.Length <= room ? logTail : logTail.Substring(logTail.Length - room);
            int newline = tail.Length < logTail.Length ? tail.IndexOf('\n') : -1;
            if (newline >= 0) tail = tail.Substring(newline + 1);
            return head + tailTitle + tail;
        }
    }
}
