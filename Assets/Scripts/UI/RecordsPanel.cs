using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Pantalla Récords (desde el menú o desde Victoria): las 5 mejores partidas con
    /// Puesto, Puntos, Tiempo, Resultado y Fecha. La partida recién jugada se marca con «»»
    /// y en ámbar (no solo con el color).
    /// </summary>
    public sealed class RecordsPanel : UIModal
    {
        /// <summary>Cada fila: Puesto, Puntos, Tiempo, Resultado, Fecha.</summary>
        [SerializeField] private TMP_Text[] cells = new TMP_Text[RecordBook.Capacity * 5];
        [SerializeField] private GameObject[] rows = new GameObject[RecordBook.Capacity];
        [SerializeField] private TMP_Text emptyText;
        [Tooltip("Desactivado si no hay récords. Pide pulsarlo dos veces (se puede deshacer no pulsando).")]
        [SerializeField] private Button clearButton;
        [SerializeField] private TMP_Text clearLabel;

        private float confirmUntil = -1f;
        private const string ClearText = "Borrar récords";
        private const string ConfirmText = "¿Seguro? Pulsa otra vez";

        private static readonly Color Normal = new Color(0.94f, 0.94f, 0.94f);
        private static readonly Color Highlight = new Color(1f, 0.71f, 0.18f);

        /// <summary>Puesto conseguido en la última partida (0 = ninguno). Lo pone GameController.</summary>
        public static int LastRank { get; set; }

        protected override void OnOpened()
        {
            confirmUntil = -1f;
            Refresh();
        }

        private void Update()
        {
            if (confirmUntil > 0f && Time.unscaledTime > confirmUntil)
            {
                confirmUntil = -1f;
                if (clearLabel != null) clearLabel.text = ClearText;
            }
        }

        /// <summary>Primer toque: pide confirmación 3 s. Segundo toque: borra.</summary>
        public void ClearRecords()
        {
            if (confirmUntil < 0f)
            {
                confirmUntil = Time.unscaledTime + 3f;
                if (clearLabel != null) clearLabel.text = ConfirmText;
                return;
            }
            confirmUntil = -1f;
            RecordBook.Clear();
            LastRank = 0;
            Refresh();
            PanelFocus.SelectFirst(gameObject);
        }

        public void Refresh()
        {
            var entries = RecordBook.Entries;
            if (emptyText != null) emptyText.gameObject.SetActive(entries.Count == 0);
            if (clearButton != null) clearButton.interactable = entries.Count > 0;
            if (clearLabel != null && confirmUntil < 0f) clearLabel.text = ClearText;
            for (int r = 0; r < rows.Length; r++)
            {
                bool has = r < entries.Count;
                if (rows[r] != null) rows[r].SetActive(has);
                if (!has) continue;
                var e = entries[r];
                bool mine = LastRank == r + 1;
                string[] values =
                {
                    mine ? $"» {r + 1}" : $"{r + 1}",
                    RunStats.FormatPoints(e.points),
                    RunStats.FormatTime(e.seconds),
                    e.result,
                    e.date,
                };
                for (int c = 0; c < 5; c++)
                {
                    var cell = cells[r * 5 + c];
                    if (cell == null) continue;
                    cell.text = values[c];
                    cell.color = mine ? Highlight : Normal;
                    cell.fontStyle = mine ? FontStyles.Bold : FontStyles.Normal;
                }
            }
        }
    }
}
