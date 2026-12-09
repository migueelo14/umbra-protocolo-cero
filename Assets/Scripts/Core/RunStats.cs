using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Datos de la partida en curso para los récords: tiempo jugado (sin contar la pausa),
    /// enemigos abatidos y puntos. Se pone a cero al pulsar Jugar, Reintentar o Volver a jugar.
    /// Puntos: 100 por enemigo, 2000 por el Boss y, al ganar, 10 por punto de vida que quede
    /// más un extra por acabar rápido (hasta 2000).
    /// </summary>
    public static class RunStats
    {
        public const int PointsPerEnemy = 100;
        public const int PointsBoss = 2000;

        public static float Seconds { get; private set; }
        public static int Kills { get; private set; }
        public static int Points { get; private set; }

        public static void Reset()
        {
            Seconds = 0f;
            Kills = 0;
            Points = 0;
        }

        public static void AddTime(float seconds) => Seconds += Mathf.Max(0f, seconds);

        public static void AddKill(bool boss)
        {
            Kills++;
            Points += boss ? PointsBoss : PointsPerEnemy;
        }

        /// <summary>Extra al ganar: vida restante y rapidez.</summary>
        public static int VictoryBonus(int healthLeft)
        {
            int speed = Mathf.Clamp(Mathf.RoundToInt((600f - Seconds) * 4f), 0, 2000);
            return healthLeft * 10 + speed;
        }

        public static void AddPoints(int points) => Points += Mathf.Max(0, points);

        /// <summary>2350 → «2.350» (separador de miles español, sin depender de la cultura del sistema).</summary>
        public static string FormatPoints(int points) =>
            points.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", ".");

        public static string FormatTime(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
