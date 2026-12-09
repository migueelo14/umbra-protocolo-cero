using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Umbra.EditorTools
{
    /// <summary>
    /// Sintetiza los SFX del juego (WAV PCM 16 bit mono, 44.1 kHz) por código: sin assets externos
    /// ni licencias de terceros. Deterministas (semilla fija). Registrados en ASSET_REGISTER.csv y GDD.md.
    /// </summary>
    public static class ProceduralSfx
    {
        private const int Rate = 44100;

        /// <summary>Nombre de archivo (sin extensión) y su generador.</summary>
        public static readonly (string name, Func<float[]> make)[] Catalog =
        {
            ("sfx_pistol_shot", PistolShot),
            ("sfx_dry_fire", DryFire),
            ("sfx_reload_start", ReloadStart),
            ("sfx_reload_end", ReloadEnd),
            ("sfx_impact_environment", ImpactEnvironment),
            ("sfx_impact_flesh", ImpactFlesh),
            ("sfx_infected_windup", InfectedWindup),
            ("sfx_infected_attack", InfectedAttack),
            ("sfx_infected_death", InfectedDeath),
            ("sfx_player_hurt", PlayerHurt),
            ("sfx_player_death", PlayerDeath),
            ("sfx_enemy_shot", EnemyShot),
            ("sfx_pickup_health", PickupHealth),
            ("sfx_pickup_ammo", PickupAmmo),
            ("sfx_door_exit", DoorExit),
            ("sfx_gate_slam", GateSlam),
            ("sfx_ui_click", UiClick),
            ("sfx_ui_start", UiStart),
            ("sfx_ui_pause", UiPause),
            ("sfx_ui_resume", UiResume),
            ("sfx_jump", Jump),
            ("sfx_boss_roar", () => Growl(20, 1.4f, 75f, 42f, 0.9f)),
            ("sfx_boss_fan", BossFan),
            ("sfx_boss_charge_warn", BossChargeWarn),
            ("sfx_boss_charge", BossCharge),
            ("sfx_boss_ring", BossRing),
            ("sfx_boss_hurt", BossHurt),
            ("sfx_boss_phase", BossPhase),
            ("sfx_boss_death", BossDeath),
        };

        /// <summary>Genera los WAV que falten en <paramref name="folder"/> y devuelve los AudioClip por nombre.</summary>
        public static Dictionary<string, AudioClip> EnsureAll(string folder)
        {
            var result = new Dictionary<string, AudioClip>();
            foreach (var (name, make) in Catalog)
            {
                string path = $"{folder}/{name}.wav";
                if (!File.Exists(path))
                {
                    WriteWav(path, make());
                    AssetDatabase.ImportAsset(path);
                }
                result[name] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return result;
        }

        // ------------------------------------------------------------------ sonidos

        private static float[] PistolShot()
        {
            var rng = new System.Random(1);
            var s = Buffer(0.22f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2 - 1);
                lp += (noise - lp) * 0.35f;
                float crack = noise * Mathf.Exp(-t * 90f) * 0.9f;
                float body = lp * Mathf.Exp(-t * 22f) * 0.8f;
                float thump = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(140f, 55f, t * 5f) * t) * Mathf.Exp(-t * 28f) * 0.9f;
                s[i] = crack + body + thump;
            }
            return Normalize(s, 0.9f);
        }

        private static float[] DryFire()
        {
            var s = Buffer(0.06f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = Square(3200f, t) * Mathf.Exp(-t * 260f) * 0.5f + Square(1400f, t - 0.012f) * Env(t, 0.012f, 220f) * 0.35f;
            }
            return Normalize(s, 0.6f);
        }

        private static float[] ReloadStart()
        {
            var rng = new System.Random(2);
            var s = Buffer(0.16f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                s[i] = Mathf.Sin(2 * Mathf.PI * 2300f * t) * Mathf.Exp(-t * 120f) * 0.6f
                     + n * Env(t, 0.05f, 70f) * 0.35f
                     + Mathf.Sin(2 * Mathf.PI * 900f * t) * Env(t, 0.05f, 90f) * 0.3f;
            }
            return Normalize(s, 0.7f);
        }

        private static float[] ReloadEnd()
        {
            var rng = new System.Random(3);
            var s = Buffer(0.2f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                float slide = n * (t < 0.08f ? Mathf.Sin(Mathf.PI * t / 0.08f) : 0f) * 0.3f;
                float clack = (Square(1800f, t - 0.09f) * 0.5f + n * 0.5f) * Env(t, 0.09f, 110f);
                s[i] = slide + clack;
            }
            return Normalize(s, 0.75f);
        }

        private static float[] ImpactEnvironment()
        {
            var rng = new System.Random(4);
            var s = Buffer(0.12f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                s[i] = n * Mathf.Exp(-t * 120f) * 0.6f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(3400f, 2600f, t * 8f) * t) * Mathf.Exp(-t * 45f) * 0.25f;
            }
            return Normalize(s, 0.6f);
        }

        private static float[] ImpactFlesh()
        {
            var rng = new System.Random(5);
            var s = Buffer(0.14f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * 0.08f;
                s[i] = lp * Mathf.Exp(-t * 35f) * 2.5f + Mathf.Sin(2 * Mathf.PI * 110f * t) * Mathf.Exp(-t * 40f) * 0.6f;
            }
            return Normalize(s, 0.8f);
        }

        private static float[] InfectedWindup() => Growl(6, 0.45f, 85f, 170f, 0.55f);

        private static float[] InfectedAttack()
        {
            var rng = new System.Random(7);
            var s = Buffer(0.18f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * Mathf.Lerp(0.5f, 0.05f, t / 0.18f);
                s[i] = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.18f)) * 1.5f;
            }
            return Normalize(s, 0.6f);
        }

        private static float[] InfectedDeath() => Growl(8, 0.6f, 150f, 55f, 0.7f);

        private static float[] PlayerHurt()
        {
            var rng = new System.Random(9);
            var s = Buffer(0.22f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                float tone = Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(220f, 140f, t * 4f) * t);
                s[i] = Mathf.Clamp(tone * 2.2f, -1f, 1f) * Mathf.Exp(-t * 14f) * 0.5f + n * Mathf.Exp(-t * 60f) * 0.4f;
            }
            return Normalize(s, 0.8f);
        }

        // ------------------------------------------------------------------ sonidos 2.0 (rúbrica)

        private static float[] PlayerDeath()
        {
            var g = Growl(21, 0.9f, 180f, 60f, 0.7f);
            var rng = new System.Random(22);
            for (int i = 0; i < g.Length; i++)
            {
                float t = i / (float)Rate;
                g[i] += (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 8f) * 0.3f;
            }
            return Normalize(g, 0.85f);
        }

        private static float[] EnemyShot()
        {
            var rng = new System.Random(23);
            var s = Buffer(0.2f);
            float ph = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                ph += Mathf.Lerp(950f, 260f, t / 0.2f) / Rate;
                float sq = Mathf.Repeat(ph, 1f) < 0.5f ? 1f : -1f;
                float n = (float)(rng.NextDouble() * 2 - 1);
                s[i] = (sq * 0.55f + n * 0.25f) * Mathf.Exp(-t * 16f);
            }
            return Normalize(s, 0.65f);
        }

        private static float[] PickupHealth()
        {
            var s = Buffer(0.32f);
            float[] notes = { 660f, 880f, 1175f };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                for (int k = 0; k < notes.Length; k++)
                {
                    float st = t - k * 0.07f;
                    if (st >= 0f) s[i] += Mathf.Sin(2 * Mathf.PI * notes[k] * st) * Mathf.Exp(-st * 12f) * 0.5f;
                }
            }
            return Normalize(s, 0.7f);
        }

        private static float[] PickupAmmo()
        {
            var rng = new System.Random(24);
            var s = Buffer(0.26f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                for (int k = 0; k < 3; k++)
                {
                    float st = t - k * 0.07f;
                    if (st >= 0f) s[i] += (Square(2100f + k * 300f, st) * 0.4f + n * 0.5f) * Mathf.Exp(-st * 140f);
                }
            }
            return Normalize(s, 0.7f);
        }

        private static float[] DoorExit()
        {
            var s = Buffer(0.7f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(110f, 330f, t / 0.7f);
                s[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 1.5f * t) * 0.3f)
                       * Mathf.Sin(Mathf.PI * t / 0.7f);
            }
            return Normalize(s, 0.7f);
        }

        private static float[] GateSlam()
        {
            var rng = new System.Random(25);
            var s = Buffer(0.6f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * 0.06f;
                s[i] = lp * Mathf.Exp(-t * 7f) * 3f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(90f, 45f, t) * t) * Mathf.Exp(-t * 6f);
            }
            return Normalize(s, 0.9f);
        }

        private static float[] UiClick()
        {
            var s = Buffer(0.05f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] = Mathf.Sin(2 * Mathf.PI * 1300f * t) * Mathf.Exp(-t * 90f);
            }
            return Normalize(s, 0.55f);
        }

        /// <summary>Salto: «fiu» que sube de tono más un soplo de aire.</summary>
        private static float[] Jump()
        {
            var s = Buffer(0.28f);
            var rng = new System.Random(31);
            float phase = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(260f, 720f, Mathf.Sqrt(t / 0.28f));
                phase += 2 * Mathf.PI * f / Rate;
                float tone = Mathf.Sin(phase) * Mathf.Exp(-t * 9f);
                float air = ((float)rng.NextDouble() * 2f - 1f) * 0.25f * Mathf.Sin(Mathf.PI * t / 0.28f);
                s[i] = tone * 0.8f + air;
            }
            return Normalize(s, 0.5f);
        }

        private static float[] UiStart() => TwoTone(520f, 880f, 0.12f, 0.6f);
        private static float[] UiPause() => TwoTone(780f, 470f, 0.09f, 0.5f);
        private static float[] UiResume() => TwoTone(470f, 780f, 0.09f, 0.5f);

        private static float[] TwoTone(float a, float b, float each, float gain)
        {
            var s = Buffer(each * 2.6f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float f = t < each ? a : b;
                float st = t < each ? t : t - each;
                s[i] = (Mathf.Sin(2 * Mathf.PI * f * t) * 0.7f + Square(f, t) * 0.15f) * Mathf.Exp(-st * 14f);
            }
            return Normalize(s, gain);
        }

        private static float[] BossFan()
        {
            var rng = new System.Random(26);
            var s = Buffer(0.4f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * Mathf.Lerp(0.4f, 0.05f, t / 0.4f);
                s[i] = lp * Mathf.Exp(-t * 6f) * 1.5f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(160f, 60f, t * 3f) * t) * Mathf.Exp(-t * 14f);
            }
            return Normalize(s, 0.85f);
        }

        private static float[] BossChargeWarn()
        {
            var s = Buffer(0.95f);
            float ph = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                ph += Mathf.Lerp(280f, 900f, t / 0.95f) / Rate;
                float trem = 0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * 14f * t);
                float saw = 2f * Mathf.Repeat(ph, 1f) - 1f;
                s[i] = saw * trem * Mathf.Min(1f, t * 8f) * 0.6f;
            }
            return Normalize(s, 0.6f);
        }

        private static float[] BossCharge()
        {
            var rng = new System.Random(27);
            var s = Buffer(0.6f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * 0.12f;
                s[i] = lp * Mathf.Sin(Mathf.PI * t / 0.6f) * 2f + Mathf.Sin(2 * Mathf.PI * 55f * t) * Mathf.Exp(-t * 3f) * 0.5f;
            }
            return Normalize(s, 0.85f);
        }

        private static float[] BossRing()
        {
            var s = Buffer(0.5f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                for (int k = 0; k < 3; k++)
                {
                    float st = t - k * 0.1f;
                    if (st >= 0f) s[i] += Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(600f, 200f, st * 5f) * st) * Mathf.Exp(-st * 18f);
                }
            }
            return Normalize(s, 0.7f);
        }

        private static float[] BossHurt()
        {
            var s = Buffer(0.18f);
            float[] partials = { 410f, 1033f, 1771f, 2650f };
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                foreach (var f in partials) s[i] += Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * (20f + f * 0.01f));
            }
            return Normalize(s, 0.6f);
        }

        private static float[] BossPhase()
        {
            var g = Growl(28, 1.3f, 60f, 140f, 0.8f);
            var rng = new System.Random(29);
            for (int i = 0; i < g.Length; i++)
            {
                float t = i / (float)Rate;
                g[i] = Mathf.Clamp(g[i] * 2.5f, -1f, 1f) + (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 4f) * 0.25f;
            }
            return Normalize(g, 0.9f);
        }

        private static float[] BossDeath()
        {
            var rng = new System.Random(30);
            var s = Buffer(2.4f);
            float lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += (n - lp) * Mathf.Lerp(0.3f, 0.02f, t / 2.4f);
                s[i] = lp * Mathf.Exp(-t * 1.6f) * 3f + Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(120f, 30f, t / 2.4f) * t) * Mathf.Exp(-t * 1.2f) * 0.6f;
            }
            return Normalize(s, 0.95f);
        }

        // ------------------------------------------------------------------ utilidades

        private static float[] Growl(int seed, float length, float f0, float f1, float gain)
        {
            var rng = new System.Random(seed);
            var s = Buffer(length);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float k = t / length;
                float f = Mathf.Lerp(f0, f1, k) * (1f + 0.08f * Mathf.Sin(2 * Mathf.PI * 9f * t));
                phase += f / Rate;
                float saw = 2f * (phase - Mathf.Floor(phase)) - 1f;
                float n = (float)(rng.NextDouble() * 2 - 1);
                lp += ((saw * 0.7f + n * 0.5f) - lp) * 0.18f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(k)) * (k < 0.1f ? k / 0.1f : 1f);
                s[i] = lp * env;
            }
            return Normalize(s, gain);
        }

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        private static float Square(float f, float t) => t < 0f ? 0f : (Mathf.Repeat(f * t, 1f) < 0.5f ? 1f : -1f);

        private static float Env(float t, float start, float decay) => t < start ? 0f : Mathf.Exp(-(t - start) * decay);

        internal static float[] Normalize(float[] s, float peak)
        {
            float max = 1e-6f;
            foreach (var v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float g = peak / max;
            int fade = Mathf.Min(s.Length, 256);
            for (int i = 0; i < s.Length; i++)
            {
                s[i] *= g;
                if (i >= s.Length - fade) s[i] *= (s.Length - i) / (float)fade; // sin clic final
            }
            return s;
        }

        internal static void WriteWav(string path, float[] samples)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using var fs = new FileStream(path, FileMode.Create);
            using var w = new BinaryWriter(fs);
            int dataBytes = samples.Length * 2;
            w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + dataBytes);
            w.Write(new[] { 'W', 'A', 'V', 'E' });
            w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(dataBytes);
            foreach (var v in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }
    }
}
