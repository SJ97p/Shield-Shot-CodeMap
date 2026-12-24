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

        private readonly string _resourcesFolder;
        private readonly string _nameSuffix;

        public NetworkWeaponPrefabResolver(string resourcesFolder, string nameSuffix)
        {
            _resourcesFolder = resourcesFolder;
            _nameSuffix = nameSuffix;
        }

        /// <summary>Resources 폴더에서 무기 프리팹을 찾고, 없으면 기본 주무기 종류에 한해 기본 활을 찾으며 그것도 없으면 null을 준다.</summary>
        public GameObject Resolve(WeaponType type, string weaponId, WeaponItem weaponData)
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

            string defaultPrefabName = type == DefaultMainWeaponType ? DefaultMainWeaponPrefabName : null;
            return NetworkPrefabResources.Load(_resourcesFolder, localPrefabName, _nameSuffix, defaultPrefabName);
        }
    }
}
