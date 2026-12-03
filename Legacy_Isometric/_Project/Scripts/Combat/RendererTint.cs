using UnityEngine;

namespace Umbra.Combat
{
    /// <summary>
    /// Tinte de presentación por MaterialPropertyBlock (sin duplicar materiales):
    /// destello breve al recibir daño + tinte continuo de telegrafiado de ataque.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RendererTint : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Color telegraphColor = new Color(1f, 0.15f, 0.1f);

        private Color[] baseColors;
        private MaterialPropertyBlock block;
        private Color flashColor;
        private float flashDuration;
        private float flashRemaining;
        private float telegraph;
        private bool dirty = true;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                baseColors[i] = renderers[i].sharedMaterial != null && renderers[i].sharedMaterial.HasProperty(BaseColorId)
                    ? renderers[i].sharedMaterial.GetColor(BaseColorId)
                    : Color.white;
        }

        /// <summary>Destello de color que se desvanece en <paramref name="duration"/> segundos.</summary>
        public void Flash(Color color, float duration)
        {
            flashColor = color;
            flashDuration = Mathf.Max(0.01f, duration);
            flashRemaining = flashDuration;
            dirty = true;
        }

        /// <summary>Intensidad 0..1 del tinte de telegrafiado.</summary>
        public void SetTelegraph(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, telegraph)) return;
            telegraph = amount;
            dirty = true;
        }

        public void ResetTint()
        {
            flashRemaining = 0f;
            telegraph = 0f;
            dirty = true;
        }

        private void LateUpdate()
        {
            if (flashRemaining > 0f)
            {
                flashRemaining -= Time.deltaTime;
                dirty = true;
            }
            if (!dirty) return;
            dirty = false;

            float f = flashRemaining > 0f ? flashRemaining / flashDuration : 0f;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = Color.Lerp(baseColors[i], telegraphColor, telegraph * 0.75f);
                c = Color.Lerp(c, flashColor, f);
                renderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, c);
                renderers[i].SetPropertyBlock(block);
            }
        }
    }
}
