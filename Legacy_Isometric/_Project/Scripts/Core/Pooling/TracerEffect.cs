using UnityEngine;

namespace Umbra.Core.Pooling
{
    /// <summary>Trazadora de bala: línea muy breve que adelgaza hasta desaparecer.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TracerEffect : PooledEffect
    {
        private LineRenderer line;
        private float baseWidth;

        protected override void Awake()
        {
            base.Awake();
            line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            baseWidth = line.widthMultiplier;
        }

        public void SetPoints(Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
        }

        public override void Play()
        {
            base.Play();
            line.widthMultiplier = baseWidth;
        }

        protected override void Update()
        {
            line.widthMultiplier = baseWidth * (1f - Age01);
            base.Update();
        }
    }
}
