using System.Collections.Generic;
using Shield_Shot.GameplayCore.Field;
using Shield_Shot.GameplayCore.Monster.Movement;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체 비행 중 속성 칠하기, 재질 교체, 바람 가속과 가속 중 넉백을 처리한다.</summary>
    public class FieldPaintMovementBehavior : IMovementBehavior
    {
        private readonly ElementPaintContext _paintContext;
        private readonly float _duration;
        private readonly float _radius;

        public FieldPaintMovementBehavior(ElementType element, float duration, float radius)
            : this(new ElementPaintContext(element), duration, radius)
        {
        }

        public FieldPaintMovementBehavior(ElementType element, int elementLevel, float duration, float radius)
            : this(new ElementPaintContext(element, elementLevel), duration, radius)
        {
        }

        public FieldPaintMovementBehavior(ElementPaintContext paintContext, float duration, float radius)
        {
            _paintContext = paintContext;
            _duration = Mathf.Max(0f, duration);
            _radius = Mathf.Max(0f, radius);
        }

        /// <summary>현재 위치의 칸이나 원 범위를 지정한 속성으로 칠한다.</summary>
        public void UpdateMovement(Transform projectileTransform, ref Vector3 velocity, float deltaTime)
        {
            if (projectileTransform == null ||
                _paintContext.Element == ElementType.None ||
                _duration <= 0f ||
                ElementFieldGrid.Instance == null)
            {
                return;
            }

            if (_radius > 0f)
            {
                ElementFieldGrid.Instance.PaintCircle(projectileTransform.position, _paintContext, _duration, _radius);
                return;
            }

            ElementFieldGrid.Instance.Paint(projectileTransform.position, _paintContext, _duration);
        }
    }

    public sealed class ProjectileMaterialOverrideBehavior : IMovementBehavior
    {
        private readonly Material _material;
        private readonly bool _replaceAllMaterialSlots;
        private bool _applied;

        public ProjectileMaterialOverrideBehavior(Material material, bool replaceAllMaterialSlots)
        {
            _material = material;
            _replaceAllMaterialSlots = replaceAllMaterialSlots;
        }

        /// <summary>투사체 재질을 한 번만 교체하며 속도는 바꾸지 않는다.</summary>
        public void UpdateMovement(Transform projectileTransform, ref Vector3 velocity, float deltaTime)
        {
            if (_applied || _material == null || projectileTransform == null)
            {
                return;
            }

            ProjectileBase projectile = projectileTransform.GetComponent<ProjectileBase>();
            if (projectile == null)
            {
                return;
            }

            projectile.ApplyMaterialOverride(_material, _replaceAllMaterialSlots);
            _applied = true;
        }
    }

    public sealed class WindFieldProjectileBoostBehavior : IMovementBehavior, ICopyableMovementBehavior
    {
        private readonly float _boostDuration;
        private readonly float _speedMultiplier;

        private float _remainingBoostTime;
        private float _appliedMultiplier = 1f;

        public bool IsBoostActive => _remainingBoostTime > 0f;

        public WindFieldProjectileBoostBehavior(int level, float baseBoostDuration, float durationPerLevel, float baseSpeedMultiplier, float speedMultiplierPerLevel)
        {
            int safeLevel = Mathf.Max(1, level);
            _boostDuration = Mathf.Max(0f, baseBoostDuration + durationPerLevel * (safeLevel - 1));
            _speedMultiplier = Mathf.Max(1f, baseSpeedMultiplier + speedMultiplierPerLevel * (safeLevel - 1));
        }

        private WindFieldProjectileBoostBehavior(WindFieldProjectileBoostBehavior source)
        {
            _boostDuration = source._boostDuration;
            _speedMultiplier = source._speedMultiplier;
            _remainingBoostTime = source._remainingBoostTime;
            _appliedMultiplier = source._appliedMultiplier;
        }

        /// <summary>남은 가속 시간과 적용된 배율이 같은 별도 복사본을 만든다.</summary>
        public IMovementBehavior CreateCopy()
        {
            return new WindFieldProjectileBoostBehavior(this);
        }

        /// <summary>바람 칸을 지나면 속도를 높이고, 벗어난 뒤 지속 시간이 끝나면 되돌린다.</summary>
        public void UpdateMovement(Transform projectileTransform, ref Vector3 velocity, float deltaTime)
        {
            if (projectileTransform == null || velocity.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            ElementFieldGrid grid = ElementFieldGrid.Instance;
            if (grid != null &&
                grid.TryGetCellData(projectileTransform.position, out ElementFieldCellData cellData) &&
                cellData.IsActive &&
                cellData.CurrentElement == ElementType.Wind)
            {
                _remainingBoostTime = _boostDuration;
            }
            else if (_remainingBoostTime > 0f)
            {
                _remainingBoostTime -= deltaTime;
            }

            float targetMultiplier = IsBoostActive ? _speedMultiplier : 1f;
            if (Mathf.Approximately(targetMultiplier, _appliedMultiplier))
            {
                return;
            }

            float speed = velocity.magnitude;
            Vector3 direction = velocity / speed;
            float baseSpeed = speed / Mathf.Max(0.0001f, _appliedMultiplier);
            velocity = direction * baseSpeed * targetMultiplier;
            _appliedMultiplier = targetMultiplier;
        }
    }

    public sealed class WindBoostKnockbackHitBehavior : IHitBehavior, IMovementLinkedHitBehavior
    {
        private readonly WindFieldProjectileBoostBehavior _boostBehavior;
        private readonly float _knockbackSpeed;
        private readonly float _knockbackDuration;

        public WindBoostKnockbackHitBehavior(WindFieldProjectileBoostBehavior boostBehavior, int level, float baseKnockbackSpeed, float knockbackSpeedPerLevel, float knockbackDuration)
        {
            _boostBehavior = boostBehavior;
            int safeLevel = Mathf.Max(1, level);
            _knockbackSpeed = Mathf.Max(0f, baseKnockbackSpeed + knockbackSpeedPerLevel * (safeLevel - 1));
            _knockbackDuration = Mathf.Max(0f, knockbackDuration);
        }

        private WindBoostKnockbackHitBehavior(WindBoostKnockbackHitBehavior source, WindFieldProjectileBoostBehavior boostBehavior)
        {
            _boostBehavior = boostBehavior;
            _knockbackSpeed = source._knockbackSpeed;
            _knockbackDuration = source._knockbackDuration;
        }

        /// <summary>자식 투사체의 바람 가속을 보고 밀어낼지 정하는 복사본을 만든다.</summary>
        public IHitBehavior CreateCopy(IReadOnlyDictionary<IMovementBehavior, IMovementBehavior> copiedMovements)
        {
            WindFieldProjectileBoostBehavior copiedBoost =
                _boostBehavior != null &&
                copiedMovements.TryGetValue(_boostBehavior, out IMovementBehavior copied)
                    ? copied as WindFieldProjectileBoostBehavior
                    : _boostBehavior;

            return new WindBoostKnockbackHitBehavior(this, copiedBoost);
        }

        /// <summary>바람 가속 중에 맞은 이동 가능한 대상을 진행 방향으로 밀어낸다.</summary>
        public void OnHit(ProjectileBase projectile, Collider targetInfo)
        {
            if (projectile == null ||
                targetInfo == null ||
                _boostBehavior == null ||
                !_boostBehavior.IsBoostActive ||
                _knockbackSpeed <= 0f ||
                _knockbackDuration <= 0f)
            {
                return;
            }

            MovementComponent movement = targetInfo.GetComponentInParent<MovementComponent>();
            if (movement == null)
            {
                return;
            }

            Vector3 direction = projectile.Direction;
            direction.y = 0f;

            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = projectile.transform.forward;
                direction.y = 0f;
            }

            movement.ApplyKnockback(direction.normalized * _knockbackSpeed, _knockbackDuration);
        }
    }
}
