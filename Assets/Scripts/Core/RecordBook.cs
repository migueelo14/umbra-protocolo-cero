using System;
using System.Collections.Generic;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Las 5 mejores partidas, ordenadas por puntos (de más a menos; si empatan, gana la más rápida).
    /// Se guardan en PlayerPrefs como JSON, así que siguen ahí al cerrar el juego.
    /// </summary>
    public static class RecordBook
    {
        public const int Capacity = 5;
        private const string Key = "umbra.records";

        [Serializable]
        public sealed class Entry
        {
            public int points;
            public float seconds;
            /// <summary>"Victoria", "Nivel 1" o "Nivel 2" (dónde acabó la partida).</summary>
            public string result;
            /// <summary>dd/MM/yyyy</summary>
            public string date;
        }

        [Serializable]
        private sealed class Table
        {
            public List<Entry> entries = new List<Entry>();
        }

        public static IReadOnlyList<Entry> Entries => Load().entries;

        /// <summary>
        /// Guarda la partida si entra en el top 5. Devuelve el puesto (1..5) o 0 si no entra.
        /// Una partida con 0 puntos no cuenta como récord.
        /// </summary>
        public static int Submit(int points, float seconds, string result)
        {
            if (points <= 0) return 0;
            var table = Load();
            var entry = new Entry
            {
                points = points,
                seconds = seconds,
                result = result,
                date = DateTime.Now.ToString("dd/MM/yyyy"),
            };
            table.entries.Add(entry);
            table.entries.Sort(Compare);
            if (table.entries.Count > Capacity) table.entries.RemoveRange(Capacity, table.entries.Count - Capacity);
            int rank = table.entries.IndexOf(entry) + 1;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(table));
            PlayerPrefs.Save();
            return rank;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        private static int Compare(Entry a, Entry b)
        {
            int byPoints = b.points.CompareTo(a.points);
            return byPoints != 0 ? byPoints : a.seconds.CompareTo(b.seconds);
        }

        private static Table Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new Table();
            try
            {
                return JsonUtility.FromJson<Table>(json) ?? new Table();
            }
            catch (ArgumentException)
            {
                return new Table();
            }
        }
    }
}
