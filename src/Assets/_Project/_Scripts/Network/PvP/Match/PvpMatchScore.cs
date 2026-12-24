using Shield_Shot.GameplayCore.Network.Match;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>양쪽 점수와 목표 점수로 매치의 승자를 판정한다.</summary>
    public static class PvpMatchScore
    {
        /// <summary>목표 점수에 닿은 진영을 주며, 둘 다 닿았으면 아래쪽을, 아직 아무도 닿지 않았으면 없음을 준다.</summary>
        public static PlayerSide ResolveWinner(int bottomScore, int topScore, int targetScore)
        {
            if (bottomScore >= targetScore)
            {
                return PlayerSide.Bottom;
            }

            if (topScore >= targetScore)
            {
                return PlayerSide.Top;
            }

            return PlayerSide.None;
        }
    }
}
