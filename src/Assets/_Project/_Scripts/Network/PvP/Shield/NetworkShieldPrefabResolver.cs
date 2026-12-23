using Shield_Shot.DataManagement.InventorySystem;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>방패 ID와 데이터에 맞는 네트워크용 방패 프리팹을 찾는다.</summary>
    internal sealed class NetworkShieldPrefabResolver
    {
        public const string DefaultNetworkShieldPrefabName = "Shield1";

        private readonly string _resourcesFolder;
        private readonly string _nameSuffix;

        public NetworkShieldPrefabResolver(string resourcesFolder, string nameSuffix)
        {
            _resourcesFolder = resourcesFolder;
            _nameSuffix = nameSuffix;
        }

        /// <summary>Resources 폴더에서 방패 프리팹을 찾고, 없으면 기본 방패를 찾으며 그것도 없으면 null을 준다.</summary>
        public GameObject Resolve(string shieldId, ShieldItemData shieldData)
        {
            if (string.IsNullOrWhiteSpace(_resourcesFolder))
            {
                return null;
            }

            string localPrefabName = shieldData != null && shieldData.ShieldPrefab != null
                ? shieldData.ShieldPrefab.name
                : shieldId;

            if (string.IsNullOrWhiteSpace(localPrefabName))
            {
                localPrefabName = DefaultNetworkShieldPrefabName;
            }

            string networkPrefabName = $"{localPrefabName}{_nameSuffix}";
            string resourcePath = $"{_resourcesFolder.TrimEnd('/')}/{networkPrefabName}";
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab != null)
            {
                return prefab;
            }

            if (!string.Equals(networkPrefabName, DefaultNetworkShieldPrefabName, System.StringComparison.Ordinal))
            {
                string fallbackPath = $"{_resourcesFolder.TrimEnd('/')}/{DefaultNetworkShieldPrefabName}";
                return Resources.Load<GameObject>(fallbackPath);
            }

            return null;
        }

        /// <summary>빈 방패 ID를 기본 방패 이름으로 바꾼다.</summary>
        public static string NormalizeId(string shieldId)
        {
            return !string.IsNullOrWhiteSpace(shieldId)
                ? shieldId
                : DefaultNetworkShieldPrefabName;
        }
    }
}
