namespace Umbra
{
    /// <summary>
    /// Guarda la vida y la munición del Player al pasar de Nivel1 a Nivel2.
    /// Regla (GDD): se conservan entre niveles; Reiniciar o volver al menú lo borra todo.
    /// </summary>
    public static class PlayerSession
    {
        public static bool HasData { get; private set; }
        public static int Health { get; private set; }
        public static int Magazine { get; private set; }
        public static int Reserve { get; private set; }

        public static void Save(int health, int magazine, int reserve)
        {
            HasData = true;
            Health = health;
            Magazine = magazine;
            Reserve = reserve;
        }

        public static void Reset() => HasData = false;
    }
}
