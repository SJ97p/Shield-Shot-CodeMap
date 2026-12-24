using System.Collections.Generic;
using System;
using Shield_Shot.GameplayCore.Common;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Monster.Status
{
    /// <summary>대상에게 걸린 상태 이상의 시간을 진행시키고 주기 피해 적용과 표시, 적용·제거 알림을 맡는다.</summary>
    public class StatusEffectController : MonoBehaviour
    {
        public event Action<StatusEffectData> EffectAppliedOrRefreshed;
        public event Action<StatusEffectData> EffectRemoved;

        private readonly StatusEffectState _state = new StatusEffectState();
        private readonly List<StatusEffectTick> _dueTicks = new();
        private readonly List<StatusEffectData> _expiredEffects = new();
        // 주기 피해나 제거 알림 도중에 꺼지면 ClearAll이 겹쳐 불리므로 Update의 목록과 따로 둔다.
        private readonly List<StatusEffectData> _clearedEffects = new();

        private ITakeDamage _damageable;

        private void Awake()
        {
            _damageable = GetComponent<ITakeDamage>();

            if (_damageable == null)
            {
                _damageable = GetComponentInParent<ITakeDamage>();
            }

            if (_damageable == null)
            {
                _damageable = GetComponentInChildren<ITakeDamage>();
            }
        }

        // 풀로 돌아가며 꺼질 때 비워, 다시 나온 대상에 이전 효과가 이어지지 않게 한다.
        private void OnDisable()
        {
            ClearAll();
        }

        private void Update()
        {
            if (_state.Count == 0)
            {
                return;
            }

            _dueTicks.Clear();
            _expiredEffects.Clear();
            _state.Advance(Time.deltaTime, _dueTicks, _expiredEffects);

            ApplyDueTicks();

            for (int i = 0; i < _expiredEffects.Count; i++)
            {
                EffectRemoved?.Invoke(_expiredEffects[i]);
            }
        }

        /// <summary>상태 이상을 새로 걸거나 같은 ID를 갱신하고 적용 이벤트를 알린다.</summary>
        public void ApplyOrRefresh(StatusEffectData newEffect)
        {
            if (_state.ApplyOrRefresh(newEffect, out StatusEffectData activeEffect))
            {
                EffectAppliedOrRefreshed?.Invoke(activeEffect);
            }
        }

        /// <summary>걸린 상태 이상을 모두 제거하고 각각 제거 이벤트를 알린다.</summary>
        public void ClearAll()
        {
            if (_state.Count == 0)
            {
                return;
            }

            _clearedEffects.Clear();
            _state.Clear(_clearedEffects);

            for (int i = 0; i < _clearedEffects.Count; i++)
            {
                EffectRemoved?.Invoke(_clearedEffects[i]);
            }
        }

        /// <summary>해당 ID의 상태 이상이 걸려 있는지 알려 준다.</summary>
        public bool HasEffect(string statusID)
        {
            return _state.Has(statusID);
        }

        /// <summary>해당 종류의 상태 이상이 하나라도 걸려 있는지 알려 준다.</summary>
        public bool HasEffectType(StatusEffectType type)
        {
            return _state.HasType(type);
        }

        /// <summary>빙결이나 기절이면 0, 아니면 가장 강한 둔화 배율을 돌려준다.</summary>
        public float GetMovementSpeedMultiplier()
        {
            return _state.GetMovementSpeedMultiplier();
        }

        private void ApplyDueTicks()
        {
            for (int i = 0; i < _dueTicks.Count; i++)
            {
                StatusEffectTick tick = _dueTicks[i];

                for (int count = 0; count < tick.Count; count++)
                {
                    ApplyTickDamage(tick.Effect);

                    // 주기 피해로 죽어 꺼지면 OnDisable이 남은 효과를 비우므로 더 주지 않는다.
                    if (!isActiveAndEnabled)
                    {
                        return;
                    }
                }
            }
        }

        private void ApplyTickDamage(StatusEffectData effect)
        {
            if (_damageable == null)
            {
                return;
            }

            _damageable.TakeDamage(effect.DamagePerTick);

            Vector3 effectPosition = transform.position;

            if (effect.ShowDamagePopup && DamagePopupManager.Instance != null)
            {
                DamagePopupManager.Instance.Show(effectPosition, effect.DamagePerTick, false);
            }

            if (effect.TickVfxType != VFXType.None && VFXPoolManager.Instance != null)
            {
                VFXPoolManager.Instance.SpawnVFX(
                    effect.TickVfxType,
                    effectPosition,
                    Quaternion.identity,
                    effect.VfxAutoReleaseTime
                );
            }
        }
    }
}
