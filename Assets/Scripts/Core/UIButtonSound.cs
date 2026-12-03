using UnityEngine;
using UnityEngine.UI;

namespace Umbra
{
    /// <summary>Hace sonar un clic al pulsar el Button de este objeto.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonSound : MonoBehaviour
    {
        [SerializeField] private AudioClip clickSfx;

        private void Awake() => GetComponent<Button>().onClick.AddListener(() => AudioManager.PlaySfx(clickSfx));
    }
}
