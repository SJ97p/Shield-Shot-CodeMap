using Shield_Shot.InputSystem.Data;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체에 특성을 주입하는 ScriptableObject의 공통 정보와 동작을 정의한다.</summary>
    public abstract class ProjectileBehaviorSO : ScriptableObject
    {
        [Header("Behavior Base Info")]
        public string BehaviorID;
        public string BehaviorName;
        public Sprite Icon;

        [Header("Network")]
        [SerializeField] private int networkCode;

        public int NetworkCode => networkCode;

        [TextArea(2, 5)]
        public string Description;

        [SerializeField, Min(1)] private int maxLevel = 1;

        [Tooltip("Lower values run earlier. Example: Split=10, Reflect=50")]
        public int Priority = 100;

        public int MaxLevel => Mathf.Max(1, maxLevel);


        /// <summary>그 종류의 무기로 쏠 때 효과가 있는지 알려주며, 기본은 모든 무기에 효과가 있다.</summary>
        public virtual bool HasEffectWith(WeaponType weaponType)
        {
            return true;
        }

        /// <summary>투사체가 있고 그 투사체를 쏜 무기에 효과가 있으면 주입할 수 있다고 알려준다.</summary>
        public bool CanInject(ProjectileBase projectile)
        {
            return projectile != null && HasEffectWith(projectile.SourceWeaponType);
        }

        /// <summary>지정한 레벨에 맞는 특성을 투사체에 주입한다.</summary>
        public abstract void InjectBehavior(ProjectileBase projectile, int currentLevel);

        /// <summary>설명 문구에 현재, 다음, 최대 레벨을 채워 주고, 비었으면 레벨만 표시한다.</summary>
        public virtual string GetDynamicDescription(int currentLevel)
        {
            int nextLevel = Mathf.Clamp(currentLevel + 1, 1, MaxLevel);

            if (string.IsNullOrWhiteSpace(Description))
            {
                return $"Lv. {nextLevel}/{MaxLevel}";
            }

            try
            {
                return string.Format(Description, currentLevel, nextLevel, MaxLevel);
            }
            catch (System.FormatException)
            {
                return Description;
            }
        }
    }
}
