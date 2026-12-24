using Shield_Shot.DataManagement.DataParsing;
using Shield_Shot.DataManagement.InventorySystem;
using Shield_Shot.GameplayCore.Weapon.Shield;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>만들어진 방패의 루트 오브젝트와 조작에 연결할 컴포넌트를 담는다.</summary>
    internal readonly struct SpawnedNetworkShield
    {
        public GameObject Root { get; }
        public SkillShield Skill { get; }
        public ShieldOrbitController Orbit { get; }

        public SpawnedNetworkShield(GameObject root, SkillShield skill, ShieldOrbitController orbit)
        {
            Root = root;
            Skill = skill;
            Orbit = orbit;
        }
    }

    /// <summary>네트워크 방패 프리팹을 생성하고 충돌, 공전, 방패 데이터를 설정해 준비한다.</summary>
    internal sealed class NetworkShieldFactory
    {
        private readonly Transform _mountPoint;
        private readonly Transform _orbitCenter;
        private readonly float _shieldScale;
        private readonly NetworkShieldActor _shieldActor;
        private readonly NetworkShieldPrefabResolver _prefabResolver;
        private readonly bool _allowLocalPrefabFallback;

        public NetworkShieldFactory(
            Transform mountPoint,
            Transform orbitCenter,
            float shieldScale,
            NetworkShieldActor shieldActor,
            NetworkShieldPrefabResolver prefabResolver,
            bool allowLocalPrefabFallback)
        {
            _mountPoint = mountPoint;
            _orbitCenter = orbitCenter;
            _shieldScale = shieldScale;
            _shieldActor = shieldActor;
            _prefabResolver = prefabResolver;
            _allowLocalPrefabFallback = allowLocalPrefabFallback;
        }

        /// <summary>방패를 만들어 초기화까지 하고, 프리팹이나 SkillShield가 없으면 false를 준다.</summary>
        public bool TryCreate(string shieldId, ShieldItem localData, bool enableColliders, out SpawnedNetworkShield shield)
        {
            shield = default;
            ShieldItem shieldItem = localData ?? CreateShieldItemFromId(shieldId);
            ShieldItemData shieldData = shieldItem?.ShieldData;
            GameObject prefab = _prefabResolver.Resolve(shieldId, shieldData);
            if (prefab == null && _allowLocalPrefabFallback && shieldData != null)
            {
                prefab = shieldData.ShieldPrefab;
            }

            if (prefab == null)
            {
                Debug.LogError($"[NetworkShieldFactory] Shield prefab missing. ShieldId: {shieldId}");
                return false;
            }

            // Keep the shield at scene root; ShieldOrbitController updates world position from orbit center.
            GameObject shieldObj = Object.Instantiate(
                prefab,
                _mountPoint.position,
                Quaternion.identity,
                null);
            shieldObj.transform.localScale = Vector3.one * _shieldScale;
            shieldObj.SetActive(true);
            ApplyLayerRecursively(shieldObj.transform, ResolvePvpShieldLayer());
            // 뒤의 초기화에서 예외가 나도 호출한 쪽이 이 방패를 지울 수 있게 루트를 먼저 넘긴다.
            shield = new SpawnedNetworkShield(shieldObj, null, null);

            var skillShield = shieldObj.GetComponentInChildren<SkillShield>(true);
            var orbitCtrl = shieldObj.GetComponentInChildren<ShieldOrbitController>(true);
            var netDetector = shieldObj.GetComponentInChildren<NetworkShieldColliderDetector>(true);
            var binder = shieldObj.GetComponentInChildren<ShieldSystemBinder>(true);

            if (skillShield == null)
            {
                Debug.LogError("[NetworkShieldFactory] SkillShield is missing.");
                Object.Destroy(shieldObj);
                shield = default;
                return false;
            }

            if (netDetector != null)
            {
                netDetector.InjectNetworkShieldActor(_shieldActor);
            }

            foreach (var col in shieldObj.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = enableColliders;
            }

            if (orbitCtrl != null)
            {
                orbitCtrl.SetupOrbitCenter(_orbitCenter);
            }

            if (binder != null)
            {
                binder.InitializeBinding(null, orbitCtrl);
            }

            skillShield.ApplyShieldData(shieldData, _orbitCenter, null);
            skillShield.Initialize();

            shield = new SpawnedNetworkShield(shieldObj, skillShield, orbitCtrl);
            return true;
        }

        private static ShieldItem CreateShieldItemFromId(string shieldId)
        {
            if (string.IsNullOrWhiteSpace(shieldId))
            {
                return null;
            }

            if (ItemDataParsingManager.Instance == null)
            {
                Debug.LogWarning($"[NetworkShieldFactory] ItemDataParsingManager is missing. ShieldId: {shieldId}");
                return null;
            }

            ShieldItemData shieldData = ItemDataParsingManager.Instance.GetShieldData(shieldId);
            return shieldData != null ? new ShieldItem(shieldData) : null;
        }

        private static int ResolvePvpShieldLayer()
        {
            int layer = LayerMask.NameToLayer("PvpShield");
            if (layer >= 0)
            {
                return layer;
            }

            layer = LayerMask.NameToLayer("pvpshield");
            if (layer >= 0)
            {
                return layer;
            }

            Debug.LogWarning("[NetworkShieldFactory] PvpShield layer is missing.");
            return -1;
        }

        private static void ApplyLayerRecursively(Transform target, int layer)
        {
            if (target == null || layer < 0)
            {
                return;
            }

            target.gameObject.layer = layer;
            for (int i = 0; i < target.childCount; i++)
            {
                ApplyLayerRecursively(target.GetChild(i), layer);
            }
        }
    }
}
