using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>생성 벽에 입힐 레이어와 머티리얼 타일링 설정을 묶은 값이다.</summary>
    internal readonly struct GeneratedWallStyle
    {
        public readonly bool OverrideLayer;
        public readonly int Layer;
        public readonly bool FitMaterialTiling;
        public readonly float WorldUnitsPerTile;

        public GeneratedWallStyle(bool overrideLayer, int layer, bool fitMaterialTiling, float worldUnitsPerTile)
        {
            OverrideLayer = overrideLayer;
            Layer = layer;
            FitMaterialTiling = fitMaterialTiling;
            WorldUnitsPerTile = worldUnitsPerTile;
        }
    }

    /// <summary>생성 벽을 만들고 레이어와 머티리얼 타일링을 적용하며 지운다.</summary>
    internal static class GeneratedWallFactory
    {
        /// <summary>레이어 이름을 번호로 바꿔 벽 모양 값을 만든다. 이름이 비었거나 없는 레이어면 프리팹의 레이어를 두며, 없는 레이어는 경고한다.</summary>
        public static GeneratedWallStyle ResolveStyle(
            bool overrideLayer,
            string layerName,
            bool fitMaterialTiling,
            float worldUnitsPerTile,
            string ownerName)
        {
            int layer = -1;

            if (overrideLayer && !string.IsNullOrWhiteSpace(layerName))
            {
                layer = LayerMask.NameToLayer(layerName);

                if (layer < 0)
                {
                    Debug.LogWarning($"[{ownerName}] Layer not found: {layerName}");
                }
            }

            return new GeneratedWallStyle(layer >= 0, layer, fitMaterialTiling, worldUnitsPerTile);
        }

        /// <summary>부모 아래에 벽 프리팹을 만들고 이름, 로컬 위치, 로컬 크기, 레이어와 타일링을 정한다.</summary>
        public static GameObject Create(
            GameObject prefab,
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale,
            in GeneratedWallStyle style)
        {
            GameObject wall = Object.Instantiate(prefab, parent);
            wall.name = name;
            wall.transform.localPosition = localPosition;
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = localScale;

            if (style.OverrideLayer)
            {
                SetLayerRecursively(wall.transform, style.Layer);
            }

            if (style.FitMaterialTiling)
            {
                FitMaterialTiling(wall, localScale, style.WorldUnitsPerTile);
            }

            return wall;
        }

        private static void FitMaterialTiling(GameObject wall, Vector3 localScale, float worldUnitsPerTile)
        {
            GeneratedWallMaterialTiling tiling = wall.GetComponent<GeneratedWallMaterialTiling>();
            if (tiling == null)
            {
                tiling = wall.AddComponent<GeneratedWallMaterialTiling>();
            }

            tiling.Apply(localScale, worldUnitsPerTile);
        }

        /// <summary>루트의 자식 가운데 이름이 접두어로 시작하는 벽을 모두 없앤다.</summary>
        public static void DestroyAll(Transform root, string namePrefix)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (!child.name.StartsWith(namePrefix, System.StringComparison.Ordinal))
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Object.Destroy(child.gameObject);
                }
                else
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void SetLayerRecursively(Transform target, int layer)
        {
            target.gameObject.layer = layer;

            for (int i = 0; i < target.childCount; i++)
            {
                SetLayerRecursively(target.GetChild(i), layer);
            }
        }
    }
}
