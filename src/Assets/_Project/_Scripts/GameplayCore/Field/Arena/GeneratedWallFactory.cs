using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>생성 벽을 만들고 레이어와 머티리얼 타일링을 적용하며 지운다.</summary>
    internal static class GeneratedWallFactory
    {
        /// <summary>부모 아래에 벽 프리팹을 만들고 이름, 로컬 위치, 로컬 크기를 정한다.</summary>
        public static GameObject Create(
            GameObject prefab,
            Transform parent,
            string name,
            Vector3 localPosition,
            Vector3 localScale)
        {
            GameObject wall = Object.Instantiate(prefab, parent);
            wall.name = name;
            wall.transform.localPosition = localPosition;
            wall.transform.localRotation = Quaternion.identity;
            wall.transform.localScale = localScale;
            return wall;
        }

        /// <summary>벽과 모든 자식의 레이어를 바꾼다.</summary>
        public static void SetLayer(GameObject wall, int layer)
        {
            SetLayerRecursively(wall.transform, layer);
        }

        /// <summary>벽 크기에 맞춰 머티리얼 반복 횟수를 적용하며, 컴포넌트가 없으면 붙인다.</summary>
        public static void FitMaterialTiling(GameObject wall, Vector3 localScale, float worldUnitsPerTile)
        {
            if (wall == null)
            {
                return;
            }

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
