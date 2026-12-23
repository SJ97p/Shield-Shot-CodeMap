using Fusion;

namespace Shield_Shot.GameplayCore.Network.Match
{
    /// <summary>매치 참가자 한 명의 식별 정보와 배정된 진영을 담는다.</summary>
    public sealed class MatchPlayerInfo
    {
        public string UserId { get; }
        public string Nickname { get; }
        public PlayerRef PlayerRef { get; }
        public PlayerSide Side { get; }

        public MatchPlayerInfo(
            string userId,
            string nickname,
            PlayerRef playerRef,
            PlayerSide side)
        {
            UserId = userId;
            Nickname = nickname;
            PlayerRef = playerRef;
            Side = side;
        }
    }
}