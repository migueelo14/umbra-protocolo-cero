namespace Umbra
{
    /// <summary>Capas físicas del proyecto (las crea el builder en Tags &amp; Layers).</summary>
    public static class GameLayers
    {
        public const int Ground = 6;
        public const int Player = 7;
        public const int Environment = 8;
        public const int Enemy = 9;
        public const int PlayerBullet = 10;
        public const int EnemyBullet = 11;
        public const int Pickup = 12;

        public static int Mask(params int[] layers)
        {
            int mask = 0;
            foreach (int l in layers) mask |= 1 << l;
            return mask;
        }
    }
}
