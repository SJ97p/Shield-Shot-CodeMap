using Fusion;
using Shield_Shot.GameplayCore.Network.Match;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>발사 요청을 받아 증강이 적용된 네트워크 투사체를 권한 측에서 생성한다.</summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(PlayerStatus))]
    [RequireComponent(typeof(StatCalculator))]
    public sealed class NetworkProjectileFireHandler : NetworkBehaviour, IProjectileFireHandler, IProjectileAimPredictionProvider
    {
        [Header("Projectile")]
        [SerializeField] private NetworkObject _projectilePrefab;
        [SerializeField] private float _spawnForwardOffset = 0.35f;

        private PlayerStatus _playerStatus;
        private StatCalculator _statCalculator;
        private PvpWeaponActorIdentity _weaponIdentity;
        private PvpProjectileAugmentSnapshotProvider _augmentSnapshotProvider;
        private PvpMatchStateController _matchStateController;
        private readonly NetworkProjectileAugmentApplier _augmentApplier = new NetworkProjectileAugmentApplier();

        private void Awake()
        {
            _playerStatus = GetComponent<PlayerStatus>();
            _statCalculator = GetComponent<StatCalculator>();
            _weaponIdentity = GetComponent<PvpWeaponActorIdentity>();
            _augmentSnapshotProvider = GetComponent<PvpProjectileAugmentSnapshotProvider>();
        }

        /// <summary>전투 중에 투사체를 발사하며, 치명타는 인자 대신 최대 충전 여부로 정한다.</summary>
        public void Fire(Transform firePoint, Vector3 aimDirection, float chargeRatio, bool isCritical)
        {
            if (Object == null || !Object.HasInputAuthority)
            {
                return;
            }

            if (!CanFireInCurrentMatchState())
            {
                Debug.Log("[NetworkProjectileFireHandler] Fire blocked by match state.");
                return;
            }

            if (firePoint == null)
            {
                Debug.LogWarning("[NetworkProjectileFireHandler] FirePoint is missing.");
                return;
            }

            Vector3 worldDirection = ToWorldXZ(aimDirection);
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                worldDirection = firePoint.forward;
                worldDirection.y = 0f;
                worldDirection = worldDirection.sqrMagnitude > 0.0001f
                    ? worldDirection.normalized
                    : Vector3.forward;
            }

            PvpProjectileAugmentPayload payload = CreateAugmentPayload();

            Debug.Log(payload.HasAnyAugment
                ? "[NetworkProjectileFireHandler] Fire with augment payload."
                : "[NetworkProjectileFireHandler] Fire with empty augment payload.");

            isCritical = (chargeRatio >= 0.99f);

            if (Object.HasStateAuthority)
            {
                SpawnProjectile(GetSpawnPosition(firePoint.position, worldDirection), worldDirection, chargeRatio, isCritical, payload);
                return;
            }


            RPC_RequestFire(GetSpawnPosition(firePoint.position, worldDirection), worldDirection, chargeRatio, isCritical, payload);
        }

        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestFire(
    Vector3 position,
    Vector3 worldDirection,
    float chargeRatio,
    bool isCritical,
    PvpProjectileAugmentPayload payload)
        {
            if (!CanFireInCurrentMatchState())
            {
                Debug.Log("[NetworkProjectileFireHandler] RPC fire blocked by match state.");
                return;
            }

            SpawnProjectile(position, worldDirection, chargeRatio, isCritical, payload);
        }

        private void SpawnProjectile(
    Vector3 position,
    Vector3 worldDirection,
    float chargeRatio,
    bool isCritical,
    PvpProjectileAugmentPayload payload)
        {
            if (_projectilePrefab == null)
            {
                Debug.LogWarning("[NetworkProjectileFireHandler] Projectile prefab is missing.");
                return;
            }

            if (_playerStatus == null || _statCalculator == null)
            {
                Debug.LogWarning("[NetworkProjectileFireHandler] Required references are missing.");
                return;
            }

            Quaternion rotation = Quaternion.LookRotation(worldDirection, Vector3.up);
            ProjectileStats finalStats = _statCalculator.Calculate(chargeRatio, isCritical);
            Debug.Log($"[NetworkProjectileFireHandler] Spawn network projectile. Authority: {Object.InputAuthority}, Position: {position}, Direction: {worldDirection}, Speed: {finalStats.Speed}, Critical: {isCritical}");
            LogFireAlignmentDiagnostics(position, worldDirection);

            Runner.Spawn(
                _projectilePrefab,
                position,
                rotation,
                Object.InputAuthority,
                (_, spawnedObject) =>
                {
                    if (!spawnedObject.TryGetComponent(out ProjectileBase projectile))
                    {
                        Debug.LogWarning("[NetworkProjectileFireHandler] Spawned object does not have ProjectileBase.");
                        return;
                    }
                    if (spawnedObject.TryGetComponent(out NetworkProjectileIdentity projectileIdentity))
                    {
                        PlayerRef owner = _weaponIdentity != null ? _weaponIdentity.Owner : Object.InputAuthority;
                        PlayerSide ownerSide = _weaponIdentity != null ? _weaponIdentity.Side : PlayerSide.Bottom;

                        projectileIdentity.Initialize(owner, ownerSide);
                    }
                    else
                    {
                        Debug.LogWarning("[NetworkProjectileFireHandler] Spawned object does not have NetworkProjectileIdentity.");
                    }

                    projectile.IsCritical = isCritical;
                    projectile.ChargeRatio = chargeRatio;
                    projectile.ProjectileDamage = finalStats.Damage;
                    projectile.BaseSpeed = finalStats.Speed;
                    projectile.Velocity = worldDirection * finalStats.Speed;

                    _augmentApplier.Apply(projectile, payload);

                    if (spawnedObject.TryGetComponent(out NetworkProjectileActor projectileActor))
                    {
                        projectileActor.SetElementVisual(NetworkProjectileAugmentApplier.ResolveVisualElement(payload));
                    }
                });
        }

        private Vector3 GetSpawnPosition(Vector3 firePointPosition, Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude <= 0.0001f || _spawnForwardOffset <= 0f)
            {
                return firePointPosition;
            }

            return firePointPosition + worldDirection.normalized * _spawnForwardOffset;
        }

        private void LogFireAlignmentDiagnostics(Vector3 position, Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                Debug.LogWarning("[NetworkProjectileFireHandler] Fire alignment skipped. World direction is zero.");
                return;
            }

            Vector3 normalizedDirection = worldDirection.normalized;
            PvpWeaponActorIdentity[] actors = FindObjectsByType<PvpWeaponActorIdentity>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < actors.Length; i++)
            {
                PvpWeaponActorIdentity actor = actors[i];
                if (actor == null || actor == _weaponIdentity)
                {
                    continue;
                }

                Vector3 toActor = actor.transform.position - position;
                toActor.y = 0f;
                float forwardDistance = Vector3.Dot(toActor, normalizedDirection);
                Vector3 closestPoint = position + normalizedDirection * forwardDistance;
                closestPoint.y = actor.transform.position.y;
                float lateralDistance = Vector3.Distance(
                    new Vector3(actor.transform.position.x, 0f, actor.transform.position.z),
                    new Vector3(closestPoint.x, 0f, closestPoint.z));

                Debug.Log(
                    $"[NetworkProjectileFireHandler] Fire alignment. Shooter: {_weaponIdentity?.Owner}/{_weaponIdentity?.Side}, Target: {actor.Owner}/{actor.Side}, FirePosition: {position}, FireDirection: {normalizedDirection}, TargetPosition: {actor.transform.position}, ForwardDistance: {forwardDistance}, LateralDistance: {lateralDistance}");
            }
        }

        /// <summary>발사 지점에서 앞쪽 간격만큼 옮긴 예상 투사체 시작점을 준다.</summary>
        public Vector3 GetPredictedProjectileOrigin(Vector3 firePointPosition, Vector3 worldDirection)
        {
            return GetSpawnPosition(firePointPosition, worldDirection);
        }

        /// <summary>투사체 프리팹의 충돌 반경을 주며, 무기 종류는 구분하지 않는다.</summary>
        public bool TryGetProjectileCollisionRadius(WeaponType weaponType, out float radius)
        {
            radius = 0f;
            if (_projectilePrefab == null)
            {
                return false;
            }

            ProjectileBase projectile = _projectilePrefab.GetComponent<ProjectileBase>();
            if (projectile == null)
            {
                return false;
            }

            radius = projectile.ProjectileRadius;
            return radius > 0f;
        }

        private PvpProjectileAugmentPayload CreateAugmentPayload()
        {
            if (_augmentSnapshotProvider == null)
            {
                _augmentSnapshotProvider = GetComponent<PvpProjectileAugmentSnapshotProvider>();
            }

            if (_augmentSnapshotProvider != null)
            {
                PvpProjectileAugmentPayload payload = _augmentSnapshotProvider.CreatePayload();
                if (payload.HasAnyAugment)
                {
                    return payload;
                }
            }

            if (LocalPlayerStatusContext.TryGet(out PlayerStatus localPlayerStatus))
            {
                PvpProjectileAugmentPayload payload = PvpProjectileAugmentSnapshotProvider.CreatePayloadFrom(localPlayerStatus);
                if (payload.HasAnyAugment)
                {
                    Debug.Log("[NetworkProjectileFireHandler] Created augment payload from LocalPlayerStatusContext.");
                    return payload;
                }
            }

            if (_playerStatus != null)
            {
                PvpProjectileAugmentPayload payload = PvpProjectileAugmentSnapshotProvider.CreatePayloadFrom(_playerStatus);
                if (payload.HasAnyAugment)
                {
                    Debug.Log("[NetworkProjectileFireHandler] Created augment payload from local PlayerStatus component.");
                    return payload;
                }
            }

            Debug.LogWarning("[NetworkProjectileFireHandler] Could not create augment payload. No active projectile behaviors found.");
            return PvpProjectileAugmentPayload.Empty;
        }

        private bool CanFireInCurrentMatchState()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            return _matchStateController == null ||
                   _matchStateController.CurrentState == PvpMatchState.Fighting;
        }

        private static Vector3 ToWorldXZ(Vector3 direction)
        {
            Vector3 worldDirection = Mathf.Approximately(direction.z, 0f)
                ? new Vector3(direction.x, 0f, direction.y)
                : new Vector3(direction.x, 0f, direction.z);

            return worldDirection.sqrMagnitude > 0.0001f
                ? worldDirection.normalized
                : Vector3.zero;
        }
        /// <summary>행동 목록과 매치 상태 객체를 씬에서 찾아 둔다.</summary>
        public override void Spawned()
        {
            _augmentApplier.FindRegistry();
            _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
        }
    }
}
