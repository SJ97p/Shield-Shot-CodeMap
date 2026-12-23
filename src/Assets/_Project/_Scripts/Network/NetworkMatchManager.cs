using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using Shield_Shot.GameplayCore.Network.Match;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shield_Shot.GameplayCore.Network
{
    /// <summary>Fusion 세션으로 1대1 빠른 매칭을 시작하고 끝내며 매치 정보와 진행 상태를 관리한다.</summary>
    public sealed class NetworkMatchManager : PersistentSingleton<NetworkMatchManager>, INetworkRunnerCallbacks
    {
        private const int MaxPvpPlayers = 2;

        [Header("Network Core Prefab")]
        [SerializeField] private NetworkRunner _runnerPrefab;

        [Header("Quick Match")]
        [SerializeField] private string _gameSceneName = "90_TestSJ";

        private NetworkRunner _currentRunner;
        private bool _isStarting;
        private bool _isMatched;
        private bool _isLoadingGameScene;
        private bool _isQuitting;

        public event Action MatchmakingStarted;
        public event Action<MatchContext> QuickMatchSucceeded;
        public event Action<string> QuickMatchFailed;
        public event Action QuickMatchCanceled;
        public event Action MatchEnded;

        public NetworkRunner CurrentRunner => _currentRunner;
        public MatchContext CurrentMatchContext { get; private set; }
        public bool IsStarting => _isStarting;
        public bool IsMatched => _isMatched;
        public bool IsInMatch => _currentRunner != null && _currentRunner.IsRunning;

        /// <summary>현재 매치 정보를 주며, 없으면 두 명이 접속한 경우에만 새로 만들어 저장한다.</summary>
        public bool TryEnsureCurrentMatchContext(out MatchContext matchContext)
        {
            if (CurrentMatchContext != null)
            {
                matchContext = CurrentMatchContext;
                return true;
            }

            if (_currentRunner == null || LocalMatchContextBuilder.CountPlayers(_currentRunner) < MaxPvpPlayers)
            {
                matchContext = null;
                return false;
            }

            CurrentMatchContext = LocalMatchContextBuilder.Build(_currentRunner, _gameSceneName);
            MatchContextStore.Set(CurrentMatchContext);

            matchContext = CurrentMatchContext;
            return true;
        }

        /// <summary>네트워크 종료를 시작하고 끝나기를 기다리지 않는다.</summary>
        public void ShutdownNetwork()
        {
            _ = ShutdownNetworkAsync();
        }

        /// <summary>콜백을 해제하고 러너를 종료한 뒤 매치 정보를 비우며, 완료를 기다릴 수 있다.</summary>
        public async Task ShutdownNetworkAsync()
        {
            if (_currentRunner == null)
            {
                CleanupRunnerReferenceOnly();
                return;
            }

            NetworkRunner runner = _currentRunner;
            _currentRunner = null;

            runner.RemoveCallbacks(this);
            await runner.Shutdown();

            CleanupRunnerReferenceOnly();
        }

        /// <summary>러너를 만들어 2인 빠른 매칭에 접속하고, 실패하면 실패 이벤트를 알린다.</summary>
        public async void StartQuickMatch()
        {
            if (!CanStartQuickMatch())
            {
                return;
            }

            _isStarting = true;
            _isMatched = false;
            _isLoadingGameScene = false;

            MatchmakingStarted?.Invoke();

            CreateQuickMatchRunner();
            await StartQuickMatchSessionAsync();
        }

        /// <summary>진행 중인 러너를 종료하고 매칭 취소 이벤트를 알린다.</summary>
        public async void CancelQuickMatch()
        {
            if (_currentRunner == null)
            {
                NotifyQuickMatchCanceled();
                return;
            }

            NetworkRunner runner = _currentRunner;
            CleanupRunnerReferenceOnly();

            await runner.Shutdown();

            NotifyQuickMatchCanceled();
        }

        /// <summary>러너를 종료하고 매치 종료 이벤트를 알리며, 러너가 없으면 아무것도 하지 않는다.</summary>
        public async void LeaveMatch()
        {
            if (_currentRunner == null)
            {
                return;
            }

            NetworkRunner runner = _currentRunner;
            CleanupRunnerReferenceOnly();

            await runner.Shutdown();

            MatchEnded?.Invoke();
        }

        /// <summary>두 명이 모이면 매치 정보를 저장해 성공을 알리고, 서버는 대전 씬을 불러온다.</summary>
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[NetworkMatchManager] Player joined: {player}");

            if (_isMatched)
            {
                return;
            }

            int playerCount = LocalMatchContextBuilder.CountPlayers(runner);
            Debug.Log($"[NetworkMatchManager] Waiting players: {playerCount}/{MaxPvpPlayers}");

            if (playerCount < MaxPvpPlayers)
            {
                return;
            }

            MatchContext matchContext = LocalMatchContextBuilder.Build(runner, _gameSceneName);

            CurrentMatchContext = matchContext;
            MatchContextStore.Set(matchContext);

            _isMatched = true;
            QuickMatchSucceeded?.Invoke(matchContext);

            if (runner.IsServer)
            {
                LoadPvpScene(runner);
            }
        }

        /// <summary>매칭이 성사된 상태에서 누가 나가면 매치 종료를 알린다.</summary>
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[NetworkMatchManager] Player left: {player}");

            if (_isMatched)
            {
                _isMatched = false;
                MatchEnded?.Invoke();
            }
        }

        /// <summary>현재 러너가 종료되면 러너 참조와 매치 정보를 비운다.</summary>
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            Debug.Log($"[NetworkMatchManager] Runner shutdown: {shutdownReason}");

            if (runner == _currentRunner)
            {
                CleanupRunnerReferenceOnly();
            }
        }

        /// <summary>서버 접속 사실을 로그로 남긴다.</summary>
        public void OnConnectedToServer(NetworkRunner runner)
        {
            Debug.Log("[NetworkMatchManager] Connected to server.");
        }

        /// <summary>서버 연결이 끊기면 매치 정보를 비우고 매칭 실패를 알린다.</summary>
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            Debug.LogWarning($"[NetworkMatchManager] Disconnected from server: {reason}");

            CleanupRunnerReferenceOnly();
            NotifyQuickMatchFailed($"Disconnected from server: {reason}");
        }

        /// <summary>접속에 실패하면 러너를 제거하고 매칭 실패를 알린다.</summary>
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            Debug.LogError($"[NetworkMatchManager] Connection failed: {reason}");

            CleanupRunner();
            NotifyQuickMatchFailed($"Connection failed: {reason}");
        }

        /// <summary>씬 로드 시작을 로그로 남긴다.</summary>
        public void OnSceneLoadStart(NetworkRunner runner)
        {
            Debug.Log("[NetworkMatchManager] PvP scene load started.");
        }

        /// <summary>씬 로드가 끝나면 로드 중 표시를 해제한다.</summary>
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            Debug.Log("[NetworkMatchManager] PvP scene load done.");
            _isLoadingGameScene = false;
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
        }

        /// <summary>Fusion 콜백이며 아무 처리도 하지 않는다.</summary>
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
        {
        }

        private void OnApplicationQuit()
        {
            _isQuitting = true;
            ShutdownNetwork();
        }

        protected override void OnDestroy()
        {
            if (_isQuitting)
            {
                ShutdownNetwork();
            }

            base.OnDestroy();
        }

        private bool CanStartQuickMatch()
        {
            if (_isStarting)
            {
                Debug.Log("[NetworkMatchManager] Quick match is already starting.");
                return false;
            }

            if (IsInMatch)
            {
                Debug.Log("[NetworkMatchManager] Runner is already in a match.");
                return false;
            }

            if (_runnerPrefab == null)
            {
                NotifyQuickMatchFailed("NetworkRunner prefab is not assigned.");
                return false;
            }

            if (BuildSceneFinder.FindIndex(_gameSceneName) < 0)
            {
                NotifyQuickMatchFailed($"Game scene '{_gameSceneName}' is not in Build Settings.");
                return false;
            }

            return true;
        }

        private void CreateQuickMatchRunner()
        {
            _currentRunner = Instantiate(_runnerPrefab);
            _currentRunner.name = "NetworkRunner_QuickMatch";
            _currentRunner.ProvideInput = true;
            _currentRunner.AddCallbacks(this);
            DontDestroyOnLoad(_currentRunner.gameObject);
        }

        private async Task StartQuickMatchSessionAsync()
        {
            EnsureRunnerComponents(
                _currentRunner,
                out INetworkSceneManager sceneManager,
                out INetworkObjectProvider objectProvider);

            Debug.Log("[NetworkMatchManager] Starting quick match session.");

            StartGameResult result = await _currentRunner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.AutoHostOrClient,
                PlayerCount = MaxPvpPlayers,
                SceneManager = sceneManager,
                ObjectProvider = objectProvider,
                MatchmakingMode = Fusion.Photon.Realtime.MatchmakingMode.FillRoom,
                IsOpen = true,
                IsVisible = true
            });

            _isStarting = false;

            if (!result.Ok)
            {
                string errorMessage = $"Quick match failed. Reason: {result.ShutdownReason}, Message: {result.ErrorMessage}";
                Debug.LogError($"[NetworkMatchManager] {errorMessage}");

                CleanupRunner();
                NotifyQuickMatchFailed(errorMessage);
                return;
            }

            Debug.Log("[NetworkMatchManager] Quick match session started. Waiting for opponent.");
        }

        private void LoadPvpScene(NetworkRunner runner)
        {
            if (_isLoadingGameScene)
            {
                return;
            }

            int buildIndex = BuildSceneFinder.FindIndex(_gameSceneName);
            if (buildIndex < 0)
            {
                NotifyQuickMatchFailed($"Game scene '{_gameSceneName}' is not in Build Settings.");
                return;
            }

            _isLoadingGameScene = true;

            SceneRef sceneRef = SceneRef.FromIndex(buildIndex);

            Debug.Log($"[NetworkMatchManager] Loading PvP scene: {_gameSceneName}");

            runner.LoadScene(
                sceneRef,
                LoadSceneMode.Single,
                LocalPhysicsMode.None,
                setActiveOnLoad: true);
        }

        private static void EnsureRunnerComponents(
            NetworkRunner runner,
            out INetworkSceneManager sceneManager,
            out INetworkObjectProvider objectProvider)
        {
            sceneManager = runner.GetComponent<INetworkSceneManager>();
            if (sceneManager == null)
            {
                sceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
            }

            objectProvider = runner.GetComponent<INetworkObjectProvider>();
            if (objectProvider == null)
            {
                objectProvider = runner.gameObject.AddComponent<NetworkObjectProviderDefault>();
            }
        }

        private void NotifyQuickMatchFailed(string message)
        {
            _isStarting = false;
            _isMatched = false;
            _isLoadingGameScene = false;

            QuickMatchFailed?.Invoke(message);
        }

        private void NotifyQuickMatchCanceled()
        {
            _isStarting = false;
            _isMatched = false;
            _isLoadingGameScene = false;

            QuickMatchCanceled?.Invoke();
        }

        private void CleanupRunner()
        {
            if (_currentRunner != null)
            {
                _currentRunner.RemoveCallbacks(this);
                Destroy(_currentRunner.gameObject);
            }

            CleanupRunnerReferenceOnly();
        }

        private void CleanupRunnerReferenceOnly()
        {
            _currentRunner = null;
            CurrentMatchContext = null;
            MatchContextStore.Clear();
            _isStarting = false;
            _isMatched = false;
            _isLoadingGameScene = false;
        }

    }
}
