using System.Collections.Generic;
using Shield_Shot.GameplayCore.Monster.Status;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>등록된 대상이 밟은 칸을 확인해 속성에 맞는 상태 이상을 건다.</summary>
    public class ElementFieldEffectSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ElementFieldGrid _fieldGrid;

        [Header("Target Sampling")]
        [SerializeField] private BoundsSampleMode _boundsSampleMode = BoundsSampleMode.Auto;
        [SerializeField, Min(0.1f)] private float _largeTargetCellSpan = 1.5f;
        [SerializeField] private bool _includeTriggerColliders = true;
        [SerializeField] private ElementType[] _elementPriority =
        {
            ElementType.Fire,
            ElementType.Lightning,
            ElementType.Poison,
            ElementType.Ice
        };

        [Header("Apply")]
        [SerializeField, Min(0.05f)] private float _applyInterval = 0.35f;

        [Header("Burn")]
        [SerializeField] private float _burnDuration = 1f;
        [SerializeField] private float _burnTickInterval = 0.5f;
        [SerializeField] private float _burnDamagePerTick = 2f;

        [Header("Shock")]
        [SerializeField] private float _shockDuration = 0.8f;
        [SerializeField] private float _shockTickInterval = 0.4f;
        [SerializeField] private float _shockDamagePerTick = 2f;

        [Header("Slow")]
        [SerializeField] private float _slowDuration = 1f;
        [SerializeField, Range(0f, 1f)] private float _slowMultiplier = 0.5f;

        [Header("Frozen")]
        [SerializeField] private float _frozenDuration = 1.5f;

        [Header("Toxic Smoke")]
        [SerializeField] private float _toxicDuration = 1.5f;
        [SerializeField] private float _toxicTickInterval = 0.5f;
        [SerializeField] private float _toxicDamagePerTick = 2f;

        [Header("VFX")]
        [SerializeField] private VFXType _tickVfxType = VFXType.Hit;
        [SerializeField] private float _vfxAutoReleaseTime = 1.5f;

        private readonly List<StatusEffectController> _targets = new();
        private readonly Dictionary<int, float> _nextApplyTimeByTarget = new();
        private readonly ElementFieldTargetSampler _sampler = new();

        private void Reset()
        {
            _fieldGrid = FindFirstObjectByType<ElementFieldGrid>();
        }

        private void Update()
        {
            ElementFieldGrid grid = ResolveFieldGrid();

            if (grid == null)
            {
                return;
            }

            ApplyFieldEffects(grid);
        }

        /// <summary>대상을 필드 효과 적용 목록에 넣고 Collider를 기억하며, 중복은 무시한다.</summary>
        public void RegisterTarget(StatusEffectController target)
        {
            if (target == null)
            {
                return;
            }

            if (_targets.Contains(target))
            {
                return;
            }

            _targets.Add(target);
            _sampler.CacheColliders(target);
        }

        /// <summary>대상을 필드 효과 목록에서 빼고 관련 기록을 지운다.</summary>
        public void UnregisterTarget(StatusEffectController target)
        {
            if (target == null)
            {
                return;
            }

            _targets.Remove(target);
            int targetId = target.GetInstanceID();
            _nextApplyTimeByTarget.Remove(targetId);
            _sampler.Forget(targetId);
        }

        private ElementFieldGrid ResolveFieldGrid()
        {
            if (_fieldGrid == null)
            {
                _fieldGrid = ElementFieldGrid.Instance != null
                    ? ElementFieldGrid.Instance
                    : FindFirstObjectByType<ElementFieldGrid>();
            }

            return _fieldGrid;
        }

        private void ApplyFieldEffects(ElementFieldGrid grid)
        {
            ElementFieldStatusSettings statusSettings = CreateStatusSettings();

            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                StatusEffectController target = _targets[i];

                if (target == null || !target.isActiveAndEnabled)
                {
                    RemoveTargetAt(i);
                    continue;
                }

                int targetId = target.GetInstanceID();

                if (_nextApplyTimeByTarget.TryGetValue(targetId, out float nextApplyTime) &&
                    Time.time < nextApplyTime)
                {
                    continue;
                }

                ElementFieldSampleSettings sampleSettings = new ElementFieldSampleSettings(
                    _boundsSampleMode,
                    _largeTargetCellSpan,
                    _includeTriggerColliders,
                    _elementPriority);

                if (!_sampler.TryFindCell(grid, target, sampleSettings, out ElementFieldCellData cellData))
                {
                    continue;
                }

                if (!ElementFieldStatusRule.TryCreate(
                        cellData.CurrentElement,
                        cellData.LastReactionType,
                        statusSettings,
                        this,
                        out StatusEffectData effect))
                {
                    continue;
                }

                target.ApplyOrRefresh(effect);
                _nextApplyTimeByTarget[targetId] = Time.time + _applyInterval;
            }
        }

        private void RemoveTargetAt(int index)
        {
            StatusEffectController target = _targets[index];

            if (target != null)
            {
                int targetId = target.GetInstanceID();
                _nextApplyTimeByTarget.Remove(targetId);
                _sampler.Forget(targetId);
            }

            _targets.RemoveAt(index);
        }

        private ElementFieldStatusSettings CreateStatusSettings()
        {
            return new ElementFieldStatusSettings
            {
                BurnDuration = _burnDuration,
                BurnTickInterval = _burnTickInterval,
                BurnDamagePerTick = _burnDamagePerTick,
                ShockDuration = _shockDuration,
                ShockTickInterval = _shockTickInterval,
                ShockDamagePerTick = _shockDamagePerTick,
                SlowDuration = _slowDuration,
                SlowMultiplier = _slowMultiplier,
                FrozenDuration = _frozenDuration,
                ToxicDuration = _toxicDuration,
                ToxicTickInterval = _toxicTickInterval,
                ToxicDamagePerTick = _toxicDamagePerTick,
                TickVfxType = _tickVfxType,
                VfxAutoReleaseTime = _vfxAutoReleaseTime
            };
        }
    }
}
