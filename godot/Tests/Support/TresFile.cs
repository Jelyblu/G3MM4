using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace G3MM4.Tests.Support
{
    /// <summary>
    /// Minimal reader of the converted .tres files, enough to check content
    /// without the engine: the [resource] properties as strings, integers,
    /// ext-resource paths and arrays of ext-resource paths.
    /// </summary>
    internal sealed class TresFile
    {
        private static readonly Regex Ext = new("^\\[ext_resource type=\"[^\"]+\" path=\"res://([^\"]+)\" id=\"([^\"]+)\"\\]", RegexOptions.Multiline);
        private static readonly Regex ExtUse = new("ExtResource\\(\"([^\"]+)\"\\)");

        private readonly Dictionary<string, string> _raw = new();
        private readonly Dictionary<string, string> _extPaths = new();

        public string Path { get; }
        public string Stem => System.IO.Path.GetFileNameWithoutExtension(Path);

        public TresFile(string path)
        {
            Path = path;
            string text = File.ReadAllText(path, Encoding.UTF8);
            foreach (Match m in Ext.Matches(text)) _extPaths[m.Groups[2].Value] = m.Groups[1].Value;
            int start = text.IndexOf("\n[resource]\n", StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), $"{path} has no [resource] section");
            ParseProperties(text.Substring(start + "\n[resource]\n".Length));
        }

        public static string DataRoot()
        {
            var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (dir != null && !File.Exists(System.IO.Path.Combine(dir.FullName, "project.godot"))) dir = dir.Parent;
            Assert.NotNull(dir, "Could not find the Godot project above the test directory.");
            return System.IO.Path.Combine(dir.FullName, "Data");
        }

        public static List<TresFile> All(string relativeDir)
        {
            var list = new List<TresFile>();
            var files = Directory.GetFiles(System.IO.Path.Combine(DataRoot(), relativeDir), "*.tres");
            Array.Sort(files, StringComparer.Ordinal);
            foreach (var f in files) list.Add(new TresFile(f));
            return list;
        }

        public static TresFile Load(string relativePath) =>
            new TresFile(System.IO.Path.Combine(DataRoot(), relativePath));

        public string String(string key) => Unquote(_raw[key]);
        public int Int(string key) => int.Parse(_raw[key]);
        public long Long(string key) => long.Parse(_raw[key]);
        public bool Has(string key) => _raw.ContainsKey(key);

        /// <summary>res-relative path of an ExtResource property ("Data/…/x.tres").</summary>
        public string Ref(string key) => _extPaths[ExtUse.Match(_raw[key]).Groups[1].Value];

        /// <summary>File stems of the resources in a typed array property, in order.</summary>
        public List<string> RefStems(string key)
        {
            string raw = _raw[key];
            string items = raw.Substring(raw.IndexOf("([", StringComparison.Ordinal));
            var stems = new List<string>();
            foreach (Match m in ExtUse.Matches(items))
                stems.Add(System.IO.Path.GetFileNameWithoutExtension(_extPaths[m.Groups[1].Value]));
            return stems;
        }

        private void ParseProperties(string body)
        {
            int i = 0;
            while (i < body.Length)
            {
                int eq = body.IndexOf(" = ", i, StringComparison.Ordinal);
                if (eq < 0) break;
                string key = body.Substring(i, eq - i);
                int v = eq + 3;
                int end = ValueEnd(body, v);
                _raw[key] = body.Substring(v, end - v);
                i = end + 1;
            }
        }

        // A value runs to the first newline outside a string literal.
        private static int ValueEnd(string s, int start)
        {
            bool inString = false;
            for (int i = start; i < s.Length; i++)
            {
                char c = s[i];
                if (inString && c == '\\') { i++; continue; }
                if (c == '"') inString = !inString;
                else if (c == '\n' && !inString) return i;
            }
            return s.Length;
        }

        private static string Unquote(string raw)
        {
            var sb = new StringBuilder();
            for (int i = 1; i < raw.Length - 1; i++)
            {
                if (raw[i] == '\\') i++;
                sb.Append(raw[i]);
            }
            return sb.ToString();
        }
    }
}
