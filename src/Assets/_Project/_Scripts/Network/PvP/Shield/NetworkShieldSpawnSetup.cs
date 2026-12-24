using Fusion;
using Shield_Shot.DataManagement;
using Shield_Shot.DataManagement.InventorySystem;
using Shield_Shot.InputSystem;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>방패 장비 ID를 동기화하고 각 화면에 방패를 만들어 조작과 연결한다.</summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(NetworkShieldActor))]
    public sealed class NetworkShieldSpawnSetup : NetworkBehaviour
    {
        [Header("Shield Resources")]
        [SerializeField] private string _networkShieldResourcesFolder = "Prefabs/Network";
        [SerializeField] private string _networkShieldNameSuffix = "";
        [SerializeField] private bool _allowLocalPrefabFallback;

        [Header("Mount Points")]
        [Tooltip("Initial shield spawn point, for example ShieldPoint.")]
        [SerializeField] private Transform _shieldMountPoint;

        [Tooltip("Shield orbit center. Usually the WeaponCore_Network root.")]
        [SerializeField] private Transform _playerOrbitCenter;

        [Header("Spawn Visual Scale")]
        [SerializeField, Min(0.01f)] private float _spawnedShieldScale = 0.75f;

        [Networked] private NetworkString<_32> ShieldId { get; set; }
        [Networked] private NetworkBool ShieldLoadoutInitialized { get; set; }

        private NetworkShieldActor _networkShieldActor;
        private ShieldItem _localShieldData;
        private SpawnedNetworkShield _spawnedShield;
        private string _builtShieldId = string.Empty;

        private void Awake()
        {
            _networkShieldActor = GetComponent<NetworkShieldActor>();
        }

        /// <summary>입력 권한 측이면 내 방패 ID를 권한 측에 보내고, 정보가 준비됐으면 방패를 만든다.</summary>
        public override void Spawned()
        {
            Debug.Log($"[NetworkShieldSpawnSetup] Spawned\n" +
                      $"  HasInputAuthority  = {Object.HasInputAuthority}\n" +
                      $"  HasStateAuthority  = {Object.HasStateAuthority}\n" +
                      $"  LocalPlayer        = {Runner.LocalPlayer}\n" +
                      $"  MountPoint         = {(_shieldMountPoint != null ? _shieldMountPoint.name : "NULL!")}");

            if (_shieldMountPoint == null)
            {
                Debug.LogError("[NetworkShieldSpawnSetup] Shield Mount Point is missing.");
                return;
            }

            if (_playerOrbitCenter == null)
            {
                Debug.LogWarning("[NetworkShieldSpawnSetup] Player Orbit Center is missing. Using root transform.");
                _playerOrbitCenter = transform;
            }

            if (Object.HasInputAuthority)
            {
                LoadLocalShieldData();
                SendShieldLoadoutToStateAuthority();
            }

            RebuildShieldIfNeeded();
        }

        private void Update()
        {
            RebuildShieldIfNeeded();
        }

        private void LoadLocalShieldData()
        {
            _localShieldData = PlayerIngameLoadData.ShieldItem as ShieldItem;
            if (_localShieldData != null)
            {
                return;
            }

            if (PlayerDataManager.Instance == null)
            {
                Debug.LogWarning("[NetworkShieldSpawnSetup] PlayerDataManager is missing.");
                return;
            }

            _localShieldData = PlayerDataManager.Instance.GetShield() as ShieldItem;
        }

        private void SendShieldLoadoutToStateAuthority()
        {
            string shieldId = GetShieldId(_localShieldData);

            if (Object.HasStateAuthority)
            {
                ApplyShieldLoadout(shieldId);
                return;
            }

            RPC_SetShieldLoadout(shieldId);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_SetShieldLoadout(string shieldId)
        {
            ApplyShieldLoadout(shieldId);
        }

        private void ApplyShieldLoadout(string shieldId)
        {
            ShieldId = shieldId ?? string.Empty;
            ShieldLoadoutInitialized = true;
        }

        private void RebuildShieldIfNeeded()
        {
            if (!ShieldLoadoutInitialized)
            {
                return;
            }

            string shieldId = NetworkShieldPrefabResolver.NormalizeId(ShieldId.ToString());
            if (_spawnedShield.Root != null && _builtShieldId == shieldId)
            {
                return;
            }

            ClearShield();
            if (SpawnShield(shieldId))
            {
                _builtShieldId = shieldId;
            }
        }

        private bool SpawnShield(string shieldId)
        {
            NetworkShieldFactory shieldFactory = new NetworkShieldFactory(
                _shieldMountPoint,
                _playerOrbitCenter,
                _spawnedShieldScale,
                _networkShieldActor,
                new NetworkShieldPrefabResolver(_networkShieldResourcesFolder, _networkShieldNameSuffix),
                _allowLocalPrefabFallback);

            bool enableColliders = Object.HasStateAuthority || Object.HasInputAuthority;
            // out에 필드를 바로 넘겨, 생성 도중 예외가 나도 다음 갱신에서 만들던 방패를 지운다.
            if (!shieldFactory.TryCreate(shieldId, _localShieldData, enableColliders, out _spawnedShield))
            {
                return false;
            }

            if (Object.HasInputAuthority)
            {
                var inputReceiver = FindFirstObjectByType<PlayerInputReceiver>();
                if (inputReceiver != null)
                {
                    inputReceiver.SetCurrentShield(_spawnedShield.Skill);
                }
                else
                {
                    Debug.LogWarning("[NetworkShieldSpawnSetup] PlayerInputReceiver is missing.");
                }

                _networkShieldActor?.InjectShieldReferences(_spawnedShield.Skill, _spawnedShield.Orbit);
                Debug.Log("[NetworkShieldSpawnSetup] Local shield initialized.");
            }
            else
            {
                _networkShieldActor?.InjectRemoteShieldReferences(_spawnedShield.Orbit);
                Debug.Log("[NetworkShieldSpawnSetup] Remote shield visual initialized.");
            }

            return true;
        }

        private void ClearShield()
        {
            if (_spawnedShield.Root == null)
            {
                return;
            }

            Destroy(_spawnedShield.Root);
            _spawnedShield = default;
        }

        private static string GetShieldId(ShieldItem item)
        {
            return item != null && item.ShieldData != null
                ? item.ShieldData.ItemID
                : string.Empty;
        }
    }
}
