using Fusion;
using Shield_Shot.Core.Geometry;
using Shield_Shot.GameplayCore.Network.Match;
using Shield_Shot.GameplayCore.Weapon.Aim;
using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>발사 요청을 받아 증강과 활의 최대 충전 관통이 적용된 네트워크 투사체를 권한 측에서 생성한다.</summary>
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
        private NetworkWeaponManager _weaponManager;
        private PvpMatchStateController _matchStateController;
        private readonly NetworkProjectileAugmentApplier _augmentApplier = new NetworkProjectileAugmentApplier();

        private void Awake()
        {
            _playerStatus = GetComponent<PlayerStatus>();
            _statCalculator = GetComponent<StatCalculator>();
            _weaponIdentity = GetComponent<PvpWeaponActorIdentity>();
            _weaponManager = GetComponent<NetworkWeaponManager>();
        }

        /// <summary>전투 중에 입력 권한 측에서 투사체 발사를 요청하며, 치명타 여부는 무기가 넘긴 값을 그대로 쓴다.</summary>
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

            // 조준 방향이 없으면 발사 지점의 정면을 바닥 평면에 눕혀 쓴다.
            Vector3 worldDirection = AimDirectionUtility.ToWorldXZ(aimDirection);
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                worldDirection = PlanarReflection.FlattenToXZ(firePoint.forward, Vector3.forward);
            }

            // 발사는 입력 권한 측에서만 시작하므로 같은 객체의 PlayerStatus가 쏜 사람의 증강 원본이다.
            PvpProjectileAugmentPayload payload = PvpProjectileAugmentSnapshotProvider.CreatePayloadFrom(_playerStatus);

            Debug.Log(payload.HasAnyAugment
                ? "[NetworkProjectileFireHandler] Fire with augment payload."
                : "[NetworkProjectileFireHandler] Fire with empty augment payload.");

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

            int fullChargePierceBonus = BowFullChargePierce.GetBonus(
                GetCurrentWeaponType(),
                chargeRatio,
                BowFullChargePierce.DefaultThreshold,
                BowFullChargePierce.DefaultBonus);

            Quaternion rotation = Quaternion.LookRotation(worldDirection, Vector3.up);
            Debug.Log($"[NetworkProjectileFireHandler] Spawn network projectile. Authority: {Object.InputAuthority}, Position: {position}, Direction: {worldDirection}, Critical: {isCritical}");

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

                    projectile.LoadShot(_statCalculator, worldDirection, chargeRatio, isCritical);

                    _augmentApplier.Apply(projectile, payload);
                    AddPierce(projectile, fullChargePierceBonus);

                    if (spawnedObject.TryGetComponent(out NetworkProjectileActor projectileActor))
                    {
                        projectileActor.SetElementVisual(NetworkProjectileAugmentApplier.ResolveVisualElement(payload));
                    }
                });
        }

        // 발사 요청에는 무기 종류가 없으므로, 권한 측이 동기화된 장착 칸으로 만든 현재 무기에서 읽는다.
        private WeaponType GetCurrentWeaponType()
        {
            WeaponBase weapon = _weaponManager != null ? _weaponManager.CurrentWeapon : null;
            return weapon != null ? weapon.Type : WeaponType.None;
        }

        // 싱글의 ProjectileShooter처럼 증강의 관통이 있으면 횟수를 더하고, 없으면 같은 우선순위로 새로 넣는다.
        private static void AddPierce(ProjectileBase projectile, int pierceBonus)
        {
            if (pierceBonus <= 0)
            {
                return;
            }

            PierceHitBehavior existingPierce = projectile.FindHitBehavior<PierceHitBehavior>();
            if (existingPierce != null)
            {
                existingPierce.PierceCount += pierceBonus;
                return;
            }

            projectile.AddHitBehavior(new PierceHitBehavior(pierceBonus), 90);
        }

        private Vector3 GetSpawnPosition(Vector3 firePointPosition, Vector3 worldDirection)
        {
            if (worldDirection.sqrMagnitude <= 0.0001f || _spawnForwardOffset <= 0f)
            {
                return firePointPosition;
            }

            return firePointPosition + worldDirection.normalized * _spawnForwardOffset;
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

        private bool CanFireInCurrentMatchState()
        {
            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            return _matchStateController == null ||
                   _matchStateController.CurrentState == PvpMatchState.Fighting;
        }

        /// <summary>행동 목록과 매치 상태 객체를 씬에서 찾아 둔다.</summary>
        public override void Spawned()
        {
            _augmentApplier.FindRegistry();
            _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
        }
    }
}
