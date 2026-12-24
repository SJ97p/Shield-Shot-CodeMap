using Fusion;
using Shield_Shot.GameplayCore.Common;
using Shield_Shot.GameplayCore.Monster.Status;
using Shield_Shot.GameplayCore.Network.Match;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>대전 캐릭터의 체력과 사망을 관리하고 처치 점수를 매치 상태에 알린다.</summary>
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(PvpWeaponActorIdentity))]
    [RequireComponent(typeof(StatusEffectController))]
    public sealed class PvpWeaponHealth : NetworkBehaviour, ITakeDamage
    {
        [Header("Health")]
        [SerializeField] private float _maxHealth = 100f;

        [Header("References")]
        [SerializeField] private PvpMatchStateController _matchStateController;

        [Networked] public float CurrentHealth { get; private set; }
        [Networked] public NetworkBool IsDead { get; private set; }

        public float HealthRatio => _maxHealth <= 0f
    ? 0f
    : Mathf.Clamp01(CurrentHealth / _maxHealth);

        private PvpWeaponActorIdentity _identity;
        private PvpMatchState _lastSeenMatchState = PvpMatchState.None;

        private void Awake()
        {
            _identity = GetComponent<PvpWeaponActorIdentity>();

            if (GetComponent<StatusEffectController>() == null)
            {
                gameObject.AddComponent<StatusEffectController>();
            }

            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }
        }

        /// <summary>상태 권한 측에서 체력을 최대로 채우고 사망 표시를 해제한다.</summary>
        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                CurrentHealth = _maxHealth;
                IsDead = false;
            }

            Debug.Log($"[PvpWeaponHealth] Spawned. Owner: {_identity.Owner}, Side: {_identity.Side}, HP: {CurrentHealth}");
        }

        /// <summary>권한 측에서 매치가 카운트다운에 들어간 것을 보면 체력을 스스로 되돌린다.</summary>
        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority || !TryReadMatchState(out PvpMatchState matchState))
            {
                return;
            }

            if (_lastSeenMatchState == matchState)
            {
                return;
            }

            _lastSeenMatchState = matchState;

            if (matchState == PvpMatchState.Countdown)
            {
                ResetHealth();
            }
        }

        /// <summary>출처 없는 피해를 주며, 이 피해로 죽으면 상대 진영이 득점한다.</summary>
        public void TakeDamage(float damage)
        {
            ApplyDamage(damage, null, transform.position, false);
        }

        /// <summary>권한 측에서 전투 중일 때 체력을 깎아 피해 수치를 띄우고 사망을 처리한다.</summary>
        public void ApplyDamage(float damage, NetworkProjectileIdentity sourceProjectile, Vector3 hitPosition, bool isCritical)
        {
            if (!Object.HasStateAuthority || IsDead)
            {
                return;
            }

            if (damage <= 0f)
            {
                return;
            }

            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_matchStateController != null &&
                _matchStateController.CurrentState != PvpMatchState.Fighting)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0f, CurrentHealth - damage);

            Debug.Log($"[PvpWeaponHealth] Damaged. Target: {_identity.Owner}/{_identity.Side}, Damage: {damage}, Critical: {isCritical}, HP: {CurrentHealth}");
            RPC_ShowDamagePopup(hitPosition, damage, isCritical);

            if (CurrentHealth <= 0f)
            {
                Die(sourceProjectile);
            }
        }

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_ShowDamagePopup(Vector3 position, float damage, NetworkBool isCritical)
        {
            if (DamagePopupManager.Instance == null)
            {
                Debug.LogWarning("[PvpWeaponHealth] DamagePopupManager is missing.");
                return;
            }

            DamagePopupManager.Instance.Show(position, damage, isCritical);
        }

        private void Die(NetworkProjectileIdentity sourceProjectile)
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;

            PlayerSide killerSide = ResolveKillerSide(sourceProjectile);

            Debug.Log($"[PvpWeaponHealth] Dead. Target: {_identity.Owner}/{_identity.Side}, KillerSide: {killerSide}");

            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_matchStateController != null)
            {
                _matchStateController.AddScore(killerSide);
            }
            else
            {
                Debug.LogWarning("[PvpWeaponHealth] MatchStateController is missing.");
            }
        }

        private void ResetHealth()
        {
            CurrentHealth = _maxHealth;
            IsDead = false;

            Debug.Log($"[PvpWeaponHealth] Reset health. Owner: {_identity.Owner}, Side: {_identity.Side}, HP: {CurrentHealth}");
        }

        // 매치 상태 객체가 아직 생성되지 않았으면 동기화 값을 읽을 수 없다.
        private bool TryReadMatchState(out PvpMatchState matchState)
        {
            matchState = PvpMatchState.None;

            if (_matchStateController == null)
            {
                _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
            }

            if (_matchStateController == null ||
                _matchStateController.Object == null ||
                !_matchStateController.Object.IsValid)
            {
                return false;
            }

            matchState = _matchStateController.CurrentState;
            return true;
        }

        // 자기 진영 투사체나 출처 없는 피해로 죽으면 상대 진영이 득점한다. 진영을 알 수 없으면 없음을 준다.
        private PlayerSide ResolveKillerSide(NetworkProjectileIdentity sourceProjectile)
        {
            if (sourceProjectile != null && !sourceProjectile.IsSameSide(_identity.Side))
            {
                return sourceProjectile.OwnerSide;
            }

            return PlayerSides.Opposite(_identity.Side);
        }
    }
}
