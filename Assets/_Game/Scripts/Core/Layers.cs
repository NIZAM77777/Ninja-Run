namespace LittleNinja
{
    /// <summary>Physics layers. Indices must match ProjectSettings/TagManager (set by Little Ninja > Setup Project).</summary>
    public static class Layers
    {
        public const int Ground = 6;
        public const int OneWay = 7;
        public const int Player = 8;
        public const int Enemy = 9;
        public const int Trigger = 10;

        public const int GroundMask = 1 << Ground;
        public const int OneWayMask = 1 << OneWay;
        public const int SolidMask = GroundMask | OneWayMask;
        public const int PlayerMask = 1 << Player;
        public const int EnemyMask = 1 << Enemy;
    }
}
