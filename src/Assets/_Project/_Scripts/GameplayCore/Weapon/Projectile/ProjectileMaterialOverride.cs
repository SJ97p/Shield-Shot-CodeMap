using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Weapon.Projectile
{
    /// <summary>투사체의 재질을 잠시 바꾸고 원래 재질로 되돌린다.</summary>
    public sealed class ProjectileMaterialOverride
    {
        private readonly Dictionary<Renderer, Material[]> _originalMaterialsByRenderer = new Dictionary<Renderer, Material[]>();
        private Renderer[] _cachedRenderers;
        private Material _currentMaterial;
        private bool _replacesAllMaterialSlots;
        private bool _hasOverride;

        /// <summary>먼저 원래 재질로 되돌린 뒤, 첫 칸이나 모든 칸을 새 재질로 바꾼다.</summary>
        public void Apply(GameObject target, Material material, bool replaceAllMaterialSlots)
        {
            Restore();

            if (material == null)
            {
                return;
            }

            Renderer[] renderers = GetRenderers(target);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer targetRenderer = renderers[i];
                if (targetRenderer == null)
                {
                    continue;
                }

                Material[] originalMaterials = targetRenderer.sharedMaterials;
                if (originalMaterials == null || originalMaterials.Length == 0)
                {
                    continue;
                }

                _originalMaterialsByRenderer[targetRenderer] = originalMaterials;
                targetRenderer.sharedMaterials = CreateOverrideMaterials(originalMaterials, material, replaceAllMaterialSlots);
            }

            _hasOverride = _originalMaterialsByRenderer.Count > 0;
            _currentMaterial = _hasOverride ? material : null;
            _replacesAllMaterialSlots = replaceAllMaterialSlots;
        }

        /// <summary>바꾼 재질이 있으면 Renderer마다 원래 재질로 되돌린다.</summary>
        public void Restore()
        {
            if (!_hasOverride)
            {
                return;
            }

            foreach (var pair in _originalMaterialsByRenderer)
            {
                Renderer targetRenderer = pair.Key;
                if (targetRenderer != null)
                {
                    targetRenderer.sharedMaterials = pair.Value;
                }
            }

            _originalMaterialsByRenderer.Clear();
            _currentMaterial = null;
            _hasOverride = false;
        }

        /// <summary>지금 바꿔 둔 재질이 있으면 다른 투사체에도 똑같이 입힌다.</summary>
        public void CopyTo(ProjectileBase targetProjectile)
        {
            if (_currentMaterial != null)
            {
                targetProjectile.ApplyMaterialOverride(_currentMaterial, _replacesAllMaterialSlots);
            }
        }

        private static Material[] CreateOverrideMaterials(Material[] originalMaterials, Material material, bool replaceAllMaterialSlots)
        {
            Material[] overrideMaterials = new Material[originalMaterials.Length];
            for (int i = 0; i < overrideMaterials.Length; i++)
            {
                overrideMaterials[i] = replaceAllMaterialSlots ? material : originalMaterials[i];
            }

            if (!replaceAllMaterialSlots)
            {
                overrideMaterials[0] = material;
            }

            return overrideMaterials;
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
