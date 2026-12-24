using Shield_Shot.GameplayCore.Field;
using Shield_Shot.GameplayCore.Render;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>네트워크로 받은 증강 묶음을 투사체 행동과 외형 원소로 바꾼다.</summary>
    internal sealed class NetworkProjectileAugmentApplier
    {
        private const float FallbackPoisonDuration = 4f;
        private const float FallbackPoisonTickInterval = 0.5f;

        private ProjectileBehaviorRegistry _behaviorRegistry;

        /// <summary>씬에서 네트워크 코드별 행동 목록을 찾아 둔다.</summary>
        public void FindRegistry()
        {
            _behaviorRegistry = Object.FindFirstObjectByType<ProjectileBehaviorRegistry>();
        }

        /// <summary>증강 묶음의 행동을 투사체에 넣으며, 목록에 없는 코드는 기본 수치로 직접 만들고 피해 증가 코드는 넣지 않는다.</summary>
        public void Apply(ProjectileBase projectile, PvpProjectileAugmentPayload payload)
        {
            if (projectile == null || !payload.HasAnyAugment)
            {
                return;
            }

            int appliedCount = 0;
            if (_behaviorRegistry == null)
            {
                FindRegistry();
            }

            payload.ForEach(entry =>
            {
                // 대전의 피해는 PvpWeaponHitTarget이 투사체에 실린 피해로 한 번만 준다.
                // 이 증강의 에셋은 싱글 발사자를 읽어 자체 적중 피해를 넣으므로 대전에서는 주입하지 않는다.
                if (entry.BehaviorCode == PvpProjectileBehaviorCode.DefaultDamage)
                {
                    return;
                }

                if (_behaviorRegistry != null &&
                    _behaviorRegistry.TryGet(entry.BehaviorCode, out ProjectileBehaviorSO behaviorSO))
                {
                    behaviorSO.InjectBehavior(projectile, entry.Level);
                    appliedCount++;
                    Debug.Log($"[NetworkProjectileAugmentApplier] Applied behavior from registry: {behaviorSO.BehaviorName}({entry.BehaviorCode}) Lv.{entry.Level}");
                    return;
                }

                if (ApplyEntryDirectly(projectile, entry))
                {
                    appliedCount++;
                }
            });

            Debug.Log($"[NetworkProjectileAugmentApplier] Applied projectile payload. Count: {appliedCount}");
        }

        private static bool ApplyEntryDirectly(ProjectileBase projectile, PvpProjectileAugmentEntry entry)
        {
            switch (entry.BehaviorCode)
            {
                case PvpProjectileBehaviorCode.StandardReflect:
                    projectile.AddCollisionBehavior(new StandardReflectCollisionBehavior(entry.Level), 40);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied StandardReflect Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.RandomReflect:
                    projectile.AddCollisionBehavior(new RandomReflectCollisionBehavior(entry.Level), 50);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied RandomReflect Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.Split:
                    projectile.AddCollisionBehavior(new SplitCollisionBehavior(entry.Level), 10);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied Split Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.Pierce:
                    projectile.AddHitBehavior(new PierceHitBehavior(entry.Level), 90);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied Pierce Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.Poison:
                    projectile.AddHitBehavior(
                        new PoisonHitBehavior(
                            duration: FallbackPoisonDuration,
                            tickInterval: FallbackPoisonTickInterval,
                            damagePerTick: PoisonDamageFormula.DamagePerTick(
                                projectile.ProjectileDamage,
                                0.8f,
                                0.2f,
                                entry.Level,
                                FallbackPoisonDuration,
                                FallbackPoisonTickInterval,
                                0f),
                            showDamagePopup: true,
                            tickVfxType: VFXType.Hit,
                            vfxAutoReleaseTime: 1.5f
                        ),
                        100
                    );
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied Poison Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.ElementTrailFire:
                    projectile.AddMovementBehavior(
                        new FieldPaintMovementBehavior(
                            ElementType.Fire,
                            entry.Level,
                            2f,
                            BehaviorLevelFormula.Linear(0.6f, 0.1f, entry.Level)
                        ),
                        100
                    );
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied ElementTrailFire Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.ElementTrailWind:
                    projectile.AddMovementBehavior(
                        new FieldPaintMovementBehavior(
                            ElementType.Wind,
                            entry.Level,
                            BehaviorLevelFormula.Linear(2f, 0.2f, entry.Level),
                            BehaviorLevelFormula.Linear(0.6f, 0.1f, entry.Level)
                        ),
                        100
                    );
                    AddWindBoost(projectile, entry.Level);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied ElementTrailWind Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.ElementTrailIce:
                    projectile.AddMovementBehavior(
                        new FieldPaintMovementBehavior(
                            ElementType.Ice,
                            entry.Level,
                            BehaviorLevelFormula.Linear(2f, 0.2f, entry.Level),
                            BehaviorLevelFormula.Linear(0.6f, 0.1f, entry.Level)
                        ),
                        100
                    );
                    projectile.AddHitBehavior(
                        new FreezeHitBehavior(BehaviorLevelFormula.Linear(1.5f, 0.2f, entry.Level)),
                        100
                    );
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied ElementTrailIce Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.FreezeHit:
                    projectile.AddHitBehavior(
                        new FreezeHitBehavior(BehaviorLevelFormula.Linear(1.5f, 0.2f, entry.Level)),
                        100
                    );
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied FreezeHit Lv.{entry.Level}");
                    return true;

                case PvpProjectileBehaviorCode.WindFieldBoost:
                    AddWindBoost(projectile, entry.Level);
                    Debug.Log($"[NetworkProjectileAugmentApplier] Fallback applied WindFieldBoost Lv.{entry.Level}");
                    return true;

                default:
                    Debug.LogWarning($"[NetworkProjectileAugmentApplier] No direct fallback for behavior code: {entry.BehaviorCode}");
                    return false;
            }
        }

        private static void AddWindBoost(ProjectileBase projectile, int level)
        {
            WindFieldProjectileBoostBehavior boostBehavior = new WindFieldProjectileBoostBehavior(
                level,
                baseBoostDuration: 0.6f,
                durationPerLevel: 0.12f,
                baseSpeedMultiplier: 1.25f,
                speedMultiplierPerLevel: 0.05f
            );
            projectile.AddMovementBehavior(boostBehavior, 100);
            projectile.AddHitBehavior(
                new WindBoostKnockbackHitBehavior(
                    level,
                    baseKnockbackSpeed: 8f,
                    knockbackSpeedPerLevel: 1.5f,
                    knockbackDuration: 0.15f
                ),
                100
            );
        }

        /// <summary>증강 묶음에 얼음 계열이 있으면 Ice를, 없으면 None을 준다.</summary>
        public static ElementType ResolveVisualElement(PvpProjectileAugmentPayload payload)
        {
            ElementType visualElement = ElementType.None;

            payload.ForEach(entry =>
            {
                if (entry.BehaviorCode == PvpProjectileBehaviorCode.ElementTrailIce ||
                    entry.BehaviorCode == PvpProjectileBehaviorCode.FreezeHit)
                {
                    visualElement = ElementType.Ice;
                }
            });

            return visualElement;
        }
    }
}
