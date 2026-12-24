using System.Collections.Generic;
using Shield_Shot.Core.Geometry;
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
        public Material IceMaterial;
    }

    /// <summary>연못마다 물 표면 오브젝트를 만들어 연못과 짝지어 두고, 연못의 칸이 얼면 그 연못의 표면만 얼음 재질로 바꾼다.</summary>
    internal sealed class ArenaWaterSurfaces
    {
        private const string SurfaceNamePrefix = "WaterSurface_Pond_";

        private struct PondSurface
        {
            public ArenaPond Pond;
            public GameObject Surface;
            public Mesh GeneratedMesh;
            public bool IsFrozen;
        }

        private readonly List<PondSurface> _surfaces = new();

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
                PondSurface surface =
                    settings.UseProceduralMesh && TryGetPrefabMaterial(settings.Prefab, out Material waterMaterial)
                        ? SpawnProceduralSurface(grid, ponds[i], waterLevel, waterMaterial, settings)
                        : SpawnPrefabSurface(grid, ponds[i], waterLevel, settings);

                if (settings.IceMaterial != null && IsCenterFrozen(grid, ponds[i]))
                {
                    ApplyMaterial(surface.Surface, settings.IceMaterial);
                    surface.IsFrozen = true;
                }

                _surfaces.Add(surface);
            }
        }

        /// <summary>기억하고 있는 물 표면 오브젝트와 만들어 둔 메시를 모두 없앤다.</summary>
        public void Clear()
        {
            for (int i = _surfaces.Count - 1; i >= 0; i--)
            {
                DestroyObject(_surfaces[i].Surface);
                DestroyObject(_surfaces[i].GeneratedMesh);
            }

            _surfaces.Clear();
        }

        /// <summary>얼어붙은 칸이 속한 연못의 물 표면만 얼음 재질로 바꾼다.</summary>
        public void ApplyIceAt(Vector2Int frozenCell, Material iceMaterial)
        {
            if (iceMaterial == null)
            {
                return;
            }

            for (int i = 0; i < _surfaces.Count; i++)
            {
                PondSurface surface = _surfaces[i];

                if (surface.IsFrozen || surface.Surface == null || !surface.Pond.ContainsCell(frozenCell))
                {
                    continue;
                }

                ApplyMaterial(surface.Surface, iceMaterial);
                surface.IsFrozen = true;
                _surfaces[i] = surface;
            }
        }

        private static PondSurface SpawnPrefabSurface(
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

            // 원판은 가장자리 굴곡을 따라갈 수 없어 가장 먼 가장자리까지 덮고, 구덩이 밖은 땅이 가린다.
            FitToDiameter(surface, pond.MaxEdgeRadiusCells * grid.CellSize * 2f);

            return new PondSurface { Pond = pond, Surface = surface };
        }

        private static PondSurface SpawnProceduralSurface(
            ElementFieldGrid grid,
            ArenaPond pond,
            float waterLevel,
            Material waterMaterial,
            in ArenaWaterSurfaceSettings settings)
        {
            GameObject surface = new GameObject(GetSurfaceName(pond));
            surface.transform.SetParent(settings.Parent, false);
            surface.transform.SetPositionAndRotation(
                ResolveSurfacePosition(grid, pond, waterLevel, settings),
                grid.FieldSpace.rotation);

            Mesh mesh = CreateSurfaceMesh(surface.name + "_Mesh", pond, grid.CellWorldSize, settings.Segments);
            MeshFilter meshFilter = surface.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = surface.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = waterMaterial;
            meshFilter.sharedMesh = mesh;

            return new PondSurface { Pond = pond, Surface = surface, GeneratedMesh = mesh };
        }

        private static string GetSurfaceName(ArenaPond pond)
        {
            return $"{SurfaceNamePrefix}{pond.CenterCell.x}_{pond.CenterCell.y}";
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

        // 가장자리는 연못이 주는 반경을 그대로 쓰므로 물 칸, 구덩이와 같은 모양이 된다.
        private static Mesh CreateSurfaceMesh(string meshName, ArenaPond pond, Vector2 cellSize, int segmentCount)
        {
            int segments = Mathf.Max(8, segmentCount);
            Vector3[] vertices = new Vector3[segments + 1];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[segments * 3];
            float uvDiameter = Mathf.Max(0.001f, Mathf.Max(1, pond.RadiusCells) * Mathf.Min(cellSize.x, cellSize.y) * 2f);

            vertices[0] = Vector3.zero;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float turn = i / (float)segments;
                float angle = turn * Mathf.PI * 2f;
                float edgeRadiusCells = pond.EdgeRadiusCellsAtTurn(turn);
                float x = Mathf.Cos(angle) * edgeRadiusCells * cellSize.x;
                float z = Mathf.Sin(angle) * edgeRadiusCells * cellSize.y;

                vertices[i + 1] = new Vector3(x, 0f, z);
                uvs[i + 1] = new Vector2(0.5f + x / uvDiameter, 0.5f + z / uvDiameter);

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
            BoundsUnion union = default;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    union.Add(renderers[i].bounds);
                }
            }

            bounds = union.Value;
            return union.HasValue;
        }

        private static bool IsCenterFrozen(ElementFieldGrid grid, ArenaPond pond)
        {
            return grid.TryGetCellData(pond.CenterCell, out ElementFieldCellData data) &&
                   data.TerrainElement == TerrainElementType.Ice;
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

        private static void DestroyObject(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
