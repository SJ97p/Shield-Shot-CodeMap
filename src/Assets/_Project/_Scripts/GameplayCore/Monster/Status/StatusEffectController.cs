using System.Collections.Generic;
using System;
using Shield_Shot.GameplayCore.Common;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Monster.Status
{
    /// <summary>대상에게 걸린 상태 이상의 지속 시간, 주기 피해, 이동 속도 영향을 관리한다.</summary>
    public class StatusEffectController : MonoBehaviour
    {
        public event Action<StatusEffectData> EffectAppliedOrRefreshed;
        public event Action<StatusEffectData> EffectRemoved;

        private sealed class RuntimeStatusEffect
        {
            public StatusEffectData Data;
            public float RemainingTime;
            public float TickTimer;

            public RuntimeStatusEffect(StatusEffectData data)
            {
                Data = data;
                RemainingTime = data.Duration;
                TickTimer = data.TickInterval;
            }
        }

        private readonly Dictionary<string, RuntimeStatusEffect> _activeEffects = new();
        private readonly List<string> _removeBuffer = new();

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
            if (_activeEffects.Count == 0)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _removeBuffer.Clear();

            foreach (var pair in _activeEffects)
            {
                RuntimeStatusEffect effect = pair.Value;

                effect.RemainingTime -= deltaTime;

                if (effect.Data.IsDamageOverTime)
                {
                    effect.TickTimer -= deltaTime;

                    if (effect.TickTimer <= 0f)
                    {
                        ApplyTickDamage(effect.Data);

                        // 주기 피해로 죽어 꺼지면 OnDisable이 목록을 비우므로 순회를 멈춘다.
                        if (!isActiveAndEnabled)
                        {
                            return;
                        }

                        effect.TickTimer += effect.Data.TickInterval;
                    }
                }

                if (effect.RemainingTime <= 0f)
                {
                    _removeBuffer.Add(pair.Key);
                }
            }

            for (int i = 0; i < _removeBuffer.Count; i++)
            {
                RemoveEffect(_removeBuffer[i]);
            }
        }

        /// <summary>상태 이상을 새로 걸거나 같은 ID를 갱신하고 적용 이벤트를 알린다.</summary>
        public void ApplyOrRefresh(StatusEffectData newEffect)
        {
            if (newEffect.Type == StatusEffectType.None || newEffect.Duration <= 0f)
            {
                return;
            }

            string statusID = newEffect.StatusID;

            if (!_activeEffects.TryGetValue(statusID, out RuntimeStatusEffect currentEffect))
            {
                _activeEffects.Add(statusID, new RuntimeStatusEffect(newEffect));
                EffectAppliedOrRefreshed?.Invoke(newEffect);
                return;
            }

            RefreshEffect(currentEffect, newEffect);
            EffectAppliedOrRefreshed?.Invoke(currentEffect.Data);
        }

        /// <summary>걸린 상태 이상을 모두 제거하고 각각 제거 이벤트를 알린다.</summary>
        public void ClearAll()
        {
            if (_activeEffects.Count > 0)
            {
                _removeBuffer.Clear();

                foreach (var pair in _activeEffects)
                {
                    _removeBuffer.Add(pair.Key);
                }

                for (int i = 0; i < _removeBuffer.Count; i++)
                {
                    RemoveEffect(_removeBuffer[i]);
                }

                return;
            }

            _activeEffects.Clear();
        }

        /// <summary>해당 ID의 상태 이상이 걸려 있는지 알려 준다.</summary>
        public bool HasEffect(string statusID)
        {
            return !string.IsNullOrWhiteSpace(statusID) && _activeEffects.ContainsKey(statusID);
        }

        /// <summary>해당 종류의 상태 이상이 하나라도 걸려 있는지 알려 준다.</summary>
        public bool HasEffectType(StatusEffectType type)
        {
            foreach (var pair in _activeEffects)
            {
                if (pair.Value.Data.Type == type)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>빙결이나 기절이면 0, 아니면 가장 강한 둔화 배율을 돌려준다.</summary>
        public float GetMovementSpeedMultiplier()
        {
            float multiplier = 1f;

            foreach (var pair in _activeEffects)
            {
                StatusEffectData data = pair.Value.Data;

                if (data.Type == StatusEffectType.Frozen ||
                    data.Type == StatusEffectType.Stun)
                {
                    return 0f;
                }

                if (data.Type == StatusEffectType.Slow)
                {
                    multiplier = Mathf.Min(multiplier, data.SlowMultiplier);
                }
            }

            return multiplier;
        }

        private void RefreshEffect(RuntimeStatusEffect currentEffect, StatusEffectData newEffect)
        {
            StatusEffectData currentData = currentEffect.Data;

            bool newEffectIsStronger = newEffect.DamagePerSecond > currentData.DamagePerSecond;

            if (newEffectIsStronger)
            {
                currentEffect.Data = newEffect;
                currentEffect.RemainingTime = newEffect.Duration;
                currentEffect.TickTimer = newEffect.TickInterval;
                return;
            }

            currentEffect.RemainingTime = Mathf.Max(currentEffect.RemainingTime, newEffect.Duration);

            if (currentEffect.TickTimer <= 0f && currentEffect.Data.TickInterval > 0f)
            {
                currentEffect.TickTimer = currentEffect.Data.TickInterval;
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

        private void RemoveEffect(string statusID)
        {
            if (string.IsNullOrWhiteSpace(statusID) ||
                !_activeEffects.TryGetValue(statusID, out RuntimeStatusEffect effect))
            {
                return;
            }

            _activeEffects.Remove(statusID);
            EffectRemoved?.Invoke(effect.Data);
        }
    }
}
