using System;
using Fusion;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>네트워크로 보내는 증강 한 건의 코드와 레벨, 행동 코드 상수를 정의한다.</summary>
    [Serializable]
    public struct PvpProjectileAugmentEntry : INetworkStruct
    {
        public int BehaviorCode;
        public int Level;

        public bool IsValid => BehaviorCode != 0 && Level > 0;

        public PvpProjectileAugmentEntry(int behaviorCode, int level)
        {
            BehaviorCode = behaviorCode;
            Level = level;
        }
    }

    public static class PvpProjectileBehaviorCode
    {
        // Code format: thousands digit = major category, hundreds digit = subcategory, last two digits = effect index.
        // 1000 Reflect, 2000 Pierce, 3000 Split/Clone, 4000 Targeting/Chain, 5000 Damage, 6000 Status, 9000 Visual/System.
        public const int StandardReflect = 1101;
        public const int RandomReflect = 1201;
        public const int Pierce = 2101;
        public const int Split = 3101;
        public const int ChainLightning = 4101;
        public const int DefaultDamage = 5101;
        public const int Poison = 6101;
        public const int ElementTrailFire = 6201;
        public const int ElementTrailWind = 6202;
        public const int WindFieldBoost = 6203;
        public const int ElementTrailIce = 6204;
        public const int FreezeHit = 6205;
        public const int HitImpactFX = 9101;
        public const int WallCollisionFX = 9201;
    }
}
