using TMPro;
using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Raíz del prefab BotonUmbra: el texto del botón es una propiedad del prefab, así que cada
    /// instancia escribe el suyo en el Inspector (JUGAR, Continuar...) sin abrir el hijo «Texto».
    /// El resto (color, fuente, tamaño, estados y sonido) viene del prefab.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BotonUmbra : MonoBehaviour
    {
        [Tooltip("Texto del botón en esta pantalla.")]
        [SerializeField] private string texto = "JUGAR";
        [SerializeField] private TMP_Text etiqueta;

        public string Texto
        {
            get => texto;
            set
            {
                texto = value;
                Aplicar();
            }
        }

        private void Awake() => Aplicar();

        private void OnValidate() => Aplicar();

        private void Aplicar()
        {
            if (etiqueta != null && etiqueta.text != texto) etiqueta.text = texto;
        }
    }
}
