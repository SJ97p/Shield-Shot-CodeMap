using System.Collections.Generic;
using Shield_Shot.GameplayCore.Monster.Status;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>등록된 대상이 밟은 칸을 확인해 속성에 맞는 상태 이상을 건다.</summary>
    public class ElementFieldEffectSystem : MonoBehaviour
    {
        private const string BurnStatusID = "Burn";
        private const string ShockStatusID = "Shock";
        private const string SlowStatusID = "Slow";
        private const string FrozenStatusID = "Frozen";
        private const string ToxicSmokeStatusID = "ToxicSmoke";

        [Header("References")]
        [SerializeField] private ElementFieldGrid _fieldGrid;

        [Header("Target Registration")]
        [SerializeField] private bool _autoFindTargets;
        [SerializeField, Min(0.05f)] private float _targetRefreshInterval = 1f;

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

        [Header("Debug")]
        [SerializeField] private int _debugTargetCount;

        private readonly List<StatusEffectController> _targets = new();
        private readonly Dictionary<int, float> _nextApplyTimeByTarget = new();
        private readonly ElementFieldTargetSampler _sampler = new();

        private float _nextTargetRefreshTime;

        public int TargetCount => _targets.Count;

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

            if (_autoFindTargets && Time.time >= _nextTargetRefreshTime)
            {
                RefreshTargetsFromScene();
                _nextTargetRefreshTime = Time.time + _targetRefreshInterval;
            }
            _debugTargetCount = _targets.Count;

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
            _debugTargetCount = _targets.Count;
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
            _debugTargetCount = _targets.Count;
        }

        /// <summary>목록을 비우고 씬의 활성 StatusEffectController를 모두 다시 등록한다.</summary>
        [ContextMenu("Refresh Targets From Scene")]
        public void RefreshTargetsFromScene()
        {
            _targets.Clear();
            _nextApplyTimeByTarget.Clear();
            _sampler.Clear();

            StatusEffectController[] foundTargets =
                FindObjectsByType<StatusEffectController>(FindObjectsSortMode.None);

            for (int i = 0; i < foundTargets.Length; i++)
            {
                StatusEffectController target = foundTargets[i];

                if (target != null && target.isActiveAndEnabled)
                {
                    RegisterTarget(target);
                }
            }

            Debug.Log($"[ElementFieldEffectSystem] Refreshed targets. Count: {_targets.Count}");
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

                if (!TryCreateStatusEffect(cellData, out StatusEffectData effect))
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
            _debugTargetCount = _targets.Count;
        }

        private bool TryCreateStatusEffect(ElementFieldCellData cellData, out StatusEffectData effect)
        {
            switch (cellData.CurrentElement)
            {
                case ElementType.Fire:
                    effect = new StatusEffectData(
                        statusID: BurnStatusID,
                        type: StatusEffectType.Burn,
                        duration: _burnDuration,
                        tickInterval: _burnTickInterval,
                        damagePerTick: _burnDamagePerTick,
                        source: this,
                        showDamagePopup: true,
                        tickVfxType: _tickVfxType,
                        vfxAutoReleaseTime: _vfxAutoReleaseTime
                    );
                    return true;

                case ElementType.Lightning:
                    effect = new StatusEffectData(
                        statusID: ShockStatusID,
                        type: StatusEffectType.Shock,
                        duration: _shockDuration,
                        tickInterval: _shockTickInterval,
                        damagePerTick: _shockDamagePerTick,
                        source: this,
                        showDamagePopup: true,
                        tickVfxType: _tickVfxType,
                        vfxAutoReleaseTime: _vfxAutoReleaseTime
                    );
                    return true;

                case ElementType.Ice:
                    if (cellData.LastReactionType == ElementReactionType.Freeze)
                    {
                        effect = new StatusEffectData(
                            statusID: FrozenStatusID,
                            type: StatusEffectType.Frozen,
                            duration: _frozenDuration,
                            source: this,
                            showDamagePopup: false,
                            tickVfxType: VFXType.None
                        );
                        return true;
                    }

                    effect = new StatusEffectData(
                        statusID: SlowStatusID,
                        type: StatusEffectType.Slow,
                        duration: _slowDuration,
                        slowMultiplier: _slowMultiplier,
                        source: this,
                        showDamagePopup: false,
                        tickVfxType: VFXType.None
                    );
                    return true;

                case ElementType.Poison:
                    effect = new StatusEffectData(
                        statusID: ToxicSmokeStatusID,
                        type: StatusEffectType.Poison,
                        duration: _toxicDuration,
                        tickInterval: _toxicTickInterval,
                        damagePerTick: _toxicDamagePerTick,
                        source: this,
                        showDamagePopup: true,
                        tickVfxType: _tickVfxType,
                        vfxAutoReleaseTime: _vfxAutoReleaseTime
                    );
                    return true;
            }

            effect = default;
            return false;
        }
    }
}
