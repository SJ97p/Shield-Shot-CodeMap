using Shield_Shot.DataManagement;
using Shield_Shot.DataManagement.InventorySystem;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>로컬 플레이어가 고른 무기 두 개를 읽어 네트워크 전송 값으로 바꾼다.</summary>
    internal sealed class LocalWeaponLoadout
    {
        public WeaponItem MainWeapon { get; private set; }
        public WeaponItem SubWeapon { get; private set; }

        private bool _usesDefaultSubWeapon;

        /// <summary>장착한 무기를 읽고, 대전용 프리팹이 없는 무기는 기본 활로 바꾼다.</summary>
        public void Load(NetworkWeaponFactory weaponFactory)
        {
            ReadEquippedWeapons();

            // 주무기는 비워 두면 CreateMainValues가 기본 활로 채운다.
            if (!CanUse(MainWeapon, weaponFactory))
            {
                MainWeapon = null;
            }

            _usesDefaultSubWeapon = !CanUse(SubWeapon, weaponFactory);
            if (_usesDefaultSubWeapon)
            {
                SubWeapon = null;
            }
        }

        // 게임 진입 데이터를 먼저 보고, 둘 다 없으면 플레이어 데이터에서 읽는다.
        private void ReadEquippedWeapons()
        {
            MainWeapon = PlayerIngameLoadData.MainWeaponItem as WeaponItem;
            SubWeapon = PlayerIngameLoadData.SubWeaponItem as WeaponItem;

            if (MainWeapon != null || SubWeapon != null)
            {
                return;
            }

            if (PlayerDataManager.Instance == null)
            {
                Debug.LogWarning("[NetworkWeaponManager] PlayerDataManager is missing.");
                return;
            }

            MainWeapon = PlayerDataManager.Instance.GetMainWeapon() as WeaponItem;
            SubWeapon = PlayerDataManager.Instance.GetSubWeapon() as WeaponItem;
        }

        /// <summary>주무기의 전송 값을 만들며, 종류나 ID가 없으면 기본 주무기로 채운다.</summary>
        public WeaponLoadoutValues CreateMainValues()
        {
            int typeValue = ToWeaponTypeValue(MainWeapon);
            if (typeValue == (int)WeaponType.None)
            {
                typeValue = (int)NetworkWeaponPrefabResolver.DefaultMainWeaponType;
            }

            return CreateValues(typeValue, NormalizeMainWeaponId(GetWeaponId(MainWeapon)), MainWeapon);
        }

        /// <summary>보조무기의 전송 값을 만들며, 무기가 없으면 종류를 None으로, 기본 활로 바꿨으면 그 값으로 둔다.</summary>
        public WeaponLoadoutValues CreateSubValues()
        {
            if (_usesDefaultSubWeapon)
            {
                return CreateValues(
                    (int)NetworkWeaponPrefabResolver.DefaultMainWeaponType,
                    NetworkWeaponPrefabResolver.DefaultMainWeaponPrefabName,
                    null);
            }

            return CreateValues(ToWeaponTypeValue(SubWeapon), GetWeaponId(SubWeapon), SubWeapon);
        }

        private static bool CanUse(WeaponItem item, NetworkWeaponFactory weaponFactory)
        {
            WeaponType type = (WeaponType)ToWeaponTypeValue(item);
            if (type == WeaponType.None || weaponFactory.HasPrefab(type, GetWeaponId(item), item))
            {
                return true;
            }

            Debug.LogWarning($"[NetworkWeaponManager] No PvP prefab for type: {type}, id: {GetWeaponId(item)}. Using the default bow.");
            return false;
        }

        private static WeaponLoadoutValues CreateValues(int typeValue, string weaponId, WeaponItem item)
        {
            return new WeaponLoadoutValues(
                typeValue,
                weaponId,
                item != null ? item.FinalDamage : 10f,
                item != null ? item.FinalSpeed : 15f,
                item != null ? item.FinalCriticalDamageMultiplier : 2f,
                item != null ? item.FinalFireRate : 0.5f);
        }

        private static int ToWeaponTypeValue(WeaponItem item)
        {
            if (item == null || item.WeaponData == null)
            {
                return (int)WeaponType.None;
            }

            WeaponType type = item.WeaponData.weaponType;
            if (type == WeaponType.None)
            {
                type = item.WeaponData.Type;
            }

            return (int)type;
        }

        private static string GetWeaponId(WeaponItem item)
        {
            return item != null && item.WeaponData != null
                ? item.WeaponData.ItemID
                : string.Empty;
        }

        private static string NormalizeMainWeaponId(string weaponId)
        {
            return !string.IsNullOrWhiteSpace(weaponId)
                ? weaponId
                : NetworkWeaponPrefabResolver.DefaultMainWeaponPrefabName;
        }
    }

    /// <summary>무기 한 칸을 네트워크로 보낼 때 쓰는 값을 담는다.</summary>
    internal readonly struct WeaponLoadoutValues
    {
        public readonly int TypeValue;
        public readonly string WeaponId;
        public readonly float Damage;
        public readonly float Speed;
        public readonly float CriticalMultiplier;
        public readonly float FireRate;

        public WeaponLoadoutValues(
            int typeValue,
            string weaponId,
            float damage,
            float speed,
            float criticalMultiplier,
            float fireRate)
        {
            TypeValue = typeValue;
            WeaponId = weaponId;
            Damage = damage;
            Speed = speed;
            CriticalMultiplier = criticalMultiplier;
            FireRate = fireRate;
        }
    }
}
