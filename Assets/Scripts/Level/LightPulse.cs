using UnityEngine;

namespace Umbra
{
    /// <summary>Hace «latir» una luz (reactor, alarmas). Solo decorativo.</summary>
    [RequireComponent(typeof(Light))]
    public sealed class LightPulse : MonoBehaviour
    {
        [SerializeField] private float minIntensity = 1f;
        [SerializeField] private float maxIntensity = 4f;
        [SerializeField] private float speed = 1.5f;

        private Light pulseLight;

        private void Awake() => pulseLight = GetComponent<Light>();

        private void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * speed * Mathf.PI * 2f);
            pulseLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, k);
        }
    }
}
