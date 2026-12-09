using UnityEngine;

namespace Umbra
{
    /// <summary>Aviso del menú «Visor de veterano desbloqueado»: solo se ve si ya se ha ganado una vez.</summary>
    public sealed class UnlockLabel : MonoBehaviour
    {
        [SerializeField] private GameObject label;

        private void OnEnable()
        {
            if (label != null) label.SetActive(Unlocks.Veteran);
        }
    }
}
