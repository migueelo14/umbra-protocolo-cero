using UnityEngine;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>
    /// Clic del botón UMBRA. Al pulsarlo suena «clic». En el juego, el AudioManager se conecta
    /// a <see cref="Reproductor"/> para aplicar el volumen de efectos de Opciones; en otro
    /// proyecto (sin AudioManager) suena con un AudioSource propio, así el prefab funciona solo.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class BotonSonido : MonoBehaviour
    {
        [Tooltip("Sonido al pulsar el botón.")]
        [SerializeField] private AudioClip clic;

        /// <summary>Quién reproduce el sonido. Null = AudioSource propio del prefab.</summary>
        public static System.Action<AudioClip> Reproductor;

        private static AudioSource fuente;

        public AudioClip Clic => clic;

        private void Awake() => GetComponent<Button>().onClick.AddListener(Sonar);

        public void Sonar()
        {
            if (clic == null) return;
            if (Reproductor != null)
            {
                Reproductor(clic);
                return;
            }
            if (fuente == null)
            {
                var go = new GameObject("BotonSonido_Audio");
                if (Application.isPlaying) DontDestroyOnLoad(go);
                fuente = go.AddComponent<AudioSource>();
                fuente.playOnAwake = false;
                fuente.spatialBlend = 0f;
            }
            fuente.PlayOneShot(clic);
        }
    }
}
