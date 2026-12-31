using System.Diagnostics;
using System.IO;
using NAudio.CoreAudioApi;

namespace AceSync.Windows;

/// <summary>Only the verified Mirract process on the default render endpoint. Never touch system volume.</summary>
internal static class MirractAudio
{
    public static bool? Muted(bool toggle = false)
    {
        try
        {
            using var enumerator = new MMDeviceEnumerator();
            using var endpoint = enumerator.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia);
            var sessions = endpoint.AudioSessionManager.Sessions;
            for (int i=0;i<sessions.Count;i++)
            {
                using var audio = sessions[i];
                if (audio.GetProcessID == 0) continue;
                try
                {
                    using var proc = Process.GetProcessById((int)audio.GetProcessID);
                    if (!string.Equals(proc.ProcessName,"iPhoneMirror",StringComparison.OrdinalIgnoreCase) ||
                        !string.Equals(proc.MainModule?.FileName,Path.Combine(Mirract.ProgramFolder,"iPhoneMirror.exe"),StringComparison.OrdinalIgnoreCase)) continue;
                    var channel = audio.SimpleAudioVolume;
                    if (toggle) channel.Mute = !channel.Mute;
                    return channel.Mute;
                }
                catch (Exception) { /* Some system sessions are protected or have already ended. */ }
            }
        }
        catch (Exception) { /* No default playback endpoint or no accessible Windows mixer. */ }
        return null;
    }
}
