using Shield_Shot.DataManagement.InventorySystem;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>무기 종류와 ID에 맞는 네트워크용 무기 프리팹을 찾는다.</summary>
    internal sealed class NetworkWeaponPrefabResolver
    {
        public const string DefaultMainWeaponPrefabName = "Bow1_1_1";
        public const WeaponType DefaultMainWeaponType = WeaponType.Bow;

        private readonly NetworkWeaponManager.NetworkWeaponPrefabEntry[] _weaponPrefabs;
        private readonly string _resourcesFolder;
        private readonly string _nameSuffix;

        public NetworkWeaponPrefabResolver(
            NetworkWeaponManager.NetworkWeaponPrefabEntry[] weaponPrefabs,
            string resourcesFolder,
            string nameSuffix)
        {
            _weaponPrefabs = weaponPrefabs;
            _resourcesFolder = resourcesFolder;
            _nameSuffix = nameSuffix;
        }

        /// <summary>Resources 폴더, 종류별 등록 목록 순서로 프리팹을 찾고 없으면 null을 준다.</summary>
        public GameObject Resolve(WeaponType type, string weaponId, WeaponItem weaponData)
        {
            GameObject prefab = ResolveFromResources(type, weaponId, weaponData);
            if (prefab != null)
            {
                return prefab;
            }

            if (type == WeaponType.None || _weaponPrefabs == null)
            {
                return null;
            }

            for (int i = 0; i < _weaponPrefabs.Length; i++)
            {
                if (_weaponPrefabs[i].Type == type)
                {
                    return _weaponPrefabs[i].Prefab;
                }
            }

            return null;
        }

        private GameObject ResolveFromResources(WeaponType type, string weaponId, WeaponItem weaponData)
        {
            if (string.IsNullOrWhiteSpace(_resourcesFolder))
            {
                return null;
            }

            string localPrefabName = weaponData != null &&
                weaponData.WeaponData != null &&
                weaponData.WeaponData.WeaponPrefab != null
                    ? weaponData.WeaponData.WeaponPrefab.name
                    : weaponId;

            if (string.IsNullOrWhiteSpace(localPrefabName))
            {
                return null;
            }

            string networkPrefabName = $"{localPrefabName}{_nameSuffix}";
            string resourcePath = $"{_resourcesFolder.TrimEnd('/')}/{networkPrefabName}";
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab != null)
            {
                return prefab;
            }

            if (type == DefaultMainWeaponType &&
                !string.Equals(networkPrefabName, DefaultMainWeaponPrefabName, System.StringComparison.Ordinal))
            {
                string fallbackPath = $"{_resourcesFolder.TrimEnd('/')}/{DefaultMainWeaponPrefabName}";
                return Resources.Load<GameObject>(fallbackPath);
            }

            return null;
        }
    }
}
