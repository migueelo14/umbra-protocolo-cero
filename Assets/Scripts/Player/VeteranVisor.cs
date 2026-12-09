using UnityEngine;

namespace Umbra
{
    /// <summary>Si el visor de veterano está desbloqueado (Unlocks), pinta el visor del Player de ámbar.</summary>
    public sealed class VeteranVisor : MonoBehaviour
    {
        [SerializeField] private Renderer visor;
        [SerializeField] private Color color = new Color(1f, 0.75f, 0.2f);
        [SerializeField] private float emission = 1.3f;

        public bool Applied { get; private set; }

        private void Start()
        {
            if (!Unlocks.Veteran || visor == null) return;
            var block = new MaterialPropertyBlock();
            visor.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_EmissionColor", color * emission);
            visor.SetPropertyBlock(block);
            Applied = true;
        }
    }
}
