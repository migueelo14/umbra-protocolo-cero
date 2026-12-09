using TMPro;
using UnityEngine;

namespace Umbra
{
    /// <summary>Puntos y tiempo de la partida en Game Over y Victoria, y el aviso «¡Nuevo récord!».</summary>
    public sealed class EndPanelInfo : MonoBehaviour
    {
        [SerializeField] private TMP_Text stats;
        [SerializeField] private TMP_Text record;

        public string StatsText => stats != null ? stats.text : "";
        public string RecordText => record != null && record.gameObject.activeSelf ? record.text : "";

        public void Show(int points, float seconds, int kills, int rank)
        {
            if (stats != null)
                stats.text = $"{RunStats.FormatPoints(points)} puntos · {RunStats.FormatTime(seconds)} · {kills} {(kills == 1 ? "enemigo" : "enemigos")}";
            if (record != null)
            {
                record.gameObject.SetActive(rank > 0);
                record.text = rank == 1 ? "¡Nuevo récord!" : $"¡Nuevo récord! Puesto {rank}";
            }
        }
    }
}
