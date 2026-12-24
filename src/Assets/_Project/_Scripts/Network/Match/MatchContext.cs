using System.Collections.Generic;
using Fusion;

namespace Shield_Shot.GameplayCore.Network.Match
{
    /// <summary>성사된 매치의 참가자와 배정된 진영을 담는다.</summary>
    public sealed class MatchContext
    {
        private readonly List<MatchPlayerInfo> _players = new();

        public IReadOnlyList<MatchPlayerInfo> Players => _players;

        public MatchContext(IEnumerable<MatchPlayerInfo> players)
        {
            if (players != null)
            {
                _players.AddRange(players);
            }
        }

        /// <summary>그 플레이어에게 배정된 진영을 주고, 참가자가 아니면 false와 없음을 준다.</summary>
        public bool TryGetSide(PlayerRef player, out PlayerSide side)
        {
            for (int i = 0; i < _players.Count; i++)
            {
                if (_players[i].PlayerRef == player)
                {
                    side = _players[i].Side;
                    return true;
                }
            }

            side = PlayerSide.None;
            return false;
        }
    }
}
