using System;
using System.Collections.Generic;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;
using Shield_Shot.InputSystem.Data;
using Shield_Shot.Core;
using Shield_Shot.Core.Sweep;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체의 이동, 충돌, 적중 행동을 실행하고 수명과 풀 반환을 관리한다.</summary>
    public class ProjectileBase : MonoBehaviour, IPoolable
    {
        [Header("Collision Detection")]
        [SerializeField] private LayerMask _environmentLayer; // 벽이나 장애물 레이어
        [SerializeField] private LayerMask _targetLayer;      // 적 캐릭터 레이어
        [SerializeField] private float _projectileRadius = 0.1f; // 투사체 두께 (구체 레이캐스트용)

        [Header("Movement Settings")]
        public float BaseSpeed = 10f;
        [SerializeField] private bool _simulateInUpdate = true;
        private Vector3 _velocity;

        [Header("Lifetime")]
        [Tooltip("아무것도 안 맞고 이 거리(m)를 넘게 날아가면 자동으로 풀에 반환/소멸됩니다.")]
        [SerializeField] private float _maxTravelDistance = 30f;

        private float _traveledDistance;

        public Vector3 Direction
        {
            get
            {
                return _velocity.sqrMagnitude > 0.0001f
                    ? _velocity.normalized
                    : transform.forward;
            }
        }

        public float ProjectileRadius => _projectileRadius;
        /// <summary>이 투사체가 벽이나 장애물로 보는 레이어다. 조준선 예측이 같은 벽을 보도록 읽는다.</summary>
        public LayerMask EnvironmentLayerMask => _environmentLayer;
        public bool IsCritical { get; set; }

        public ProjectileShooter Launcher { get; set; }
        public WeaponType SourceWeaponType { get; set; }
        public float ChargeRatio { get; set; }
        public float ProjectileDamage { get; set; }
        /// <summary>이 투사체를 쏜 쪽의 능력치 값이다. LoadShot이 채우고, 상태를 초기화할 때 비운다.</summary>
        public ProjectileShooterStats ShooterStats { get; set; }
        public event Action<ProjectileBase> ReleaseRequested;
        public event Action<ProjectileBase, RaycastHit> CollisionExecuted;
        public event Action<ProjectileBase, Collider> HitExecuted;
        public event Func<ProjectileBase, RaycastHit, int, bool> SplitRequested;

        private bool _useExternalRelease;
        private bool _isReleased;
        private readonly HashSet<int> _hitTargetIds = new HashSet<int>();
        private readonly ProjectileMaterialOverride _materialOverride = new ProjectileMaterialOverride();

        public Vector3 Velocity
        {
            get => _velocity;
            set => _velocity = value;
        }

        /// <summary>발사자의 능력치로 이번 발사의 피해와 속도를 계산해 싣고 진행 방향의 속도를 정하며, 계산한 값을 돌려준다.</summary>
        public ProjectileStats LoadShot(StatCalculator shooter, Vector3 worldDirection, float chargeRatio, bool isCritical)
        {
            ProjectileStats shot = shooter.Calculate(chargeRatio, isCritical);

            IsCritical = isCritical;
            ChargeRatio = chargeRatio;
            ProjectileDamage = shot.Damage;
            BaseSpeed = shot.Speed;
            Velocity = worldDirection * shot.Speed;
            ShooterStats = new ProjectileShooterStats(
                shooter.Calculate(0f).Damage,
                shooter.MaxDamageMultiplier,
                shooter.CriticalMultiplier);

            return shot;
        }

        public void SetUpdateSimulationEnabled(bool isEnabled)
        {
            _simulateInUpdate = isEnabled;
        }

        public void SetExternalReleaseEnabled(bool isEnabled)
        {
            _useExternalRelease = isEnabled;
        }

        public bool TryRequestExternalSplit(RaycastHit hitInfo, int childCount)
        {
            if (SplitRequested == null)
            {
                return false;
            }

            return SplitRequested.Invoke(this, hitInfo, childCount);
        }

        // 내부적으로 행동 인스턴스와 우선순위(Priority)를 함께 묶어서 관리하기 위한 구조체
        private struct BehaviorEntry<T>
        {
            public T Behavior;
            public int Priority;

            public BehaviorEntry(T behavior, int priority)
            {
                Behavior = behavior;
                Priority = priority;
            }
        }

        // 우선순위 정렬이 적용될 내부 리스트
        private readonly List<BehaviorEntry<IMovementBehavior>> _movementBehaviors = new List<BehaviorEntry<IMovementBehavior>>();
        private readonly List<BehaviorEntry<ICollisionBehavior>> _collisionBehaviors = new List<BehaviorEntry<ICollisionBehavior>>();
        private readonly List<BehaviorEntry<IHitBehavior>> _hitBehaviors = new List<BehaviorEntry<IHitBehavior>>();

        // 런타임에 리스트 요소가 조작되어도 에러가 나지 않도록 방어하는 실행용 버퍼 캐시
        private readonly List<ICollisionBehavior> _collisionBuffer = new List<ICollisionBehavior>();
        private readonly List<IHitBehavior> _hitBuffer = new List<IHitBehavior>();

        private void Start()
        {
            if (_velocity == Vector3.zero)
            {
                _velocity = transform.forward * BaseSpeed;
            }
        }

        private void Update()
        {
            if (!_simulateInUpdate)
            {
                return;
            }

            Simulate(Time.deltaTime);
        }

        public void Simulate(float deltaTime)
        {
            if (_isReleased)
            {
                return;
            }

            Vector3 currentVelocity = Velocity;

            // 1. 주입된 이동 특성들을 우선순위대로 순차 중첩 계산
            for (int i = 0; i < _movementBehaviors.Count; i++)
            {
                _movementBehaviors[i].Behavior.UpdateMovement(transform, ref currentVelocity, deltaTime);
            }
            Velocity = currentVelocity;

            // 2. 물리 충돌 및 피격 예측 감지 (Raycast)
            Vector3 moveDelta = Velocity * deltaTime;
            float moveDistance = moveDelta.magnitude;
            Vector3 moveDirection = moveDelta.normalized;

            _traveledDistance += moveDistance;
            if (_maxTravelDistance > 0f && _traveledDistance >= _maxTravelDistance)
            {
                ReleaseOrDestroy();
                return;
            }

            if (moveDistance > 0f)
            {
                // 환경과 적 레이어를 한 번에 쓸어, 가까운 것부터 차례로 처리한다.
                int combinedMask = _environmentLayer.value | _targetLayer.value;
                int hitCount = SweepHits.CastSorted(
                    transform.position,
                    _projectileRadius,
                    moveDirection,
                    moveDistance,
                    combinedMask,
                    QueryTriggerInteraction.Collide,
                    out RaycastHit[] hits);

                for (int i = 0; i < hitCount; i++)
                {
                    RaycastHit currentHit = hits[i];
                    Collider hitCollider = currentHit.collider;

                    // 같은 스윕의 앞선 적중 처리로 꺼진 대상은 건너뛴다.
                    if (hitCollider == null || !hitCollider.enabled || !hitCollider.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    int hitLayerMask = 1 << hitCollider.gameObject.layer;

                    // 1) 맞은 것이 벽(Environment)인 경우
                    if ((_environmentLayer.value & hitLayerMask) != 0)
                    {
                        // 시작부터 닿아 있던 벽에서 멀어지는 중이면 충돌이 아니다.
                        if (SweepHits.IsLeavingStartOverlap(currentHit, moveDirection))
                        {
                            continue;
                        }

                        ExecuteCollision(currentHit);
                        return; // 벽에 막혔으므로 이후 궤적 무시 및 이동 즉시 중단
                    }

                    // 2) 맞은 것이 적(Target)인 경우: 투사체가 멈췄으면 끝내고, 관통했으면 뒤쪽 대상을 마저 본다.
                    if ((_targetLayer.value & hitLayerMask) != 0 && ExecuteHit(hitCollider))
                    {
                        return;
                    }
                }
            }

            // 3. 충돌이 없었다면 최종 연산된 물리량만큼 위치 이동 및 회전 정렬
            transform.position += moveDelta;
            if (Velocity != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(Velocity);
            }
        }

        #region 동적 주입 및 자동 정렬 시스템

        public void AddMovementBehavior(IMovementBehavior behavior, int priority)
        {
            InsertByPriority(_movementBehaviors, behavior, priority);
        }

        public void AddCollisionBehavior(ICollisionBehavior behavior, int priority)
        {
            InsertByPriority(_collisionBehaviors, behavior, priority);
        }

        public void AddHitBehavior(IHitBehavior behavior, int priority)
        {
            InsertByPriority(_hitBehaviors, behavior, priority);
        }

        // 우선순위가 낮은 값부터 실행되도록 제자리에 끼워 넣는다. 우선순위가 같으면 먼저 넣은 행동이 앞에 남는다.
        private static void InsertByPriority<T>(List<BehaviorEntry<T>> entries, T behavior, int priority) where T : class
        {
            if (behavior == null) return;

            int index = entries.Count;
            while (index > 0 && entries[index - 1].Priority > priority)
            {
                index--;
            }

            entries.Insert(index, new BehaviorEntry<T>(behavior, priority));
        }

        /// <summary>이 투사체에 주입된 이동 행동 중 지정한 형식의 첫 번째를 주며, 없으면 null을 준다.</summary>
        public T FindMovementBehavior<T>() where T : class, IMovementBehavior
        {
            for (int i = 0; i < _movementBehaviors.Count; i++)
            {
                if (_movementBehaviors[i].Behavior is T match)
                    return match;
            }
            return null;
        }

        public T FindHitBehavior<T>() where T : class, IHitBehavior
        {
            for (int i = 0; i < _hitBehaviors.Count; i++)
            {
                if (_hitBehaviors[i].Behavior is T match)
                    return match;
            }
            return null;
        }
        #endregion

        #region 안전한 이벤트 실행 구조 (Buffer 순회)

        public void ExecuteCollision(RaycastHit hitInfo)
        {
            bool hasCollisionBehavior = _collisionBehaviors.Count > 0;

            _collisionBuffer.Clear();
            for (int i = 0; i < _collisionBehaviors.Count; i++)
            {
                _collisionBuffer.Add(_collisionBehaviors[i].Behavior);
            }

            // 버퍼 복사본을 돌기 때문에 이 도중에 부모가 파괴되거나 자식이 생성되어도 안전함
            for (int i = 0; i < _collisionBuffer.Count; i++)
            {
                _collisionBuffer[i].OnCollide(this, hitInfo);

                if (_isReleased)
                {
                    break;
                }
            }

            CollisionExecuted?.Invoke(this, hitInfo);

            if (!hasCollisionBehavior && !_isReleased)
            {
                ReleaseOrDestroy();
            }
        }

        /// <summary>대상에 적중 행동을 실행하고, 그 결과 투사체가 멈췄으면(반환되었으면) true를 준다. 맞을 수 없거나 이미 맞힌 대상, 관통해 계속 나아가는 경우는 false다.</summary>
        public bool ExecuteHit(Collider targetInfo)
        {
            if (targetInfo != null)
            {
                IProjectileHitTarget hitTarget = targetInfo.GetComponentInParent<IProjectileHitTarget>();

                if (hitTarget != null && !hitTarget.CanBeHitBy(this))
                {
                    return false;
                }

                int targetId = targetInfo.GetInstanceID();
                if (!_hitTargetIds.Add(targetId))
                {
                    return false;
                }

                if (hitTarget != null)
                {
                    hitTarget.NotifyHit(this, targetInfo);
                }
            }

            _hitBuffer.Clear();
            for (int i = 0; i < _hitBehaviors.Count; i++)
            {
                _hitBuffer.Add(_hitBehaviors[i].Behavior);
            }

            for (int i = 0; i < _hitBuffer.Count; i++)
            {
                _hitBuffer[i].OnHit(this, targetInfo);
            }

            HitExecuted?.Invoke(this, targetInfo);

            // 적중 행동이 모두 끝난 뒤에 돌려보내야 뒤 순서의 행동이 맞은 위치를 쓸 수 있다.
            if (!CanSurviveHit() && !_isReleased)
            {
                ReleaseOrDestroy();
            }

            return _isReleased;
        }

        private bool CanSurviveHit()
        {
            bool hasSurvivalBehavior = false;
            for (int i = 0; i < _hitBehaviors.Count; i++)
            {
                if (_hitBehaviors[i].Behavior is IProjectileHitSurvivalBehavior survivalBehavior)
                {
                    if (!survivalBehavior.CanSurviveHit)
                    {
                        return false;
                    }

                    hasSurvivalBehavior = true;
                }
            }

            return hasSurvivalBehavior;
        }

        #endregion

        #region 특성 복사 및 상속 헬퍼
        // 자신이 가진 모든 특성과 우선순위 데이터를 새로운 자식 투사체에게 그대로 이식한다.
        public void CopyBehaviorsTo(ProjectileBase targetProjectile, params System.Type[] excludedCollisionBehaviorTypes)
        {
            if (targetProjectile == null) return;

            for (int i = 0; i < _movementBehaviors.Count; i++)
            {
                IMovementBehavior behavior = _movementBehaviors[i].Behavior;
                if (behavior is ICopyableMovementBehavior copyableBehavior)
                {
                    behavior = copyableBehavior.CreateCopy();
                }

                targetProjectile.AddMovementBehavior(behavior, _movementBehaviors[i].Priority);
            }

            for (int i = 0; i < _collisionBehaviors.Count; i++)
            {
                ICollisionBehavior behavior = _collisionBehaviors[i].Behavior;
                if (ShouldExcludeCollisionBehavior(behavior, excludedCollisionBehaviorTypes))
                {
                    continue;
                }

                if (behavior is ICopyableCollisionBehavior copyableBehavior)
                {
                    behavior = copyableBehavior.CreateCopy();
                }

                targetProjectile.AddCollisionBehavior(behavior, _collisionBehaviors[i].Priority);
            }

            for (int i = 0; i < _hitBehaviors.Count; i++)
            {
                IHitBehavior behavior = _hitBehaviors[i].Behavior;
                if (behavior is ICopyableHitBehavior copyableBehavior)
                {
                    behavior = copyableBehavior.CreateCopy();
                }

                targetProjectile.AddHitBehavior(behavior, _hitBehaviors[i].Priority);
            }

            _materialOverride.CopyTo(targetProjectile);
        }

        private static bool ShouldExcludeCollisionBehavior(ICollisionBehavior behavior, System.Type[] excludedTypes)
        {
            if (behavior == null || excludedTypes == null)
            {
                return false;
            }

            System.Type behaviorType = behavior.GetType();
            for (int i = 0; i < excludedTypes.Length; i++)
            {
                System.Type excludedType = excludedTypes[i];
                if (excludedType != null && excludedType.IsAssignableFrom(behaviorType))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Object Pool Integration

        // 생성/대여될 때 소속 풀(ProjectileObjectPool 등)이 자기 자신으로 되돌아올 콜백을 등록해 준다.
        private Action<ProjectileBase> _returnToPoolCallback;

        public void SetReturnCallback(Action<ProjectileBase> returnToPoolCallback)
        {
            _returnToPoolCallback = returnToPoolCallback;
        }

        public void OnSpawnedFromPool()
        {
            ResetProjectileState();
            SetUpdateSimulationEnabled(true);
        }

        public void OnReturnedToPool()
        {
        }

        // 재사용(Get)될 때 호출되어 이전 발사 때 쌓였던 모든 주입 특성과 내부 상태를 초기화한다.
        public void ResetProjectileState()
        {
            RestoreMaterialOverride();

            _movementBehaviors.Clear();
            _collisionBehaviors.Clear();
            _hitBehaviors.Clear();

            _collisionBuffer.Clear();
            _hitBuffer.Clear();

            _hitTargetIds.Clear();
            _isReleased = false;
            Velocity = Vector3.zero;
            _traveledDistance = 0f;

            Launcher = null;
            ShooterStats = default;
            ChargeRatio = 0f;
            transform.localScale = Vector3.one;
        }

        /// <summary>투사체의 재질을 바꾸고 원래 재질을 기억한다.</summary>
        public void ApplyMaterialOverride(Material material, bool replaceAllMaterialSlots = true)
        {
            _materialOverride.Apply(gameObject, material, replaceAllMaterialSlots);
        }

        /// <summary>바꾼 재질을 원래대로 되돌린다.</summary>
        public void RestoreMaterialOverride()
        {
            _materialOverride.Restore();
        }

        public void ReleaseOrDestroy()
        {
            if (_isReleased)
            {
                return;
            }

            _isReleased = true;
            RestoreMaterialOverride();

            if (_useExternalRelease)
            {
                ReleaseRequested?.Invoke(this);
                return;
            }

            if (_returnToPoolCallback != null)
            {
                _returnToPoolCallback(this); // 풀이 있으면 풀로 안전하게 반납
            }
            else
            {
                Destroy(gameObject); // 풀 없이 단독 생성된 경우 물리적 파괴
            }
        }

        #endregion
    }
}
