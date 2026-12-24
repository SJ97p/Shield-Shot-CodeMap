using Fusion;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>러너에 등록된 플레이어 객체에서 필요한 컴포넌트를 찾는다.</summary>
    internal static class PvpPlayerObjects
    {
        /// <summary>그 플레이어로 등록된 객체에서 컴포넌트를 찾아 주며, 러너가 멈췄거나 객체나 컴포넌트가 없으면 false를 준다.</summary>
        public static bool TryGet<T>(NetworkRunner runner, PlayerRef player, out T component) where T : Component
        {
            component = null;

            return runner != null &&
                   runner.IsRunning &&
                   runner.TryGetPlayerObject(player, out NetworkObject playerObject) &&
                   playerObject != null &&
                   playerObject.TryGetComponent(out component);
        }

        /// <summary>이 기기의 플레이어로 등록된 객체에서 컴포넌트를 찾아 준다.</summary>
        public static bool TryGetLocal<T>(NetworkRunner runner, out T component) where T : Component
        {
            component = null;

            return runner != null &&
                   runner.IsRunning &&
                   TryGet(runner, runner.LocalPlayer, out component);
        }

        /// <summary>이 기기의 플레이어가 아닌 플레이어로 등록된 객체에서 컴포넌트를 찾아 준다.</summary>
        public static bool TryGetOpponent<T>(NetworkRunner runner, out T component) where T : Component
        {
            component = null;

            if (runner == null || !runner.IsRunning)
            {
                return false;
            }

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player != runner.LocalPlayer && TryGet(runner, player, out component))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>접속한 실제 플레이어 가운데 객체가 등록된 수를 센다.</summary>
        public static int Count(NetworkRunner runner)
        {
            if (runner == null || !runner.IsRunning)
            {
                return 0;
            }

            int count = 0;

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (runner.TryGetPlayerObject(player, out NetworkObject playerObject) && playerObject != null)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
