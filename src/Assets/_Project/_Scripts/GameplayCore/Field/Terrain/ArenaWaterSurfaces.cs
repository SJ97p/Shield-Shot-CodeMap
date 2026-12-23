using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    internal struct ArenaWaterSurfaceSettings
    {
        public GameObject Prefab;
        public float YOffset;
        public Transform Parent;
        public bool UseProceduralMesh;
        public int Segments;
        public float EdgeNoise;
        public Material IceMaterial;
    }

    /// <summary>연못마다 물 표면 오브젝트를 만들고, 얼어붙은 곳에 닿으면 얼음 재질로 바꾼다.</summary>
    internal sealed class ArenaWaterSurfaces
    {
        private const string SurfaceNamePrefix = "WaterSurface_Pond_";

        private readonly List<GameObject> _surfaces = new();

        /// <summary>기존 물 표면을 없애고 연못마다 새로 만들며, 표면 프리팹이 없으면 그대로 둔다.</summary>
        public void RebuildForPonds(
            ElementFieldGrid grid,
            IReadOnlyList<ArenaPond> ponds,
            float waterLevel,
            in ArenaWaterSurfaceSettings settings)
        {
            if (settings.Prefab == null)
            {
                return;
            }

            Clear();

            for (int i = 0; i < ponds.Count; i++)
            {
                if (settings.UseProceduralMesh && TryGetPrefabMaterial(settings.Prefab, out Material waterMaterial))
                {
                    SpawnProceduralSurface(grid, ponds[i], waterLevel, waterMaterial, settings);
                }
                else
                {
                    SpawnPrefabSurface(grid, ponds[i], waterLevel, settings);
                }
            }

            RefreshFrozenMaterials(grid, settings.Parent, settings.IceMaterial);
        }

        /// <summary>기존 물 표면을 없애고 연못 하나의 표면을 프리팹 그대로 만든다.</summary>
        public void RebuildFromPrefab(
            ElementFieldGrid grid,
            ArenaPond pond,
            float waterLevel,
            in ArenaWaterSurfaceSettings settings)
        {
            if (settings.Prefab == null)
            {
                return;
            }

            Clear();
            SpawnPrefabSurface(grid, pond, waterLevel, settings);
        }

        /// <summary>기억하고 있는 물 표면 오브젝트를 모두 없앤다.</summary>
        public void Clear()
        {
            for (int i = _surfaces.Count - 1; i >= 0; i--)
            {
                GameObject surface = _surfaces[i];

                if (surface == null)
                {
                    continue;
                }

                if (Application.isPlaying)
                {
                    Object.Destroy(surface);
                }
                else
                {
                    Object.DestroyImmediate(surface);
                }
            }

            _surfaces.Clear();
        }

        /// <summary>씬의 물 표면을 다시 모아 얼음 칸에 닿은 것의 재질을 얼음으로 바꾼다.</summary>
        public void RefreshFrozenMaterials(ElementFieldGrid grid, Transform surfaceRoot, Material iceMaterial)
        {
            if (grid == null || iceMaterial == null)
            {
                return;
            }

            CollectSurfacesFromScene(surfaceRoot);

            for (int i = 0; i < _surfaces.Count; i++)
            {
                GameObject surface = _surfaces[i];
                if (surface == null)
                {
                    continue;
                }

                if (!DoesSurfaceTouchFrozenTerrain(grid, surface))
                {
                    continue;
                }

                ApplyMaterial(surface, iceMaterial);
            }
        }

        private void SpawnPrefabSurface(
            ElementFieldGrid grid,
            ArenaPond pond,
            float waterLevel,
            in ArenaWaterSurfaceSettings settings)
        {
            GameObject surface = Object.Instantiate(
                settings.Prefab,
                ResolveSurfacePosition(grid, pond, waterLevel, settings),
                Quaternion.identity,
                settings.Parent
            );
            surface.name = GetSurfaceName(pond);
            FitToDiameter(surface, ResolveDiameter(grid, pond));
            _surfaces.Add(surface);
            ApplyIceMaterialIfFrozen(grid, surface, pond.CenterCell, settings.IceMaterial);
        }

        private void SpawnProceduralSurface(
            ElementFieldGrid grid,
            ArenaPond pond,
            float waterLevel,
            Material waterMaterial,
            in ArenaWaterSurfaceSettings settings)
        {
            GameObject surface = new GameObject(GetSurfaceName(pond));
            surface.transform.SetParent(settings.Parent, false);
            surface.transform.position = ResolveSurfacePosition(grid, pond, waterLevel, settings);

            MeshFilter meshFilter = surface.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = surface.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = waterMaterial;
            meshFilter.sharedMesh = CreateSurfaceMesh(
                surface.name + "_Mesh",
                ResolveDiameter(grid, pond),
                pond.CenterCell,
                settings
            );

            _surfaces.Add(surface);
            ApplyIceMaterialIfFrozen(grid, surface, pond.CenterCell, settings.IceMaterial);
        }

        private static string GetSurfaceName(ArenaPond pond)
        {
            return $"{SurfaceNamePrefix}{pond.CenterCell.x}_{pond.CenterCell.y}";
        }

        private static float ResolveDiameter(ElementFieldGrid grid, ArenaPond pond)
        {
            float cellSize = grid.CellSize;
            return Mathf.Max(cellSize, pond.RadiusCells * cellSize * 2f);
        }

        private static Vector3 ResolveSurfacePosition(
            ElementFieldGrid grid,
            ArenaPond pond,
            float waterLevel,
            in ArenaWaterSurfaceSettings settings)
        {
            Vector3 pondCenter = grid.CellToWorld(pond.CenterCell);
            return new Vector3(pondCenter.x, waterLevel + settings.YOffset, pondCenter.z);
        }

        private static bool TryGetPrefabMaterial(GameObject prefab, out Material material)
        {
            Renderer renderer = prefab.GetComponentInChildren<Renderer>();

            if (renderer == null || renderer.sharedMaterial == null)
            {
                material = null;
                return false;
            }

            material = renderer.sharedMaterial;
            return true;
        }

        private static Mesh CreateSurfaceMesh(
            string meshName,
            float diameter,
            Vector2Int centerCell,
            in ArenaWaterSurfaceSettings settings)
        {
            int segments = Mathf.Max(8, settings.Segments);
            Vector3[] vertices = new Vector3[segments + 1];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 3];
            float radius = diameter * 0.5f;

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float noise = ArenaPondPlacer.Hash01(centerCell.x, centerCell.y, i, 97) - 0.5f;
                float edgeRadius = radius * (1f + noise * settings.EdgeNoise);
                float x = Mathf.Cos(angle) * edgeRadius;
                float z = Mathf.Sin(angle) * edgeRadius;

                vertices[i + 1] = new Vector3(x, 0f, z);
                uvs[i + 1] = new Vector2(
                    0.5f + x / Mathf.Max(0.001f, diameter),
                    0.5f + z / Mathf.Max(0.001f, diameter)
                );

                int triangleIndex = i * 3;
                triangles[triangleIndex] = 0;
                triangles[triangleIndex + 1] = i == segments - 1 ? 1 : i + 2;
                triangles[triangleIndex + 2] = i + 1;
            }

            Mesh mesh = new Mesh
            {
                name = meshName,
                vertices = vertices,
                uv = uvs,
                triangles = triangles
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void FitToDiameter(GameObject surface, float diameter)
        {
            if (!TryGetRendererBounds(surface, out Bounds bounds))
            {
                surface.transform.localScale = new Vector3(diameter, 1f, diameter);
                return;
            }

            float currentWidth = Mathf.Max(0.001f, bounds.size.x);
            float currentDepth = Mathf.Max(0.001f, bounds.size.z);
            Vector3 scale = surface.transform.localScale;

            scale.x *= diameter / currentWidth;
            scale.z *= diameter / currentDepth;
            surface.transform.localScale = scale;
        }

        private static bool TryGetRendererBounds(GameObject target, out Bounds bounds)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            bounds = default;
            bool hasBounds = false;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                    continue;
                }

                bounds.Encapsulate(renderer.bounds);
            }

            return hasBounds;
        }

        private static void ApplyIceMaterialIfFrozen(
            ElementFieldGrid grid,
            GameObject surface,
            Vector2Int centerCell,
            Material iceMaterial)
        {
            if (iceMaterial == null ||
                !grid.TryGetCellData(centerCell, out ElementFieldCellData data) ||
                data.TerrainElement != TerrainElementType.Ice)
            {
                return;
            }

            ApplyMaterial(surface, iceMaterial);
        }

        private void CollectSurfacesFromScene(Transform surfaceRoot)
        {
            AddNamedSurfaces(surfaceRoot.GetComponentsInChildren<Transform>(true));

            Renderer[] sceneRenderers = Object.FindObjectsByType<Renderer>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < sceneRenderers.Length; i++)
            {
                Renderer sceneRenderer = sceneRenderers[i];
                if (sceneRenderer == null)
                {
                    continue;
                }

                Transform surfaceTransform = FindWaterSurfaceRoot(sceneRenderer.transform);
                if (surfaceTransform == null)
                {
                    continue;
                }

                AddSurface(surfaceTransform.gameObject);
            }
        }

        private void AddNamedSurfaces(Transform[] transforms)
        {
            for (int i = 0; i < transforms.Length; i++)
            {
                if (IsSurfaceName(transforms[i].name))
                {
                    AddSurface(transforms[i].gameObject);
                }
            }
        }

        private void AddSurface(GameObject surface)
        {
            if (!_surfaces.Contains(surface))
            {
                _surfaces.Add(surface);
            }
        }

        private static bool IsSurfaceName(string objectName)
        {
            return objectName.StartsWith(SurfaceNamePrefix, System.StringComparison.Ordinal);
        }

        private static Transform FindWaterSurfaceRoot(Transform transform)
        {
            Transform current = transform;
            while (current != null)
            {
                if (IsSurfaceName(current.name))
                {
                    return current;
                }

                current = current.parent;
            }

            return null;
        }

        private static bool DoesSurfaceTouchFrozenTerrain(ElementFieldGrid grid, GameObject surface)
        {
            if (!TryGetRendererBounds(surface, out Bounds bounds))
            {
                return grid.TryGetCellData(surface.transform.position, out ElementFieldCellData centerData) &&
                       centerData.TerrainElement == TerrainElementType.Ice;
            }

            Bounds xzBounds = FlattenBoundsToFieldPlane(bounds);
            Vector2Int cellCount = grid.CellCount;
            for (int x = 0; x < cellCount.x; x++)
            {
                for (int y = 0; y < cellCount.y; y++)
                {
                    Vector2Int coord = new Vector2Int(x, y);
                    if (!grid.TryGetCellData(coord, out ElementFieldCellData data) ||
                        data.TerrainElement != TerrainElementType.Ice)
                    {
                        continue;
                    }

                    Vector3 cellPosition = grid.CellToWorld(coord);
                    if (xzBounds.Contains(cellPosition))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Bounds FlattenBoundsToFieldPlane(Bounds bounds)
        {
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;

            center.y = 0f;
            size.y = 10000f;

            return new Bounds(center, size);
        }

        private static void ApplyMaterial(GameObject surface, Material material)
        {
            Renderer[] renderers = surface.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer targetRenderer = renderers[i];
                if (targetRenderer != null)
                {
                    targetRenderer.sharedMaterial = material;
                }
            }
        }
    }
}
