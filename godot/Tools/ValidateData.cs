using System.Collections.Generic;
using System.Text.RegularExpressions;
using G3MM4.Game.Lobby;
using G3MM4.Game.Shards;
using G3MM4.Game.Speech;
using G3MM4.Game.Speech.Data;
using G3MM4.Lobby;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Tools
{
    /// <summary>
    /// Loads every .tres under res://Data and fails (exit code 1) on a load
    /// error, a reference to a file that doesn't exist, a resource without its
    /// script, or a null entry where a reference is required. Run headless:
    /// godot --headless --path godot res://Tools/ValidateData.tscn
    /// </summary>
    public partial class ValidateData : Node
    {
        // References a case may leave empty.
        private static readonly HashSet<string> OptionalReferences = new()
        {
            "Portrait", "CoverArt", "SystemPromptAsset", "ReconstructionPuzzle",
            // An NPC without its own voice speaks with the default one (speech.md).
            "Voice",
        };

        private static readonly Regex ExtPath = new("^\\[ext_resource type=\"[^\"]+\" path=\"([^\"]+)\"", RegexOptions.Multiline);

        private readonly List<string> _errors = new();

        public override void _Ready()
        {
            var files = new List<string>();
            Collect("res://Data", files);
            foreach (var path in files) Check(path);
            CheckLobbyRules();
            CheckCatalogCoversRegisteredCases();

            foreach (var e in _errors) GD.PrintErr($"ValidateData: {e}");
            GD.Print($"ValidateData: {files.Count} resources, {_errors.Count} problem(s).");
            // Release the managed wrappers now so the engine doesn't report the
            // checked resources as leaked at exit.
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            GetTree().Quit(_errors.Count == 0 && files.Count > 0 ? 0 : 1);
        }

        private static void Collect(string dir, List<string> files)
        {
            foreach (var sub in DirAccess.GetDirectoriesAt(dir)) Collect($"{dir}/{sub}", files);
            foreach (var file in DirAccess.GetFilesAt(dir))
                if (file.EndsWith(".tres")) files.Add($"{dir}/{file}");
        }

        private void Check(string path)
        {
            foreach (Match m in ExtPath.Matches(FileAccess.GetFileAsString(path)))
                if (!ResourceLoader.Exists(m.Groups[1].Value))
                    _errors.Add($"{path}: references missing {m.Groups[1].Value}");

            var res = ResourceLoader.Load(path, "", ResourceLoader.CacheMode.Ignore);
            if (res == null) { _errors.Add($"{path}: failed to load"); return; }
            Walk(res, path, new HashSet<ulong>());
        }

        private void Walk(Resource res, string where, HashSet<ulong> seen)
        {
            if (!seen.Add(res.GetInstanceId())) return;
            if (res.GetScript().Obj == null && res is not Texture2D)
            {
                _errors.Add($"{where}: resource has no script (class missing?)");
                return;
            }
            if (res is VoiceProfile voice) CheckVoice(voice, where);
            foreach (var prop in res.GetPropertyList())
            {
                var usage = (PropertyUsageFlags)prop["usage"].AsInt64();
                if (!usage.HasFlag(PropertyUsageFlags.ScriptVariable)) continue;
                string name = prop["name"].AsString();
                var value = res.Get(name);
                var type = (Variant.Type)prop["type"].AsInt64();
                if (type == Variant.Type.Object)
                {
                    if (value.Obj is Resource child) Walk(child, $"{where}.{name}", seen);
                    else if (!OptionalReferences.Contains(name)) _errors.Add($"{where}.{name} is null");
                }
                else if (type == Variant.Type.Array)
                {
                    var array = value.AsGodotArray();
                    for (int i = 0; i < array.Count; i++)
                    {
                        if (array[i].Obj is Resource item) Walk(item, $"{where}.{name}[{i}]", seen);
                        else _errors.Add($"{where}.{name}[{i}] is null");
                    }
                }
            }
        }

        // A misspelled bus plays on the default one without the speaker's effects; an unknown Flite voice falls back unheard.
        private void CheckVoice(VoiceProfile voice, string where)
        {
            if (!string.IsNullOrEmpty(voice.Bus) && AudioServer.GetBusIndex(voice.Bus) < 0)
                _errors.Add($"{where}.Bus \"{voice.Bus}\" is not a bus of default_bus_layout.tres");
            if (!string.IsNullOrEmpty(voice.FliteVoice) && System.Array.IndexOf(FliteSynthesizer.BuiltInVoices, voice.FliteVoice) < 0)
                _errors.Add($"{where}.FliteVoice \"{voice.FliteVoice}\" is not built into libg3mm4_flite");
        }

        // The registry must open the game with the first case
        // free, every later one locked behind its prerequisite.
        private void CheckLobbyRules()
        {
            const string path = "res://Data/Lobby/LobbyCaseRegistry.tres";
            var registry = ResourceLoader.Load<LobbyCaseRegistry>(path);
            if (registry == null) { _errors.Add($"{path}: not a LobbyCaseRegistry"); return; }
            var state = new LobbyState();
            ILobbyCaseRegistry rules = registry;
            for (int i = 0; i < rules.Cases.Count; i++)
            {
                var entry = rules.Cases[i];
                var expected = i == 0 ? CaseAvailability.Available : CaseAvailability.Locked;
                var actual = rules.Evaluate(entry.CaseData, state, "");
                if (actual != expected)
                    _errors.Add($"{path}: case {i} ({entry.CaseData?.CaseId}) is {actual}, expected {expected} on a fresh save");
            }
        }

        // The loadout turns saved shard ids back into resources through the catalog, so a shard a
        // registered case offers but the catalog lacks comes back null.
        private void CheckCatalogCoversRegisteredCases()
        {
            const string registryPath = "res://Data/Lobby/LobbyCaseRegistry.tres";
            const string catalogPath = "res://Data/Shards/RuneShardCatalog.tres";
            var catalog = ResourceLoader.Load<RuneShardCatalog>(catalogPath);
            ILobbyCaseRegistry registry = ResourceLoader.Load<LobbyCaseRegistry>(registryPath);
            if (catalog == null) { _errors.Add($"{catalogPath}: not a RuneShardCatalog"); return; }
            if (registry == null) return;

            var known = new HashSet<string>();
            foreach (var shard in ((IRuneShardCatalog)catalog).Shards) if (shard != null) known.Add(shard.RuneId);
            foreach (var entry in registry.Cases)
            {
                if (entry.CaseData == null) continue;
                foreach (var shard in entry.CaseData.AvailableShards)
                    if (shard != null && !known.Contains(shard.RuneId))
                        _errors.Add($"{catalogPath}: lacks {shard.RuneId}, offered by registered case {entry.CaseData.CaseId}");
            }
        }
    }
}
