using Shield_Shot.GameplayCore.Monster.Status;
using Shield_Shot.GameplayCore.Render;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>칸 속성이 거는 상태 이상의 지속 시간, 피해, 표시 설정을 담는 값이다.</summary>
    internal struct ElementFieldStatusSettings
    {
        public float BurnDuration;
        public float BurnTickInterval;
        public float BurnDamagePerTick;
        public float ShockDuration;
        public float ShockTickInterval;
        public float ShockDamagePerTick;
        public float SlowDuration;
        public float SlowMultiplier;
        public float FrozenDuration;
        public float ToxicDuration;
        public float ToxicTickInterval;
        public float ToxicDamagePerTick;
        public VFXType TickVfxType;
        public float VfxAutoReleaseTime;
    }

    /// <summary>칸의 속성과 마지막 반응으로 그 칸이 걸 상태 이상을 정한다.</summary>
    internal static class ElementFieldStatusRule
    {
        // StatusEffectIds.Poison과 값이 달라 다른 독 상태와 따로 걸린다.
        private const string ToxicSmokeStatusId = "ToxicSmoke";

        /// <summary>그 속성의 칸이 대상에게 걸 상태 이상이 있는지 알려 준다.</summary>
        public static bool HasStatusEffect(ElementType element)
        {
            return TryCreate(element, ElementReactionType.None, default, null, out _);
        }

        /// <summary>칠해진 속성 없이 지형만으로 거는 효과의 속성을 준다. 얼음 지형은 얼음이고 나머지는 없다.</summary>
        public static ElementType TerrainEffectElement(TerrainElementType terrain)
        {
            return terrain == TerrainElementType.Ice
                ? ElementType.Ice
                : ElementType.None;
        }

        /// <summary>속성에 맞는 상태 이상을 만들며, 걸 것이 없는 속성이면 false를 준다. 얼음은 얼리기 반응이면 빙결, 아니면 둔화다.</summary>
        public static bool TryCreate(
            ElementType element,
            ElementReactionType lastReactionType,
            in ElementFieldStatusSettings settings,
            Object source,
            out StatusEffectData effect)
        {
            switch (element)
            {
                case ElementType.Fire:
                    effect = new StatusEffectData(
                        statusID: StatusEffectIds.Burn,
                        type: StatusEffectType.Burn,
                        duration: settings.BurnDuration,
                        tickInterval: settings.BurnTickInterval,
                        damagePerTick: settings.BurnDamagePerTick,
                        source: source,
                        showDamagePopup: true,
                        tickVfxType: settings.TickVfxType,
                        vfxAutoReleaseTime: settings.VfxAutoReleaseTime
                    );
                    return true;

                case ElementType.Lightning:
                    effect = new StatusEffectData(
                        statusID: StatusEffectIds.Shock,
                        type: StatusEffectType.Shock,
                        duration: settings.ShockDuration,
                        tickInterval: settings.ShockTickInterval,
                        damagePerTick: settings.ShockDamagePerTick,
                        source: source,
                        showDamagePopup: true,
                        tickVfxType: settings.TickVfxType,
                        vfxAutoReleaseTime: settings.VfxAutoReleaseTime
                    );
                    return true;

                case ElementType.Ice:
                    if (lastReactionType == ElementReactionType.Freeze)
                    {
                        effect = new StatusEffectData(
                            statusID: StatusEffectIds.Frozen,
                            type: StatusEffectType.Frozen,
                            duration: settings.FrozenDuration,
                            source: source,
                            showDamagePopup: false,
                            tickVfxType: VFXType.None
                        );
                        return true;
                    }

                    effect = new StatusEffectData(
                        statusID: StatusEffectIds.Slow,
                        type: StatusEffectType.Slow,
                        duration: settings.SlowDuration,
                        slowMultiplier: settings.SlowMultiplier,
                        source: source,
                        showDamagePopup: false,
                        tickVfxType: VFXType.None
                    );
                    return true;

                case ElementType.Poison:
                    effect = new StatusEffectData(
                        statusID: ToxicSmokeStatusId,
                        type: StatusEffectType.Poison,
                        duration: settings.ToxicDuration,
                        tickInterval: settings.ToxicTickInterval,
                        damagePerTick: settings.ToxicDamagePerTick,
                        source: source,
                        showDamagePopup: true,
                        tickVfxType: settings.TickVfxType,
                        vfxAutoReleaseTime: settings.VfxAutoReleaseTime
                    );
                    return true;
            }

            effect = default;
            return false;
        }
    }
}
