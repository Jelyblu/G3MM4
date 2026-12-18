using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using G3MM4.Speech;
using Godot;

namespace G3MM4.Game.Speech
{
    /// <summary>
    /// Flite (festvox/flite) through libg3mm4_flite, built by Tools/Flite/build_flite.sh for
    /// linux-x86_64 and android-arm64. Without the library for this platform <see cref="Shared"/>
    /// is null and SpeechService falls back to the OS voices. Flite is not thread-safe and its
    /// voice settings are shared, so every call holds one lock.
    /// </summary>
    public sealed class FliteSynthesizer : ISpeechSynthesizer
    {
        public const string LibraryFile = "libg3mm4_flite.so";

        /// <summary>G3MM4_FLITE_ABI of g3mm4_flite.c: a library built from other calls is not used.</summary>
        public const int Abi = 1;

        /// <summary>The voices g3mm4_flite.c registers; VoiceProfile.FliteVoice offers the same.</summary>
        public static readonly string[] BuiltInVoices = { "slt", "rms", "awb", "kal16" };

        private const string LinuxBuild = "res://Tools/Flite/bin/linux-x86_64/" + LibraryFile;
        private static readonly object Gate = new();
        private static readonly Lazy<FliteSynthesizer> s_shared = new(() => Load(Candidates()));

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int InitFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int AbiFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr VoiceNameFn(int index);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int VoiceCountFn();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SynthFn(byte[] text, byte[] voice, float f0Mean, float stretch, out IntPtr samples, out int sampleRate);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FreeFn(IntPtr samples);

        private readonly SynthFn _synth;
        private readonly FreeFn _free;
        private readonly List<SpeechVoice> _voices = new();

        private FliteSynthesizer(IntPtr lib)
        {
            var init = Fn<InitFn>(lib, "g3mm4_flite_init");
            var count = Fn<VoiceCountFn>(lib, "g3mm4_flite_voice_count");
            var name = Fn<VoiceNameFn>(lib, "g3mm4_flite_voice_name");
            _synth = Fn<SynthFn>(lib, "g3mm4_flite_synth");
            _free = Fn<FreeFn>(lib, "g3mm4_flite_free");
            lock (Gate)
            {
                init();
                for (int i = 0; i < count(); i++)
                {
                    string voice = Marshal.PtrToStringUTF8(name(i));
                    if (!string.IsNullOrEmpty(voice)) _voices.Add(new SpeechVoice(voice, $"Flite {voice}", "en_US"));
                }
            }
        }

        /// <summary>The game's one Flite, loaded on first use; null where the library is missing or broken.</summary>
        public static FliteSynthesizer Shared => s_shared.Value;

        /// <summary>The first library of <paramref name="paths"/> that loads and starts, or null.</summary>
        public static FliteSynthesizer Load(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                // A bare file name is the APK's lib/<abi>/, which only the loader can look in.
                bool bare = Path.GetFileName(path) == path;
                if (!bare && !File.Exists(path)) continue;
                try
                {
                    if (!NativeLibrary.TryLoad(path, out IntPtr lib))
                    {
                        GD.PushWarning($"[G3MM4 Speech] Could not load {path}; speaking with the OS voices.");
                        continue;
                    }
                    int abi = Fn<AbiFn>(lib, "g3mm4_flite_abi")();
                    if (abi != Abi)
                    {
                        GD.PushWarning($"[G3MM4 Speech] {path} speaks ABI {abi}, the game {Abi}; rebuild it with Tools/Flite/build_flite.sh. Speaking with the OS voices.");
                        continue;
                    }
                    var flite = new FliteSynthesizer(lib);
                    if (flite._voices.Count > 0) return flite;
                    GD.PushWarning($"[G3MM4 Speech] {path} registered no voice; speaking with the OS voices.");
                }
                catch (Exception ex) when (ex is EntryPointNotFoundException or BadImageFormatException or DllNotFoundException)
                {
                    GD.PushWarning($"[G3MM4 Speech] {path} is not a usable g3mm4_flite ({ex.Message}); rebuild it with Tools/Flite/build_flite.sh.");
                }
            }
            return null;
        }

        /// <summary>Where this platform's library can be: the checkout's build, next to an exported binary, or the APK.</summary>
        public static IEnumerable<string> Candidates()
        {
            string os = OS.GetName();
            if (os == "Android" && Engine.GetArchitectureName() == "arm64")
                yield return LibraryFile;
            if (os != "Linux" || Engine.GetArchitectureName() != "x86_64") yield break;
            yield return ProjectSettings.GlobalizePath(LinuxBuild);
            yield return Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath()) ?? "", LibraryFile);
        }

        public IReadOnlyList<SpeechVoice> GetVoices() => _voices;

        public PcmClip Synthesize(string text, string voice, float pitchHz, float durationStretch)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(voice)) return null;
            lock (Gate)
            {
                int count = _synth(Utf8(text), Utf8(voice), pitchHz, durationStretch, out IntPtr samples, out int rate);
                if (count <= 0 || samples == IntPtr.Zero) return null;
                try
                {
                    var pcm = new short[count];
                    Marshal.Copy(samples, pcm, 0, count);
                    return new PcmClip(pcm, rate);
                }
                finally { _free(samples); }
            }
        }

        private static byte[] Utf8(string s) => Encoding.UTF8.GetBytes(s + "\0");

        private static T Fn<T>(IntPtr lib, string name) where T : Delegate =>
            Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, name));
    }
}
