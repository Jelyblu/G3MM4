using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using G3MM4.Game.Cases;
using G3MM4.Game.Lobby.UI;
using G3MM4.Lobby;
using G3MM4.Shards;
using Godot;

namespace G3MM4.Game.Lobby.Diagnostics
{
    /// <summary>Scene lookups, waits and screenshots of the round-trip driver.</summary>
    public partial class LobbyRoundTripTestDriver
    {
        private bool Check(bool condition, string what)
        {
            GD.Print($"{Tag} {(condition ? "ok  " : "FAIL")} {what}");
            return condition;
        }

        private T FindInScene<T>() where T : Node => FindAllInScene<T>().FirstOrDefault();

        private T[] FindAllInScene<T>() where T : Node
        {
            var scene = GetTree().CurrentScene;
            return scene == null ? Array.Empty<T>() : scene.FindChildren("*", "", true, false).OfType<T>().ToArray();
        }

        private async Task Shot(string name)
        {
            string dir = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--shots-dir="))?.Substring(12);
            if (dir == null) return;
            await Frames(3);
            GetViewport().GetTexture().GetImage().SavePng(Path.Combine(dir, name));
        }

        private async Task StopAudioAndSettle()
        {
            // Quitting while an mp3 plays leaks its playback at exit; stop the music and let the mixer drop it.
            foreach (var player in GetTree().Root.FindChildren("*", "AudioStreamPlayer", true, false).OfType<AudioStreamPlayer>())
                player.Stop();
            await Frames(10);
        }

        private async Task Frames(int count)
        {
            for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        private async Task<bool> WaitUntil(Func<bool> condition)
        {
            ulong deadline = Time.GetTicksMsec() + (ulong)(TimeoutSeconds * 1000f);
            while (!condition())
            {
                if (Time.GetTicksMsec() > deadline) { GD.PrintErr($"{Tag} timed out"); return false; }
                await Frames(1);
            }
            return true;
        }
    }
}
