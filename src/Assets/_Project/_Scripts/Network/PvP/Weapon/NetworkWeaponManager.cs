using Fusion;
using Shield_Shot.GameplayCore.Weapon.Aim;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>주무기와 보조무기의 장비 정보를 동기화하고 생성, 교체, 조준 반영을 관리한다.</summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(NetworkProjectileFireHandler))]
    [RequireComponent(typeof(StatCalculator))]
    public sealed class NetworkWeaponManager : NetworkBehaviour
    {
        [System.Serializable]
#pragma warning disable 0649
        internal struct NetworkWeaponPrefabEntry
        {
            public WeaponType Type;
            public GameObject Prefab;
        }
#pragma warning restore 0649

        [Header("Weapon Slots")]
        [SerializeField] private Transform _weaponMountPoint;
        [SerializeField] private NetworkWeaponPrefabEntry[] _weaponPrefabs;
        [SerializeField] private string _networkWeaponResourcesFolder = "Prefabs/Network";
        [SerializeField] private string _networkWeaponNameSuffix = "";
        [SerializeField] private bool _allowLocalPrefabFallback;

        [Header("Spawn Visual Scale")]
        [SerializeField, Min(0.01f)] private float _spawnedWeaponScale = 1f;

        [Header("Input")]
        [SerializeField] private PlayerInputReceiver _inputReceiver;

        [Networked] private int CurrentWeaponIndex { get; set; }
        [Networked] private int MainWeaponTypeValue { get; set; }
        [Networked] private int SubWeaponTypeValue { get; set; }
        [Networked] private NetworkString<_32> MainWeaponId { get; set; }
        [Networked] private NetworkString<_32> SubWeaponId { get; set; }
        [Networked] private float MainDamage { get; set; }
        [Networked] private float MainSpeed { get; set; }
        [Networked] private float MainCriticalMultiplier { get; set; }
        [Networked] private float MainFireRate { get; set; }
        [Networked] private float SubDamage { get; set; }
        [Networked] private float SubSpeed { get; set; }
        [Networked] private float SubCriticalMultiplier { get; set; }
        [Networked] private float SubFireRate { get; set; }
        [Networked] private NetworkBool LoadoutInitialized { get; set; }
        [Networked] private Vector3 NetworkAimDirection { get; set; }

        private readonly WeaponBase[] _equippedWeapons = new WeaponBase[2];
        private readonly LocalWeaponLoadout _localLoadout = new LocalWeaponLoadout();
        private StatCalculator _statCalculator;
        private NetworkWeaponFactory _weaponFactory;
        private int _appliedWeaponIndex = -1;
        private int _builtMainTypeValue = int.MinValue;
        private int _builtSubTypeValue = int.MinValue;
        private string _builtMainWeaponId = string.Empty;
        private string _builtSubWeaponId = string.Empty;
        private Vector3 _smoothedRemoteAimDirection = Vector3.right;

        public WeaponBase CurrentWeapon => _equippedWeapons[Mathf.Clamp(CurrentWeaponIndex, 0, 1)];

        private void Awake()
        {
            _statCalculator = GetComponent<StatCalculator>();
            NetworkProjectileFireHandler fireHandler = GetComponent<NetworkProjectileFireHandler>();

            if (_weaponMountPoint == null)
            {
                _weaponMountPoint = transform;
            }

            _weaponFactory = new NetworkWeaponFactory(
                gameObject,
                fireHandler,
                _weaponMountPoint,
                _spawnedWeaponScale,
                new NetworkWeaponPrefabResolver(_weaponPrefabs, _networkWeaponResourcesFolder, _networkWeaponNameSuffix),
                _allowLocalPrefabFallback);
        }

        /// <summary>입력 권한 측이면 장비 정보를 보내고, 준비된 경우 무기를 만들어 장착한다.</summary>
        public override void Spawned()
        {
            if (Object.HasInputAuthority)
            {
                _localLoadout.Load(_weaponFactory);
                SendLoadoutToStateAuthority();
            }

            RebuildWeaponsIfNeeded();
            ApplyCurrentWeapon();
        }

        private void Update()
        {
            RebuildWeaponsIfNeeded();
            ApplyCurrentWeapon();
        }

        /// <summary>입력 권한 측에서 현재 무기의 조준 방향을 권한 측에 전달한다.</summary>
        public override void FixedUpdateNetwork()
        {
            if (!Object.HasInputAuthority)
            {
                return;
            }

            Vector3 aimDirection = NormalizeAimDirection(CurrentWeapon != null ? CurrentWeapon.AimDirection : Vector3.right);
            if (aimDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            if (Object.HasStateAuthority)
            {
                NetworkAimDirection = aimDirection;
                return;
            }

            RPC_SetAimDirection(aimDirection);
        }

        private void LateUpdate()
        {
            ApplyRemoteWeaponRotation();
        }

        /// <summary>입력 권한이 있고 다른 무기가 있으면 주무기와 보조무기를 교체한다.</summary>
        public void SwapWeapon()
        {
            if (!Object.HasInputAuthority)
            {
                return;
            }

            int nextIndex = CurrentWeaponIndex == 0 ? 1 : 0;

            if (_equippedWeapons[nextIndex] == null)
            {
                Debug.LogWarning("[NetworkWeaponManager] Swap target weapon is missing.");
                return;
            }

            if (Object.HasStateAuthority)
            {
                CurrentWeaponIndex = nextIndex;
                ApplyCurrentWeapon();
                return;
            }

            RPC_RequestSwapWeapon(nextIndex);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestSwapWeapon(int nextIndex)
        {
            CurrentWeaponIndex = Mathf.Clamp(nextIndex, 0, 1);
            ApplyCurrentWeapon();
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetAimDirection(Vector3 aimDirection)
        {
            NetworkAimDirection = NormalizeAimDirection(aimDirection);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetLoadout(
            int mainType,
            string mainWeaponId,
            float mainDamage,
            float mainSpeed,
            float mainCriticalMultiplier,
            float mainFireRate,
            int subType,
            string subWeaponId,
            float subDamage,
            float subSpeed,
            float subCriticalMultiplier,
            float subFireRate)
        {
            ApplyLoadout(
                new WeaponLoadoutValues(mainType, mainWeaponId, mainDamage, mainSpeed, mainCriticalMultiplier, mainFireRate),
                new WeaponLoadoutValues(subType, subWeaponId, subDamage, subSpeed, subCriticalMultiplier, subFireRate));
        }

        private void SendLoadoutToStateAuthority()
        {
            WeaponLoadoutValues main = _localLoadout.CreateMainValues();
            WeaponLoadoutValues sub = _localLoadout.CreateSubValues();

            if (Object.HasStateAuthority)
            {
                ApplyLoadout(main, sub);
                return;
            }

            RPC_SetLoadout(
                main.TypeValue,
                main.WeaponId,
                main.Damage,
                main.Speed,
                main.CriticalMultiplier,
                main.FireRate,
                sub.TypeValue,
                sub.WeaponId,
                sub.Damage,
                sub.Speed,
                sub.CriticalMultiplier,
                sub.FireRate);
        }

        private void ApplyLoadout(WeaponLoadoutValues main, WeaponLoadoutValues sub)
        {
            MainWeaponTypeValue = main.TypeValue;
            MainWeaponId = main.WeaponId ?? string.Empty;
            MainDamage = main.Damage;
            MainSpeed = main.Speed;
            MainCriticalMultiplier = main.CriticalMultiplier;
            MainFireRate = main.FireRate;
            SubWeaponTypeValue = sub.TypeValue;
            SubWeaponId = sub.WeaponId ?? string.Empty;
            SubDamage = sub.Damage;
            SubSpeed = sub.Speed;
            SubCriticalMultiplier = sub.CriticalMultiplier;
            SubFireRate = sub.FireRate;
            CurrentWeaponIndex = 0;
            LoadoutInitialized = true;
        }

        private void RebuildWeaponsIfNeeded()
        {
            if (!LoadoutInitialized)
            {
                return;
            }

            string mainWeaponId = MainWeaponId.ToString();
            string subWeaponId = SubWeaponId.ToString();

            if (_builtMainTypeValue == MainWeaponTypeValue &&
                _builtSubTypeValue == SubWeaponTypeValue &&
                _builtMainWeaponId == mainWeaponId &&
                _builtSubWeaponId == subWeaponId)
            {
                return;
            }

            ClearWeapon(0);
            ClearWeapon(1);

            _equippedWeapons[0] = _weaponFactory.Create((WeaponType)MainWeaponTypeValue, mainWeaponId, _localLoadout.MainWeapon);
            _equippedWeapons[1] = _weaponFactory.Create((WeaponType)SubWeaponTypeValue, subWeaponId, _localLoadout.SubWeapon);

            _builtMainTypeValue = MainWeaponTypeValue;
            _builtSubTypeValue = SubWeaponTypeValue;
            _builtMainWeaponId = mainWeaponId;
            _builtSubWeaponId = subWeaponId;
            _appliedWeaponIndex = -1;
        }

        private void ApplyCurrentWeapon()
        {
            int weaponIndex = Mathf.Clamp(CurrentWeaponIndex, 0, 1);
            if (_appliedWeaponIndex == weaponIndex)
            {
                return;
            }

            for (int i = 0; i < _equippedWeapons.Length; i++)
            {
                if (_equippedWeapons[i] == null)
                {
                    continue;
                }

                _equippedWeapons[i].Deactivate();
                _equippedWeapons[i].gameObject.SetActive(i == weaponIndex);
            }

            ApplyNetworkStats(weaponIndex);
            BindLocalInput(weaponIndex);
            _appliedWeaponIndex = weaponIndex;

            PvpWeaponActorIdentity identity = GetComponent<PvpWeaponActorIdentity>();
            string ownerText = identity != null ? $"{identity.Owner}/{identity.Side}" : "Unknown";
            WeaponBase currentWeapon = _equippedWeapons[weaponIndex];
            Debug.Log(
                $"[NetworkWeaponManager] Applied current weapon. " +
                $"Actor: {gameObject.name}, Owner/Side: {ownerText}, Index: {weaponIndex}, " +
                $"Weapon: {(currentWeapon != null ? currentWeapon.gameObject.name : "None")}, " +
                $"Active: {(currentWeapon != null && currentWeapon.gameObject.activeSelf)}");
        }

        private void ApplyNetworkStats(int weaponIndex)
        {
            float damage = weaponIndex == 0 ? MainDamage : SubDamage;
            float speed = weaponIndex == 0 ? MainSpeed : SubSpeed;
            float criticalMultiplier = weaponIndex == 0 ? MainCriticalMultiplier : SubCriticalMultiplier;

            if (_statCalculator != null)
            {
                _statCalculator.ApplyRawStats(damage, speed, 1f, 1f, criticalMultiplier);
            }
        }

        private void BindLocalInput(int weaponIndex)
        {
            if (!Object.HasInputAuthority)
            {
                return;
            }

            WeaponBase weapon = _equippedWeapons[weaponIndex];
            if (weapon == null)
            {
                return;
            }

            if (_inputReceiver == null)
            {
                _inputReceiver = FindFirstObjectByType<PlayerInputReceiver>();
            }

            if (_inputReceiver != null)
            {
                _inputReceiver.SetCurrentWeapon(weapon);
            }
        }

        private void ApplyRemoteWeaponRotation()
        {
            if (Object == null || Object.HasInputAuthority)
            {
                return;
            }

            WeaponBase weapon = CurrentWeapon;
            if (weapon == null)
            {
                return;
            }

            Vector3 targetDirection = NormalizeAimDirection(NetworkAimDirection);
            if (targetDirection.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            WeaponRotationController rotationController = weapon.GetComponent<WeaponRotationController>();
            if (rotationController == null)
            {
                return;
            }

            _smoothedRemoteAimDirection = Vector3.Slerp(
                NormalizeAimDirection(_smoothedRemoteAimDirection),
                targetDirection,
                Time.deltaTime * 20f);

            rotationController.SyncRotation(_smoothedRemoteAimDirection);
        }

        private void ClearWeapon(int index)
        {
            if (_equippedWeapons[index] == null)
            {
                return;
            }

            Destroy(_equippedWeapons[index].gameObject);
            _equippedWeapons[index] = null;
        }

        private static Vector3 NormalizeAimDirection(Vector3 direction)
        {
            direction.z = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                return Vector3.right;
            }

            return direction.normalized;
        }
    }
}
