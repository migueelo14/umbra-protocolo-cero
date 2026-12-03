using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Música en bucle generada por código (secuenciador simple: bombo, caja, charles, bajo, acordes y arpegio).
    /// Una pista por pantalla: menú, Nivel1, Nivel2, Boss, victoria y derrota. Sin licencias de terceros.
    /// </summary>
    public static class ProceduralMusic
    {
        private const int Rate = 44100;

        private sealed class Spec
        {
            public string name;
            public int seed;
            public float bpm;
            public int bars;
            public float rootHz;          // nota base del bajo
            public int[] progression;     // semitonos por compás
            public bool major;
            public string kick, snare, hat, bass, arp; // 16 pasos, 'x' = golpe
            public float padGain = 0.25f, bassGain = 0.35f, drumGain = 0.6f, arpGain = 0.15f;
            public float padCutoff = 0.04f;
        }

        private static readonly Spec[] Specs =
        {
            new Spec { name = "music_menu", seed = 1, bpm = 72, bars = 8, rootHz = 55f, progression = new[] { 0, 0, -4, -2, 0, 0, -5, -2 },
                kick = "x...............", snare = "................", hat = "........x.......", bass = "x.......x.......", arp = "x...x...x...x...",
                padGain = 0.35f, arpGain = 0.08f, drumGain = 0.4f },
            new Spec { name = "music_level1", seed = 2, bpm = 96, bars = 8, rootHz = 49f, progression = new[] { 0, 0, 3, -2, 0, 0, 5, 3 },
                kick = "x...x...x...x...", snare = "....x.......x...", hat = "..x...x...x...x.", bass = "x..x..x.x..x..x.", arp = "................",
                padGain = 0.22f, padCutoff = 0.03f },
            new Spec { name = "music_level2", seed = 3, bpm = 118, bars = 8, rootHz = 46f, progression = new[] { 0, 1, 0, -2, 0, 1, 3, 1 },
                kick = "x..x..x.x..x..x.", snare = "....x.......x..x", hat = "x.x.x.x.x.x.x.x.", bass = "xx.x.xx.xx.x.xx.", arp = "x..x..x..x..x..x",
                padGain = 0.2f, arpGain = 0.1f },
            new Spec { name = "music_boss", seed = 4, bpm = 140, bars = 8, rootHz = 41f, progression = new[] { 0, 0, 1, -1, 0, 0, 3, 1 },
                kick = "x.x.x.x.x.x.x.x.", snare = "....x.......x.x.", hat = "xxxxxxxxxxxxxxxx", bass = "x.xxx.xxx.xxx.xx", arp = "xxxxxxxxxxxxxxxx",
                padGain = 0.18f, bassGain = 0.4f, arpGain = 0.12f, drumGain = 0.7f },
            new Spec { name = "music_victory", seed = 5, bpm = 100, bars = 4, rootHz = 65f, progression = new[] { 0, 5, 7, 0 }, major = true,
                kick = "x.......x.......", snare = "....x.......x...", hat = "..x...x...x...x.", bass = "x...x...x...x...", arp = "x.x.x.x.x.x.x.x.",
                padGain = 0.28f, arpGain = 0.16f, drumGain = 0.45f, padCutoff = 0.06f },
            new Spec { name = "music_gameover", seed = 6, bpm = 60, bars = 4, rootHz = 49f, progression = new[] { 0, -1, -4, -5 },
                kick = "x...............", snare = "................", hat = "................", bass = "x...............", arp = "................",
                padGain = 0.4f, drumGain = 0.35f, padCutoff = 0.025f },
        };

        /// <summary>Genera las pistas que falten en <paramref name="folder"/> y devuelve los clips por nombre.</summary>
        public static Dictionary<string, AudioClip> EnsureAll(string folder)
        {
            var result = new Dictionary<string, AudioClip>();
            foreach (var spec in Specs)
            {
                string path = $"{folder}/{spec.name}.wav";
                if (!File.Exists(path))
                {
                    ProceduralSfx.WriteWav(path, Render(spec));
                    AssetDatabase.ImportAsset(path);
                }
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                var settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.CompressedInMemory || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.5f;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                result[spec.name] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return result;
        }

        public static IEnumerable<string> Names
        {
            get { foreach (var s in Specs) yield return s.name; }
        }

        private static float Hash(int i)
        {
            unchecked
            {
                uint x = (uint)i * 747796405u + 2891336453u;
                x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
                x = (x >> 22) ^ x;
                return x / (float)uint.MaxValue * 2f - 1f;
            }
        }

        private static float[] Render(Spec m)
        {
            float stepDur = 60f / m.bpm / 4f;
            int totalSteps = m.bars * 16;
            int n = Mathf.RoundToInt(totalSteps * stepDur * Rate);
            var s = new float[n];
            int third = m.major ? 4 : 3;
            double padA = 0, padB = 0, padC = 0, padD = 0, bassPh = 0, arpPh = 0;
            float padLp = 0f, bassLp = 0f, hatPrev = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int step = Mathf.Min(totalSteps - 1, (int)(t / stepDur));
                float st = t - step * stepDur;
                int bar = step / 16;
                int inBar = step % 16;
                int semis = m.progression[bar % m.progression.Length];
                float root = m.rootHz * Mathf.Pow(2f, semis / 12f);
                float v = 0f;

                // Batería
                if (m.kick[inBar] == 'x')
                {
                    float phase = 50f * st + 90f / 30f * (1f - Mathf.Exp(-30f * st));
                    v += Mathf.Sin(2f * Mathf.PI * phase) * Mathf.Exp(-st * 9f) * m.drumGain;
                }
                float noise = Hash(i);
                if (m.snare[inBar] == 'x')
                    v += (noise * 0.7f + Mathf.Sin(2f * Mathf.PI * 185f * st) * 0.4f) * Mathf.Exp(-st * 16f) * m.drumGain * 0.6f;
                if (m.hat[inBar] == 'x')
                    v += (noise - hatPrev) * Mathf.Exp(-st * 70f) * m.drumGain * 0.25f;
                hatPrev = noise;

                // Bajo (sierra filtrada)
                bassPh += root / Rate;
                float bassSaw = 2f * (float)(bassPh - System.Math.Floor(bassPh)) - 1f;
                bassLp += (bassSaw - bassLp) * 0.08f;
                if (m.bass[inBar] == 'x') v += bassLp * Mathf.Exp(-st * 5f) * m.bassGain;

                // Acorde sostenido (cuatro sierras desafinadas, paso bajo lento)
                float pr = root * 4f;
                padA += pr / Rate;
                padB += pr * 1.006f / Rate;
                padC += pr * Mathf.Pow(2f, third / 12f) / Rate;
                padD += pr * 1.4983f / Rate;
                float pad = Saw(padA) + Saw(padB) + Saw(padC) * 0.8f + Saw(padD) * 0.7f;
                float lfo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.15f * t);
                padLp += (pad - padLp) * (m.padCutoff * (0.6f + 0.8f * lfo));
                v += padLp * m.padGain * 0.35f;

                // Arpegio (tonos del acorde)
                if (m.arp[inBar] == 'x')
                {
                    int[] tones = { 0, third, 7, 12 };
                    float f = root * 8f * Mathf.Pow(2f, tones[inBar % 4] / 12f);
                    arpPh += f / Rate;
                    float sq = (arpPh - System.Math.Floor(arpPh)) < 0.5 ? 1f : -1f;
                    v += sq * Mathf.Exp(-st * 14f) * m.arpGain;
                }

                s[i] = v;
            }

            // Normalizar y suavizar el empalme del bucle.
            float max = 1e-6f;
            foreach (var x in s) max = Mathf.Max(max, Mathf.Abs(x));
            float g = 0.85f / max;
            int fade = Rate / 100;
            for (int i = 0; i < n; i++)
            {
                s[i] = Mathf.Clamp(s[i] * g, -1f, 1f);
                if (i < fade) s[i] *= i / (float)fade;
                if (i >= n - fade) s[i] *= (n - i) / (float)fade;
            }
            return s;
        }

        private static float Saw(double phase) => 2f * (float)(phase - System.Math.Floor(phase)) - 1f;
    }
}
