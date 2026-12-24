using Fusion;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>투사체가 이 캐릭터를 맞힐 수 있는지 판정하고 피해를 체력에 전달한다.</summary>
    [RequireComponent(typeof(PvpWeaponActorIdentity))]
    public sealed class PvpWeaponHitTarget : NetworkBehaviour, IProjectileHitTarget
    {
        [Header("Damage Rules")]
        [Tooltip("true = 자기 투사체도 데미지 / false = 상대 투사체만 데미지")]
        [SerializeField] private bool _allowSelfDamage = true;

        [Tooltip("발사 후 이 시간(초) 동안은 자기 투사체에 무적 (자해 방지)")]
        [SerializeField] private float _selfDamageGracePeriod = 0.5f;

        private PvpWeaponHealth _health;
        private PvpWeaponActorIdentity _identity;

        private void Awake()
        {
            _health = GetComponent<PvpWeaponHealth>();
            _identity = GetComponent<PvpWeaponActorIdentity>();
        }

        /// <summary>상대 투사체는 허용하고, 자기 투사체는 자해 설정과 유예 시간으로 판정한다.</summary>
        public bool CanBeHitBy(ProjectileBase projectile)
        {
            return CanBeHitBy(FindIdentity(projectile));
        }

        private bool CanBeHitBy(NetworkProjectileIdentity projectileIdentity)
        {
            if (projectileIdentity == null || _identity == null)
                return false;

            bool isSelf = projectileIdentity.Owner == _identity.Owner;

            if (!isSelf) return true; // 상대 투사체는 항상 데미지

            if (!_allowSelfDamage) return false; // 자해 비활성화

            // 발사 직후 유예 시간 동안 자기 투사체 무적
            float elapsed = Time.time - projectileIdentity.SpawnTime;
            if (elapsed < _selfDamageGracePeriod) return false;

            return true;
        }

        /// <summary>맞을 수 있는 투사체면 투사체에 실린 피해와 치명타를 체력에 전달하며, 피해가 0 이하이면 경고만 남긴다.</summary>
        public void NotifyHit(ProjectileBase projectile, Collider hitCollider)
        {
            NetworkProjectileIdentity projectileIdentity = FindIdentity(projectile);
            if (!CanBeHitBy(projectileIdentity))
                return;

            float damage = projectile.ProjectileDamage;
            if (damage <= 0f)
            {
                Debug.LogWarning($"[PvpWeaponHitTarget] Projectile has no damage. Target: {_identity.Owner}/{_identity.Side}, Damage: {damage}");
                return;
            }

            bool isCritical = projectile.IsCritical;
            Vector3 hitPosition = hitCollider != null
                ? hitCollider.bounds.center
                : transform.position;

            Debug.Log($"[PvpWeaponHitTarget] Hit. Target: {_identity.Owner}/{_identity.Side}, " +
                      $"ProjectileOwner: {projectileIdentity?.Owner}/{projectileIdentity?.OwnerSide}, " +
                      $"Damage: {damage}, Critical: {isCritical}");

            _health?.ApplyDamage(damage, projectileIdentity, hitPosition, isCritical);
        }

        private static NetworkProjectileIdentity FindIdentity(ProjectileBase projectile)
        {
            return projectile != null ? projectile.GetComponent<NetworkProjectileIdentity>() : null;
        }
    }
}
