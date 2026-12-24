using Shield_Shot.GameplayCore.Weapon.Core;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;
using System.Collections.Generic;

namespace Shield_Shot.GameplayCore.Weapon.Aim
{
    /// <summary>무기의 조준선을 켜고 끄며 예측 경로를 LineRenderer로 그린다.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class AimLineRenderer : MonoBehaviour
    {
        #region Inspector
        [Header("Distance Settings")]
        [Tooltip("차징 0% 일 때 조준선 최소 거리")]
        [SerializeField] private float minLineDistance = 0.1f;

        [Tooltip("차징 100% 일 때 조준선 최대 거리")]
        [SerializeField] private float maxLineDistance = 99f;

        [Header("Collision Settings")]
        [Tooltip("기본 벽 반사 횟수 (특성이 없을 때의 기초값)")]
        [SerializeField] private int defaultBounceCount = 0;

        [Tooltip("투사체 프리팹의 벽 레이어를 알 수 없을 때 벽으로 인식할 레이어 마스크")]
        [SerializeField] private LayerMask wallLayerMask;

        // 조준선은 아래 두 값을 읽지 않는다. 반사 횟수는 StandardReflectBehaviorSO의 공식으로, 대상 특성은 타입으로 정한다.
        // 프리팹에 저장된 값이 있어 필드만 남아 있다.
#pragma warning disable 0414
        [Header("Player Status Link")]
        [Tooltip("사용하지 않는다. 플레이어 리스트에서 찾을 반사 특성 SO 에셋")]
        [SerializeField] private ProjectileBehaviorSO reflectBehaviorSO;

        [Tooltip("사용하지 않는다. 반사 특성 1레벨당 추가될 반사 횟수")]
        [SerializeField] private int bounceCountPerLevel = 1;
#pragma warning restore 0414

        [Header("Line Shape")]
        [SerializeField, Min(0)] private int cornerVertices = 6;
        [SerializeField, Min(0)] private int capVertices = 4;
        [SerializeField, Min(0f)] private float bounceCornerInset = 0.06f;

        [Header("Collision Prediction")]
        [SerializeField] private bool useProjectileCollisionRadius = true;
        [SerializeField, Min(0f)] private float fallbackCastRadius;
        [SerializeField, Min(0.01f)] private float castRadiusMultiplier = 1f;
        [SerializeField, Min(0f)] private float maxPredictionCastRadius = 0.18f;

        [Header("Diagnostics")]
        [SerializeField] private bool enableDebugLogging;
        #endregion

        #region 내부 참조
        private LineRenderer lineRenderer;
        private WeaponBase currentWeapon;
        private readonly AimBouncePath _bouncePath = new AimBouncePath();
        private Vector3[] _positionsArrayBuffer = System.Array.Empty<Vector3>();
        private MaterialPropertyBlock _linePropertyBlock;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int MainTexScaleOffsetId = Shader.PropertyToID("_MainTex_ST");

        public float MaxLineDistance => maxLineDistance;
        /// <summary>지금 조준선이 벽으로 보는 레이어다. 현재 무기의 투사체가 벽으로 보는 레이어와 같다.</summary>
        public LayerMask WallLayerMask => ResolveWallLayerMask();
        public int DefaultBounceCount => defaultBounceCount;
        #endregion

        #region Unity 생명주기
        private void Awake()
        {
            lineRenderer = GetComponent<LineRenderer>();
            lineRenderer.useWorldSpace = true;
            lineRenderer.enabled = false;

            gameObject.layer = 0;
        }
        #endregion

        #region 공개 메서드

        // 조준선 활성화
        public void Show(WeaponBase activeWeapon)
        {
            if (activeWeapon == null || lineRenderer == null) return;

            if (currentWeapon == activeWeapon && lineRenderer.enabled) return;

            // 무기가 들고 있는 고유 비주얼 데이터를 통째로 가로채서 라인 렌더러에 주입
            currentWeapon = activeWeapon;
            WeaponAimVisualData visual = activeWeapon.AimVisualData;

            // material getter는 부를 때마다 복제본을 남기므로 공유 재질을 그대로 쓰고, 타일링은 PropertyBlock으로 덮는다.
            lineRenderer.sharedMaterial = visual.LineMaterial;
            lineRenderer.useWorldSpace = true;
            lineRenderer.startWidth = visual.StartWidth;
            lineRenderer.endWidth = visual.EndWidth;
            lineRenderer.textureMode = visual.TextureMode;
            lineRenderer.numCornerVertices = cornerVertices;
            lineRenderer.numCapVertices = capVertices;

            ApplyTextureScale(visual.LineMaterial, visual.TextureScale);

            lineRenderer.enabled = true;
        }

        // 조준선 비활성화
        public void Hide()
        {
            currentWeapon = null;
            if (lineRenderer != null) lineRenderer.enabled = false;
        }

        // 조준선 경로를 갱신
        public void UpdateLine(Vector3 aimDirection, float chargeRatio, Vector3 origin)
        {
            Vector3 worldDir = AimDirectionUtility.ToWorldXZ(aimDirection);
            if (worldDir == Vector3.zero) return;

            int currentMaxBounce = AimBounceCount.Calculate(
                currentWeapon, defaultBounceCount, enableDebugLogging);
            float castRadius = ResolveCastRadius();
            Vector3 predictionOrigin = ResolvePredictionOrigin(origin, worldDir);

            float totalDistance = Mathf.Lerp(minLineDistance, maxLineDistance, chargeRatio);
            List<Vector3> points = _bouncePath.Calculate(
                predictionOrigin, worldDir, totalDistance, currentMaxBounce, castRadius,
                ResolveWallLayerMask(), bounceCornerInset);

            // 포인트 개수가 이전 프레임과 같으면 배열을 재사용한다 (조준 중 대부분의 프레임이 여기 해당)
            if (_positionsArrayBuffer.Length != points.Count)
            {
                _positionsArrayBuffer = new Vector3[points.Count];
            }
            points.CopyTo(_positionsArrayBuffer);

            lineRenderer.positionCount = _positionsArrayBuffer.Length;
            lineRenderer.SetPositions(_positionsArrayBuffer);
        }

        private Vector3 ResolvePredictionOrigin(Vector3 firePointOrigin, Vector3 worldDirection)
        {
            if (currentWeapon != null &&
                currentWeapon.ProjectileFireHandler is IProjectileAimPredictionProvider predictionProvider)
            {
                return predictionProvider.GetPredictedProjectileOrigin(firePointOrigin, worldDirection);
            }

            return firePointOrigin;
        }
        #endregion

        #region 내부 메서드
        private float ResolveCastRadius()
        {
            float radius = fallbackCastRadius;

            if (useProjectileCollisionRadius &&
                currentWeapon != null &&
                currentWeapon.ProjectileFireHandler is IProjectileAimPredictionProvider predictionProvider &&
                predictionProvider.TryGetProjectileCollisionRadius(currentWeapon.Type, out float predictedRadius))
            {
                radius = predictedRadius;
                return ClampPredictionCastRadius(radius * castRadiusMultiplier);
            }

            if (useProjectileCollisionRadius &&
                currentWeapon != null &&
                ProjectileManager.Instance != null &&
                ProjectileManager.Instance.TryGetProjectileCollisionRadius(currentWeapon.Type, out float projectileRadius))
            {
                radius = projectileRadius;
                return ClampPredictionCastRadius(radius * castRadiusMultiplier);
            }

            return ClampPredictionCastRadius(radius);
        }

        private float ClampPredictionCastRadius(float radius)
        {
            float safeRadius = Mathf.Max(0f, radius);
            return maxPredictionCastRadius > 0f
                ? Mathf.Min(safeRadius, maxPredictionCastRadius)
                : safeRadius;
        }

        // 실제 탄과 같은 벽에서 튕기도록 현재 무기의 투사체 프리팹이 벽으로 보는 레이어를 읽는다.
        // 프리팹을 알 수 없으면(풀이 없는 무기, 풀 관리자가 없는 씬) 인스펙터의 wallLayerMask를 쓴다.
        private LayerMask ResolveWallLayerMask()
        {
            if (currentWeapon != null &&
                ProjectileManager.Instance != null &&
                ProjectileManager.Instance.TryGetPool(currentWeapon.Type, out ProjectileObjectPool pool) &&
                pool != null &&
                pool.Prefab != null)
            {
                LayerMask projectileWallMask = pool.Prefab.EnvironmentLayerMask;
                if (projectileWallMask.value != 0)
                {
                    return projectileWallMask;
                }
            }

            return wallLayerMask;
        }

        // 셰이더의 _MainTex 타일링만 이 LineRenderer에 한해 덮어쓴다. 오프셋은 재질 값을 유지한다.
        private void ApplyTextureScale(Material lineMaterial, Vector2 textureScale)
        {
            _linePropertyBlock ??= new MaterialPropertyBlock();
            _linePropertyBlock.Clear();

            if (lineMaterial != null && lineMaterial.HasProperty(MainTexId))
            {
                Vector2 textureOffset = lineMaterial.GetTextureOffset(MainTexId);
                _linePropertyBlock.SetVector(
                    MainTexScaleOffsetId,
                    new Vector4(textureScale.x, textureScale.y, textureOffset.x, textureOffset.y));
            }

            lineRenderer.SetPropertyBlock(_linePropertyBlock);
        }

        #endregion
    }
}
