using Fusion;

namespace Shield_Shot.GameplayCore.Network.Match
{
    /// <summary>매치 참가자 한 명과 배정된 진영을 담는다.</summary>
    public sealed class MatchPlayerInfo
    {
        public PlayerRef PlayerRef { get; }
        public PlayerSide Side { get; }

        public MatchPlayerInfo(PlayerRef playerRef, PlayerSide side)
        {
            PlayerRef = playerRef;
            Side = side;
        }
    }
}
