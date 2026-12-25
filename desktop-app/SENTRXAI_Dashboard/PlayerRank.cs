using System.Windows.Media;

namespace SENTRXAI_Dashboard
{
    /// <summary>A rank that depends only on the player's kill/death ratio.</summary>
    public class PlayerRank
    {
        private static readonly PlayerRank Bronze = new PlayerRank("BRONZE", "#CD7F32");
        private static readonly PlayerRank Silver = new PlayerRank("SILVER", "#C0C0C0");
        private static readonly PlayerRank Gold = new PlayerRank("GOLD", "#FFD700");
        private static readonly PlayerRank Diamond = new PlayerRank("DIAMOND", "#B9F2FF");

        private PlayerRank(string name, string color)
        {
            Name = name;
            Color = StatusColors.Create(color);
        }

        public string Name { get; private set; }
        public Brush Color { get; private set; }

        public static PlayerRank For(double kd)
        {
            if (kd >= 3) return Diamond;
            if (kd >= 2) return Gold;
            if (kd >= 1) return Silver;
            return Bronze;
        }
    }
}
