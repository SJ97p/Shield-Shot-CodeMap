using System.Collections.Generic;
using Fusion;

namespace Shield_Shot.GameplayCore.Network.Match
{
    /// <summary>러너의 접속자 목록으로 참가자 수를 세고 이 화면의 매치 정보를 만든다.</summary>
    internal static class LocalMatchContextBuilder
    {
        /// <summary>접속자 중 실제 플레이어 수를 센다.</summary>
        public static int CountPlayers(NetworkRunner runner)
        {
            int count = 0;

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player.IsRealPlayer)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>플레이어를 ID 순으로 진영에 배정해 새 매치 정보를 만든다.</summary>
        public static MatchContext Build(NetworkRunner runner)
        {
            List<PlayerRef> players = GetSortedActivePlayers(runner);
            List<MatchPlayerInfo> playerInfos = new();

            for (int i = 0; i < players.Count; i++)
            {
                PlayerSide side = i == 0 ? PlayerSide.Bottom : PlayerSide.Top;
                playerInfos.Add(new MatchPlayerInfo(players[i], side));
            }

            return new MatchContext(playerInfos);
        }

        private static List<PlayerRef> GetSortedActivePlayers(NetworkRunner runner)
        {
            List<PlayerRef> players = new();

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player.IsRealPlayer)
                {
                    players.Add(player);
                }
            }

            players.Sort((a, b) => a.PlayerId.CompareTo(b.PlayerId));
            return players;
        }
    }
}
