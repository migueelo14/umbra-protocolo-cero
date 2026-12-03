using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Destello de color en los renderers (al recibir daño o como aviso de ataque).
    /// Usa MaterialPropertyBlock: no crea materiales nuevos.
    /// </summary>
    public sealed class HitFlash : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] renderers;

        private MaterialPropertyBlock block;
        private float flashUntil;
        private bool flashing;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
        }

        public void Flash(Color color, float duration)
        {
            SetColor(color);
            flashUntil = Time.time + duration;
            flashing = true;
        }

        /// <summary>Color fijo hasta llamar a Clear() (telegrafiado de ataques).</summary>
        public void Hold(Color color)
        {
            SetColor(color);
            flashing = false;
        }

        public void Clear()
        {
            flashing = false;
            if (renderers == null) return;
            foreach (var r in renderers)
                if (r != null) r.SetPropertyBlock(null);
        }

        private void SetColor(Color color)
        {
            if (renderers == null) return;
            block.Clear();
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionId, color * 1.5f);
            foreach (var r in renderers)
                if (r != null) r.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (flashing && Time.time >= flashUntil) Clear();
        }
    }
}
