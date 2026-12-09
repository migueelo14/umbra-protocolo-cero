using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Umbra.Demo
{
    /// <summary>
    /// Graba el vídeo del modo demo sin capturar la pantalla del sistema:
    ///  - Imagen: al final de cada frame lee el backbuffer del juego (UI incluida) y lo pasa a ffmpeg.
    ///    Con Time.captureFramerate = 30 cada frame es exactamente 1/30 s de partida.
    ///  - Sonido: apunta cada SFX y cada cambio de música (con su frame) en un .tsv;
    ///    Tools/mix_demo_audio.py rehace la pista de audio con los mismos WAV del juego.
    /// </summary>
    public sealed class DemoRecorder : MonoBehaviour
    {
        private Process ffmpeg;
        private Stream input;
        private Texture2D texture;
        private byte[] buffer;
        private int width;
        private int height;
        private StreamWriter audioLog;
        private bool recording;

        public int FramesWritten { get; private set; }
        public System.Func<int> FrameSource;

        public void Begin(string ffmpegPath, string outPrefix)
        {
            width = Screen.width & ~1;
            height = Screen.height & ~1;
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            buffer = new byte[width * height * 4];
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPrefix + ".x")) ?? ".");

            var psi = new ProcessStartInfo
            {
                FileName = ffmpegPath,
                Arguments = $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {width}x{height} -r {DemoDirector.Fps} -i - " +
                            $"-vf vflip -c:v libx264 -preset veryfast -crf 18 -pix_fmt yuv420p \"{outPrefix}.video.mp4\"",
                UseShellExecute = false,
                RedirectStandardInput = true,
                CreateNoWindow = true,
            };
            ffmpeg = Process.Start(psi);
            input = ffmpeg.StandardInput.BaseStream;

            audioLog = new StreamWriter(outPrefix + ".audio.tsv");
            audioLog.WriteLine($"# fps\t{DemoDirector.Fps}\t{width}x{height}");
            AudioManager.SfxPlayed += OnSfx;
            AudioManager.MusicStarted += OnMusic;
            AudioManager.MusicVolumeChanged += OnMusicVolume;
            AudioManager.MusicStopped += OnMusicStop;

            recording = true;
            // La música de la primera escena empezó antes de grabar.
            var am = AudioManager.Instance;
            if (am != null && am.CurrentMusic != null) OnMusic(am.CurrentMusic, am.MusicLoops, am.CurrentMusicVolume);
            StartCoroutine(Capture());
        }

        private IEnumerator Capture()
        {
            var endOfFrame = new WaitForEndOfFrame();
            while (recording)
            {
                yield return endOfFrame;
                if (!recording) break;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                texture.GetRawTextureData<byte>().CopyTo(buffer);
                input.Write(buffer, 0, buffer.Length);
                FramesWritten++;
            }
        }

        public void End()
        {
            if (!recording) return;
            recording = false;
            AudioManager.SfxPlayed -= OnSfx;
            AudioManager.MusicStarted -= OnMusic;
            AudioManager.MusicVolumeChanged -= OnMusicVolume;
            AudioManager.MusicStopped -= OnMusicStop;
            audioLog.WriteLine($"end\t{Frame}");
            audioLog.Flush();
            audioLog.Close();
            input.Flush();
            input.Close();
            ffmpeg.WaitForExit(180000);
        }

        private int Frame => FrameSource != null ? FrameSource() : FramesWritten;

        private void OnSfx(AudioClip clip, float volume) => Log("sfx", clip.name, volume, false);
        private void OnMusic(AudioClip clip, bool loop, float volume) => Log("music", clip.name, volume, loop);
        private void OnMusicVolume(float volume) => Log("musicvol", "-", volume, false);
        private void OnMusicStop() => Log("musicstop", "-", 0f, false);

        private void Log(string kind, string name, float volume, bool loop)
        {
            if (!recording || audioLog == null) return;
            audioLog.WriteLine(string.Join("\t", Frame.ToString(CultureInfo.InvariantCulture), kind, name,
                volume.ToString("0.####", CultureInfo.InvariantCulture), loop ? "1" : "0"));
        }

        private void OnDestroy() => End();
    }
}
