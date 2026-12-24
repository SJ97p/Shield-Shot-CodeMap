using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>Resources 폴더에서 네트워크용 프리팹을 이름으로 찾고, 없으면 기본 프리팹으로 대신한다.</summary>
    internal static class NetworkPrefabResources
    {
        /// <summary>폴더에서 이름에 접미사를 붙인 프리팹을 찾고, 없으면 기본 이름의 프리팹을 찾는다. 기본 이름이 비었거나 찾던 이름과 같으면 null을 준다.</summary>
        public static GameObject Load(string resourcesFolder, string prefabName, string nameSuffix, string defaultPrefabName)
        {
            string networkPrefabName = $"{prefabName}{nameSuffix}";
            GameObject prefab = Resources.Load<GameObject>(BuildPath(resourcesFolder, networkPrefabName));
            if (prefab != null)
            {
                return prefab;
            }

            if (string.IsNullOrEmpty(defaultPrefabName) ||
                string.Equals(networkPrefabName, defaultPrefabName, System.StringComparison.Ordinal))
            {
                return null;
            }

            return Resources.Load<GameObject>(BuildPath(resourcesFolder, defaultPrefabName));
        }

        private static string BuildPath(string resourcesFolder, string prefabName)
        {
            return $"{resourcesFolder.TrimEnd('/')}/{prefabName}";
        }
    }
}
