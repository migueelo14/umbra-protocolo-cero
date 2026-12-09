using UnityEngine;

namespace Umbra
{
    /// <summary>
    /// Desbloqueables guardados con PlayerPrefs (se recuerdan al cerrar y volver a abrir el juego).
    /// Visor de veterano: se consigue al derrotar al Boss por primera vez; el visor del Player pasa a ámbar.
    /// </summary>
    public static class Unlocks
    {
        public const string VeteranKey = "umbra.veterano";

        public static bool Veteran => PlayerPrefs.GetInt(VeteranKey, 0) == 1;

        /// <summary>Devuelve true si se acaba de desbloquear (la primera victoria).</summary>
        public static bool UnlockVeteran()
        {
            if (Veteran) return false;
            PlayerPrefs.SetInt(VeteranKey, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static void Clear()
        {
            PlayerPrefs.DeleteKey(VeteranKey);
            PlayerPrefs.Save();
        }
    }
}
