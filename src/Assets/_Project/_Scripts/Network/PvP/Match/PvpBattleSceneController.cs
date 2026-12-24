using Fusion;
using Shield_Shot.Core.SceneFlow;
using Shield_Shot.GameplayCore.Field;
using Shield_Shot.GameplayCore.Network;
using Shield_Shot.GameplayCore.Network.Match;
using System.Collections;
using UnityEngine;
using Shield_Shot.InputSystem;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>대전 씬에 들어올 때 경기장, 시점, 입력을 준비하고 플레이어 생성을 시작한다.</summary>
    public sealed class PvpBattleSceneController : BaseSceneController
    {
        private const float ArenaSeedTimeoutSeconds = 5f;

        [Header("Input")]
        [SerializeField] private PlayerInputReceiver _inputReceiver;
        [SerializeField] private PvpInputPerspectiveTransformer _inputPerspectiveTransformer;

        [Header("Scene Services")]
        [SerializeField] private NetworkPlayerSpawner _playerSpawner;
        [SerializeField] private PvpCameraPerspectiveController _cameraPerspectiveController;

        [Header("Arena")]
        [SerializeField] private ArenaTerrainPainter _arenaTerrainPainter;
        [SerializeField] private ArenaBoundaryBuilder _arenaBoundaryBuilder;
        [SerializeField] private ArenaRandomReflectWallBuilder _randomReflectWallBuilder;
        [SerializeField] private ArenaCameraPresetController _arenaCameraPresetController;
        [SerializeField] private PvpMatchStateController _matchStateController;

        private MatchContext _matchContext;
        private PlayerSide _localSide = PlayerSide.None;

        protected override void OnEnterScene(SceneTransitionData transitionData)
        {
            if (!TryLoadMatchContext())
            {
                Debug.LogError("[PvpBattleSceneController] MatchContext is missing.");
                return;
            }

            if (!TryResolveLocalSide(out _localSide))
            {
                Debug.LogError("[PvpBattleSceneController] Failed to resolve local player side.");
                return;
            }

            Debug.Log($"[PvpBattleSceneController] PvP scene entered.");
            Debug.Log($"[PvpBattleSceneController] Local player side: {_localSide}");

            StartCoroutine(CoEnterSceneAfterArenaReady());
        }

        private IEnumerator CoEnterSceneAfterArenaReady()
        {
            yield return null;

            yield return CoWaitForArenaSeed();

            // 시드를 못 받으면 두 화면의 전장이 달라지므로 대전을 이어가지 않는다.
            if (!TryReadArenaSeed(out int arenaSeed))
            {
                Debug.LogError("[PvpBattleSceneController] Timed out waiting for arena seed. Leaving the match.");
                LeaveMatch();
                yield break;
            }

            GenerateArenaTerrain(arenaSeed);
            InitializeArena(arenaSeed);
            BindInputPerspective();
            ApplyCameraPerspective();
            SpawnNetworkPlayers();
        }

        protected override void OnExitScene()
        {
        }

        private bool TryLoadMatchContext()
        {
            if (!MatchContextStore.TryGet(out MatchContext matchContext) &&
                NetworkMatchManager.TryGetInstance(out NetworkMatchManager matchManager))
            {
                matchManager.TryEnsureCurrentMatchContext(out matchContext);
            }

            if (matchContext == null)
            {
                return false;
            }

            _matchContext = matchContext;
            MatchContextStore.Set(_matchContext);
            return true;
        }

        private bool TryResolveLocalSide(out PlayerSide side)
        {
            side = PlayerSide.None;

            return NetworkMatchManager.TryGetCurrentRunner(out NetworkRunner runner) &&
                   _matchContext.TryGetSide(runner.LocalPlayer, out side);
        }

        private void SpawnNetworkPlayers()
        {
            if (_playerSpawner == null)
            {
                Debug.LogError("[PvpBattleSceneController] NetworkPlayerSpawner is missing.");
                return;
            }

            NetworkMatchManager.TryGetCurrentRunner(out NetworkRunner runner);

            _ = _playerSpawner.SpawnPlayersAsync(runner, _matchContext);
        }

        // 매치 상태 객체가 생성되고 권한 측이 정한 시드가 도착할 때까지 제한 시간 안에서 기다린다.
        private IEnumerator CoWaitForArenaSeed()
        {
            float timeoutAt = Time.realtimeSinceStartup + ArenaSeedTimeoutSeconds;

            while (!CanReadMatchStateNetworkedProperties() && Time.realtimeSinceStartup < timeoutAt)
            {
                if (_matchStateController == null)
                {
                    _matchStateController = FindFirstObjectByType<PvpMatchStateController>();
                }

                yield return null;
            }

            if (!CanReadMatchStateNetworkedProperties())
            {
                yield break;
            }

            if (_matchStateController.Object.HasStateAuthority)
            {
                _matchStateController.EnsureArenaSeedInitialized();
            }

            while (!_matchStateController.ArenaSeedInitialized && Time.realtimeSinceStartup < timeoutAt)
            {
                yield return null;
            }
        }

        private bool TryReadArenaSeed(out int arenaSeed)
        {
            if (!CanReadMatchStateNetworkedProperties() || !_matchStateController.ArenaSeedInitialized)
            {
                arenaSeed = 0;
                return false;
            }

            arenaSeed = _matchStateController.ArenaSeed;
            return true;
        }

        private bool CanReadMatchStateNetworkedProperties()
        {
            return _matchStateController != null &&
                   _matchStateController.Object != null &&
                   _matchStateController.Object.IsValid;
        }

        // 전장을 만들 수 없을 때 씬의 이탈 처리기를 통해 네트워크를 종료하고 로비로 돌아간다.
        private static void LeaveMatch()
        {
            PvpDisconnectHandler disconnectHandler = FindFirstObjectByType<PvpDisconnectHandler>();
            if (disconnectHandler == null)
            {
                Debug.LogError("[PvpBattleSceneController] PvpDisconnectHandler is missing. Cannot leave the match.");
                return;
            }

            disconnectHandler.LeaveToLobby();
        }

        private void GenerateArenaTerrain(int arenaSeed)
        {
            if (_arenaTerrainPainter == null)
            {
                _arenaTerrainPainter = FindFirstObjectByType<ArenaTerrainPainter>();
            }

            if (_arenaTerrainPainter == null)
            {
                Debug.LogWarning("[PvpBattleSceneController] ArenaTerrainPainter is missing.");
                return;
            }

            _arenaTerrainPainter.GenerateThemeTerrain(arenaSeed);
            Debug.Log($"[PvpBattleSceneController] Arena generated from network seed: {arenaSeed}");
        }

        private void InitializeArena(int arenaSeed)
        {
            if (_arenaBoundaryBuilder == null)
            {
                _arenaBoundaryBuilder = FindFirstObjectByType<ArenaBoundaryBuilder>();
            }

            if (_arenaBoundaryBuilder != null)
            {
                _arenaBoundaryBuilder.BuildWalls();
            }

            if (_randomReflectWallBuilder == null)
            {
                _randomReflectWallBuilder = FindFirstObjectByType<ArenaRandomReflectWallBuilder>();
            }

            if (_randomReflectWallBuilder == null && _arenaBoundaryBuilder != null)
            {
                _randomReflectWallBuilder = _arenaBoundaryBuilder.GetComponent<ArenaRandomReflectWallBuilder>();
                if (_randomReflectWallBuilder == null)
                {
                    _randomReflectWallBuilder = _arenaBoundaryBuilder.gameObject.AddComponent<ArenaRandomReflectWallBuilder>();
                }
            }

            if (_randomReflectWallBuilder != null)
            {
                _randomReflectWallBuilder.ConfigureFromBoundaryBuilder(_arenaBoundaryBuilder);
                _randomReflectWallBuilder.SetGeneratedWallLayerName("PvpWall");
                _randomReflectWallBuilder.BuildRandomWalls(arenaSeed);
            }

            if (_arenaCameraPresetController == null)
            {
                _arenaCameraPresetController = FindFirstObjectByType<ArenaCameraPresetController>();
            }

            if (_arenaCameraPresetController != null)
            {
                _arenaCameraPresetController.ApplyCameraPreset();
            }
        }

        private void ApplyCameraPerspective()
        {
            if (_cameraPerspectiveController == null)
            {
                Debug.LogError("[PvpBattleSceneController] CameraPerspectiveController is missing.");
                return;
            }

            _cameraPerspectiveController.ApplyPerspective(_localSide);
        }
        private void BindInputPerspective()
        {
            if (_inputReceiver == null)
            {
                _inputReceiver = FindFirstObjectByType<PlayerInputReceiver>();
            }

            if (_inputPerspectiveTransformer == null)
            {
                _inputPerspectiveTransformer = FindFirstObjectByType<PvpInputPerspectiveTransformer>();
            }

            if (_inputReceiver == null)
            {
                Debug.LogError("[PvpBattleSceneController] PlayerInputReceiver is missing.");
                return;
            }

            if (_inputPerspectiveTransformer == null)
            {
                Debug.LogError("[PvpBattleSceneController] PvpInputPerspectiveTransformer is missing.");
                return;
            }

            _inputPerspectiveTransformer.SetLocalSide(_localSide);
            _inputReceiver.SetContextTransformer(_inputPerspectiveTransformer);

            Debug.Log($"[PvpBattleSceneController] Input perspective bound for side: {_localSide}");
        }
    }
}
