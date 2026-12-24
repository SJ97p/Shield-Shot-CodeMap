using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Monster.Status
{
    /// <summary>이번 시간 진행에서 상태 이상 하나가 줄 주기 피해 횟수를 담는 값이다.</summary>
    public readonly struct StatusEffectTick
    {
        /// <summary>틱을 줄 상태 이상의 값이다.</summary>
        public readonly StatusEffectData Effect;

        /// <summary>이번에 줄 틱 횟수다.</summary>
        public readonly int Count;

        /// <summary>상태 이상과 줄 횟수를 묶는다.</summary>
        public StatusEffectTick(StatusEffectData effect, int count)
        {
            Effect = effect;
            Count = count;
        }
    }

    /// <summary>한 대상에게 걸린 상태 이상들의 적용과 갱신, 시간 진행에 따른 틱과 만료, 이동 배율을 계산한다.</summary>
    public sealed class StatusEffectState
    {
        // 나눗셈 오차로 마지막 틱이 빠지지 않게 더하는 여유다.
        private const float TickCountEpsilon = 0.0001f;

        private sealed class ActiveEffect
        {
            public StatusEffectData Data;
            public float Elapsed;
            public float EndTime;
            public int TicksGiven;

            public ActiveEffect(StatusEffectData data)
            {
                Restart(data);
            }

            public void Restart(StatusEffectData data)
            {
                Data = data;
                Elapsed = 0f;
                EndTime = data.Duration;
                TicksGiven = 0;
            }

            // 새 효과로 바꾼다. 틱 주기가 같으면 다음 틱까지 쌓인 시간을 이어, 주기보다 잦게 다시 걸려도 틱이 밀리지 않게 한다.
            public void Replace(StatusEffectData data)
            {
                if (!Data.IsDamageOverTime || !Mathf.Approximately(Data.TickInterval, data.TickInterval))
                {
                    Restart(data);
                    return;
                }

                Elapsed = Mathf.Max(0f, Elapsed - TicksGiven * Data.TickInterval);
                Data = data;
                EndTime = Elapsed + data.Duration;
                TicksGiven = 0;
            }
        }

        private readonly Dictionary<string, ActiveEffect> _activeEffects = new Dictionary<string, ActiveEffect>();
        private readonly List<string> _expiredIds = new List<string>();

        /// <summary>지금 걸려 있는 상태 이상의 수다.</summary>
        public int Count => _activeEffects.Count;

        /// <summary>지속 시간 동안 간격마다 한 번씩 줄 때 들어가는 틱 수를 준다. 시간 진행도 같은 식으로 틱을 센다.</summary>
        public static int CountTicks(float duration, float tickInterval)
        {
            if (duration <= 0f || tickInterval <= 0f)
            {
                return 0;
            }

            return Mathf.FloorToInt(duration / tickInterval + TickCountEpsilon);
        }

        /// <summary>상태 이상을 새로 걸거나, 같은 ID가 있으면 남은 총 피해가 큰 쪽을 남기고 지금 유지되는 값을 activeEffect로 준다. 종류가 없거나 지속 시간이 0 이하면 무시하고 false를 준다.</summary>
        public bool ApplyOrRefresh(StatusEffectData newEffect, out StatusEffectData activeEffect)
        {
            activeEffect = default;

            if (newEffect.Type == StatusEffectType.None || newEffect.Duration <= 0f)
            {
                return false;
            }

            string statusID = newEffect.StatusID;

            if (!_activeEffects.TryGetValue(statusID, out ActiveEffect currentEffect))
            {
                _activeEffects.Add(statusID, new ActiveEffect(newEffect));
                activeEffect = newEffect;
                return true;
            }

            if (HasMoreTotalDamage(
                    newEffect.DamagePerSecond,
                    newEffect.Duration,
                    currentEffect.Data.DamagePerSecond,
                    currentEffect.EndTime - currentEffect.Elapsed))
            {
                currentEffect.Replace(newEffect);
            }
            else
            {
                // 새 총 피해가 남은 총 피해보다 크지 않으면 값을 바꾸지 않고 남은 시간만 새 지속 시간까지 늘린다.
                currentEffect.EndTime = Mathf.Max(currentEffect.EndTime, currentEffect.Elapsed + newEffect.Duration);
            }

            activeEffect = currentEffect.Data;
            return true;
        }

        /// <summary>시간을 진행해 이번에 줄 틱을 dueTicks에, 끝난 상태 이상을 expiredEffects에 더한다. 끝난 것은 상태에서 빠진다.</summary>
        public void Advance(float deltaTime, List<StatusEffectTick> dueTicks, List<StatusEffectData> expiredEffects)
        {
            _expiredIds.Clear();

            foreach (KeyValuePair<string, ActiveEffect> pair in _activeEffects)
            {
                ActiveEffect effect = pair.Value;
                effect.Elapsed += deltaTime;

                if (effect.Data.IsDamageOverTime)
                {
                    float tickedTime = Mathf.Min(effect.Elapsed, effect.EndTime);
                    int dueCount = CountTicks(tickedTime, effect.Data.TickInterval) - effect.TicksGiven;

                    if (dueCount > 0)
                    {
                        effect.TicksGiven += dueCount;
                        dueTicks.Add(new StatusEffectTick(effect.Data, dueCount));
                    }
                }

                if (effect.Elapsed >= effect.EndTime)
                {
                    _expiredIds.Add(pair.Key);
                    expiredEffects.Add(effect.Data);
                }
            }

            for (int i = 0; i < _expiredIds.Count; i++)
            {
                _activeEffects.Remove(_expiredIds[i]);
            }

            _expiredIds.Clear();
        }

        /// <summary>걸려 있는 상태 이상을 모두 비우고, 비운 것을 removedEffects에 더한다.</summary>
        public void Clear(List<StatusEffectData> removedEffects)
        {
            foreach (KeyValuePair<string, ActiveEffect> pair in _activeEffects)
            {
                removedEffects.Add(pair.Value.Data);
            }

            _activeEffects.Clear();
        }

        /// <summary>해당 ID의 상태 이상이 걸려 있는지 알려 준다.</summary>
        public bool Has(string statusID)
        {
            return !string.IsNullOrWhiteSpace(statusID) && _activeEffects.ContainsKey(statusID);
        }

        /// <summary>해당 종류의 상태 이상이 하나라도 걸려 있는지 알려 준다.</summary>
        public bool HasType(StatusEffectType type)
        {
            foreach (KeyValuePair<string, ActiveEffect> pair in _activeEffects)
            {
                if (pair.Value.Data.Type == type)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>빙결이나 기절이 있으면 0, 아니면 가장 강한 둔화 배율을 준다.</summary>
        public float GetMovementSpeedMultiplier()
        {
            float multiplier = 1f;

            foreach (KeyValuePair<string, ActiveEffect> pair in _activeEffects)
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

        // 새 효과의 총 피해가 걸려 있는 효과의 남은 총 피해보다 큰지 비교한다. 피해가 없는 상태는 양쪽이 0이라 거짓이다.
        private static bool HasMoreTotalDamage(
            float newDamagePerSecond,
            float newDuration,
            float activeDamagePerSecond,
            float activeRemainingTime)
        {
            return newDamagePerSecond * newDuration > activeDamagePerSecond * Mathf.Max(0f, activeRemainingTime);
        }
    }
}
