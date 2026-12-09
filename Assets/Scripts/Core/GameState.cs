namespace Umbra
{
    /// <summary>Estados de la partida que gestiona el GameController.</summary>
    /// <remarks>Cinematic: cinemática en curso (nadie se mueve ni recibe daño).</remarks>
    public enum GameState { Menu, Playing, Paused, GameOver, Victory, Cinematic }
}
