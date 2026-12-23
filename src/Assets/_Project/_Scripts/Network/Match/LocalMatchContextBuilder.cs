using System;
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

        /// <summary>플레이어를 ID 순으로 진영에 배정하고 임시 이름을 붙여 새 매치 정보를 만든다.</summary>
        public static MatchContext Build(NetworkRunner runner, string sceneName)
        {
            List<PlayerRef> players = GetSortedActivePlayers(runner);
            List<MatchPlayerInfo> playerInfos = new();

            for (int i = 0; i < players.Count; i++)
            {
                PlayerRef playerRef = players[i];
                PlayerSide side = i == 0 ? PlayerSide.Bottom : PlayerSide.Top;

                playerInfos.Add(new MatchPlayerInfo(
                    userId: BuildTemporaryUserId(playerRef),
                    nickname: BuildTemporaryNickname(playerRef),
                    playerRef: playerRef,
                    side: side));
            }

            return new MatchContext(
                matchId: Guid.NewGuid().ToString("N"),
                sessionName: runner.SessionInfo != null ? runner.SessionInfo.Name : string.Empty,
                sceneName: sceneName,
                matchMode: MatchMode.PvpQuick,
                players: playerInfos);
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

        private static string BuildTemporaryUserId(PlayerRef playerRef)
        {
            return $"player-{playerRef.PlayerId}";
        }

        private static string BuildTemporaryNickname(PlayerRef playerRef)
        {
            return $"Player {playerRef.PlayerId}";
        }
    }
}
