using Shield_Shot.Core.Materials;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체의 재질을 잠시 바꾸고 원래 재질로 되돌린다.</summary>
    public sealed class ProjectileMaterialOverride
    {
        private readonly MaterialSwap _materialSwap = new MaterialSwap();
        private Renderer[] _cachedRenderers;
        private Material _currentMaterial;
        private bool _replacesAllMaterialSlots;

        /// <summary>먼저 원래 재질로 되돌린 뒤, 첫 칸이나 모든 칸을 새 재질로 바꾼다.</summary>
        public void Apply(GameObject target, Material material, bool replaceAllMaterialSlots)
        {
            Restore();

            if (material == null)
            {
                return;
            }

            bool hasOverride = _materialSwap.Apply(GetRenderers(target), material, replaceAllMaterialSlots);
            _currentMaterial = hasOverride ? material : null;
            _replacesAllMaterialSlots = replaceAllMaterialSlots;
        }

        /// <summary>바꾼 재질이 있으면 Renderer마다 원래 재질로 되돌린다.</summary>
        public void Restore()
        {
            _materialSwap.Restore();
            _currentMaterial = null;
        }

        /// <summary>지금 바꿔 둔 재질이 있으면 다른 투사체에도 똑같이 입힌다.</summary>
        public void CopyTo(ProjectileBase targetProjectile)
        {
            if (_currentMaterial != null)
            {
                targetProjectile.ApplyMaterialOverride(_currentMaterial, _replacesAllMaterialSlots);
            }
        }

        private Renderer[] GetRenderers(GameObject target)
        {
            if (_cachedRenderers == null || _cachedRenderers.Length == 0)
            {
                _cachedRenderers = target.GetComponentsInChildren<Renderer>(true);
            }

            return _cachedRenderers;
        }
    }
}
