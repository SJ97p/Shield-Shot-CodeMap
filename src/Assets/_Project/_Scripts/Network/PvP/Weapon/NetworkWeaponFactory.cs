using Shield_Shot.DataManagement.DataParsing;
using Shield_Shot.DataManagement.InventorySystem;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>네트워크 무기 프리팹을 생성하고 무기 데이터와 발사 담당을 넣어 준비한다.</summary>
    internal sealed class NetworkWeaponFactory
    {
        private readonly GameObject _owner;
        private readonly NetworkProjectileFireHandler _fireHandler;
        private readonly Transform _mountPoint;
        private readonly float _weaponScale;
        private readonly NetworkWeaponPrefabResolver _prefabResolver;
        private readonly bool _allowLocalPrefabFallback;

        public NetworkWeaponFactory(
            GameObject owner,
            NetworkProjectileFireHandler fireHandler,
            Transform mountPoint,
            float weaponScale,
            NetworkWeaponPrefabResolver prefabResolver,
            bool allowLocalPrefabFallback)
        {
            _owner = owner;
            _fireHandler = fireHandler;
            _mountPoint = mountPoint;
            _weaponScale = weaponScale;
            _prefabResolver = prefabResolver;
            _allowLocalPrefabFallback = allowLocalPrefabFallback;
        }

        /// <summary>무기를 만들어 꺼진 상태로 주고, 종류가 None이거나 프리팹을 못 찾으면 null을 준다.</summary>
        public WeaponBase Create(WeaponType type, string weaponId, WeaponItem localData)
        {
            if (type == WeaponType.None)
            {
                return null;
            }

            WeaponItem weaponData = localData ?? CreateWeaponItemFromId(weaponId);
            GameObject prefab = FindPrefab(type, weaponId, weaponData, localData);
            if (prefab == null)
            {
                Debug.LogWarning($"[NetworkWeaponManager] Network weapon prefab is missing for type: {type}, id: {weaponId}");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, _mountPoint);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * _weaponScale;
            LogCreatedWeapon(type, weaponId, prefab, instance);

            WeaponBase weapon = instance.GetComponentInChildren<WeaponBase>();
            if (weapon == null)
            {
                Debug.LogWarning($"[NetworkWeaponManager] WeaponBase is missing on prefab: {prefab.name}");
                return null;
            }

            weapon.SetProjectileFireHandler(_fireHandler);
            ApplyWeaponDataIfAvailable(instance, weapon, weaponData);
            weapon.Initialize();
            instance.SetActive(false);
            return weapon;
        }

        /// <summary>장착한 무기를 대전에서 만들 프리팹이 있는지 알려준다.</summary>
        public bool HasPrefab(WeaponType type, string weaponId, WeaponItem localData)
        {
            return FindPrefab(type, weaponId, localData, localData) != null;
        }

        private GameObject FindPrefab(WeaponType type, string weaponId, WeaponItem weaponData, WeaponItem localData)
        {
            GameObject prefab = _prefabResolver.Resolve(type, weaponId, weaponData);
            if (prefab == null && _allowLocalPrefabFallback && localData != null && localData.WeaponData != null)
            {
                prefab = localData.WeaponData.WeaponPrefab;
            }

            return prefab;
        }

        private static WeaponItem CreateWeaponItemFromId(string weaponId)
        {
            if (string.IsNullOrWhiteSpace(weaponId))
            {
                return null;
            }

            if (ItemDataParsingManager.Instance == null)
            {
                Debug.LogWarning($"[NetworkWeaponManager] ItemDataParsingManager is missing. WeaponId: {weaponId}");
                return null;
            }

            WeaponItemData weaponData = ItemDataParsingManager.Instance.GetWeaponData(weaponId);
            return weaponData != null ? new WeaponItem(weaponData) : null;
        }

        private static void ApplyWeaponDataIfAvailable(GameObject instance, WeaponBase weapon, WeaponItem weaponData)
        {
            if (weaponData == null)
            {
                return;
            }

            StatCalculator weaponStatCalculator = instance.GetComponentInChildren<StatCalculator>();
            if (weaponStatCalculator != null)
            {
                weaponStatCalculator.ApplyWeaponData(weaponData);
            }

            weapon.ApplyWeaponData(weaponData);
        }

        private void LogCreatedWeapon(WeaponType type, string weaponId, GameObject prefab, GameObject instance)
        {
            PvpWeaponActorIdentity identity = _owner.GetComponent<PvpWeaponActorIdentity>();
            string ownerText = identity != null ? $"{identity.Owner}/{identity.Side}" : "Unknown";
            Debug.Log(
                $"[NetworkWeaponManager] Created weapon prefab. " +
                $"Actor: {_owner.name}, Owner/Side: {ownerText}, Type: {type}, Id: {weaponId}, " +
                $"Prefab: {prefab.name}, Instance: {instance.name}, " +
                $"LocalPosition: {instance.transform.localPosition}, LocalScale: {instance.transform.localScale}, " +
                $"WorldPosition: {instance.transform.position}");
        }
    }
}
