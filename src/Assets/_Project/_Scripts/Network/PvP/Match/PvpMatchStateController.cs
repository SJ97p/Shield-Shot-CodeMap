using Fusion;
using Shield_Shot.GameplayCore.Network.Match;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>매치 단계, 점수, 증강 준비, 경기장 시드를 권한 측에서 관리하고 동기화한다.</summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class PvpMatchStateController : NetworkBehaviour
    {
        [Header("Match Rule")]
        [SerializeField] private int _targetScore = 2;

        [Header("Countdown")]
        [SerializeField] private float _countdownSeconds = 3f;

        [Header("Round Flow")]
        [SerializeField] private float _roundEndDelaySeconds = 1.5f;

        [Header("Augment Selection")]
        [Tooltip("증강 선택 단계가 시작된 뒤 고를 수 있는 시간(초). 지나면 고르지 않은 쪽의 카드를 자동으로 고른다.")]
        [SerializeField, Min(0f)] private float _augmentSelectionLimitSeconds = 15f;
        [Tooltip("제한 시간이 지난 뒤 완료 신호를 더 기다리는 시간(초). 지나면 신호 없이 다음 라운드로 넘어간다.")]
        [SerializeField, Min(0f)] private float _augmentSelectionGraceSeconds = 3f;

        [Header("Arena Seed")]
        [SerializeField] private int _defaultArenaSeed = 12345;

        [Networked]
        public PvpMatchState CurrentState { get; private set; }

        [Networked]
        public int BottomScore { get; private set; }

        [Networked]
        public int TopScore { get; private set; }

        [Networked]
        private TickTimer CountdownTimer { get; set; }

        [Networked]
        private TickTimer RoundEndTimer { get; set; }

        [Networked]
        public NetworkBool BottomAugmentReady { get; private set; }

        [Networked]
        public NetworkBool TopAugmentReady { get; private set; }

        [Networked]
        public int ArenaSeed { get; private set; }

        [Networked]
        public NetworkBool ArenaSeedInitialized { get; private set; }

        // 증강 선택 단계에 있는 동안만 돈다. StartAugmentSelection이 켜고 SetState가 단계를 떠날 때 끈다.
        [Networked]
        private TickTimer AugmentLimitTimer { get; set; }

        /// <summary>목표 점수에 닿은 진영이며, 아직 승자가 없으면 없음이다.</summary>
        public PlayerSide WinnerSide => PvpMatchScore.ResolveWinner(BottomScore, TopScore, _targetScore);

        public float CountdownRemaining
        {
            get
            {
                if (Runner == null || !CountdownTimer.IsRunning)
                {
                    return 0f;
                }

                return Mathf.Max(0f, CountdownTimer.RemainingTime(Runner) ?? 0f);
            }
        }

        /// <summary>증강 선택의 제한 시간이 지났는지 알려주며, 증강 선택 단계가 아니면 false다.</summary>
        public bool IsAugmentLimitReached => HasAugmentLimitPassed(0f);

        /// <summary>권한 측에서 점수, 시드, 대기 상태를 초기화하고 증강 준비 표시를 내린다.</summary>
        public override void Spawned()
        {
            if (Object.HasStateAuthority)
            {
                BottomScore = 0;
                TopScore = 0;
                BottomAugmentReady = false;
                TopAugmentReady = false;
                EnsureArenaSeedInitialized();
                SetState(PvpMatchState.WaitingForPlayers);
            }

            Debug.Log($"[PvpMatchStateController] Spawned. StateAuthority: {Object.HasStateAuthority}");
        }

        /// <summary>경기장 시드가 아직 없으면 상태 권한 측에서 한 번 만든다.</summary>
        public void EnsureArenaSeedInitialized()
        {
            if (!Object.HasStateAuthority || ArenaSeedInitialized)
            {
                return;
            }

            int tickSeed = Runner != null ? Runner.Tick.Raw : 0;
            ArenaSeed = _defaultArenaSeed ^ tickSeed ^ System.Environment.TickCount;
            ArenaSeedInitialized = true;

            Debug.Log($"[PvpMatchStateController] Arena seed initialized: {ArenaSeed}");
        }

        /// <summary>타이머가 끝나면 권한 측에서 전투나 증강 선택 단계로 넘기고, 증강 선택이 제한 시간과 여유를 넘기면 완료 신호 없이 다음 라운드로 넘긴다.</summary>
        public override void FixedUpdateNetwork()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (CurrentState == PvpMatchState.Countdown &&
                CountdownTimer.Expired(Runner))
            {
                StartFight();
                return;
            }

            if (CurrentState == PvpMatchState.RoundEnded &&
                RoundEndTimer.Expired(Runner))
            {
                StartAugmentSelection();
                return;
            }

            if (CurrentState == PvpMatchState.AugmentSelection &&
                HasAugmentLimitPassed(_augmentSelectionGraceSeconds))
            {
                Debug.LogWarning($"[PvpMatchStateController] Augment selection timed out. BottomReady: {BottomAugmentReady}, TopReady: {TopAugmentReady}");
                PrepareNextRound();
            }
        }

        /// <summary>매치 종료나 로비 복귀 중이 아니면 권한 측에서 카운트다운을 시작한다.</summary>
        public void StartCountdown()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (CurrentState == PvpMatchState.MatchEnded ||
                CurrentState == PvpMatchState.ReturningToLobby)
            {
                return;
            }

            CountdownTimer = TickTimer.CreateFromSeconds(Runner, _countdownSeconds);
            SetState(PvpMatchState.Countdown);

            Debug.Log($"[PvpMatchStateController] Countdown started: {_countdownSeconds}s");
        }

        /// <summary>권한 측에서 카운트다운을 끄고 전투 상태로 바꾼다.</summary>
        public void StartFight()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            CountdownTimer = TickTimer.None;
            SetState(PvpMatchState.Fighting);

            Debug.Log("[PvpMatchStateController] Fight started.");
        }

        private void StartRoundEndDelay()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            RoundEndTimer = TickTimer.CreateFromSeconds(Runner, _roundEndDelaySeconds);
            SetState(PvpMatchState.RoundEnded);

            Debug.Log($"[PvpMatchStateController] Round end delay started: {_roundEndDelaySeconds}s");
        }

        private void StartAugmentSelection()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }
            BottomAugmentReady = false;
            TopAugmentReady = false;
            RoundEndTimer = TickTimer.None;
            AugmentLimitTimer = TickTimer.CreateFromSeconds(Runner, _augmentSelectionLimitSeconds);
            SetState(PvpMatchState.AugmentSelection);

            Debug.Log($"[PvpMatchStateController] Augment selection started: {_augmentSelectionLimitSeconds}s");
        }

        // 제한 시간이 끝난 뒤 graceSeconds만큼 더 지났는지 본다. 타이머가 꺼져 있으면 지나지 않은 것으로 본다.
        private bool HasAugmentLimitPassed(float graceSeconds)
        {
            if (Runner == null)
            {
                return false;
            }

            int? limitTick = AugmentLimitTimer.TargetTick;

            return limitTick.HasValue &&
                   PvpAugmentSelectionLimit.HasPassed(Runner.Tick.Raw, limitTick.Value, Runner.DeltaTime, graceSeconds);
        }

        /// <summary>권한 측에서만 매치 상태를 바꾸고 변경을 로그로 남기며, 증강 선택 단계를 떠날 때 제한 시간을 끈다.</summary>
        public void SetState(PvpMatchState nextState)
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (CurrentState == nextState)
            {
                return;
            }

            PvpMatchState previousState = CurrentState;
            CurrentState = nextState;

            // 양쪽 완료, 시간 초과, 매치 종료 중 어느 경로로 떠나도 제한 시간이 남지 않게 상태가 바뀌는 한곳에서 끈다.
            if (previousState == PvpMatchState.AugmentSelection)
            {
                AugmentLimitTimer = TickTimer.None;
            }

            Debug.Log($"[PvpMatchStateController] State changed: {previousState} -> {CurrentState}");
        }

        /// <summary>권한 측에서 점수를 올리고 승자가 정해지면 매치를, 아니면 라운드를 끝내며, 진영이 없으면 점수 없이 경고만 남긴다.</summary>
        public void AddScore(PlayerSide scoringSide)
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (CurrentState == PvpMatchState.MatchEnded ||
                CurrentState == PvpMatchState.ReturningToLobby)
            {
                return;
            }

            if (scoringSide == PlayerSide.Bottom)
            {
                BottomScore++;
                Debug.Log($"[PvpMatchStateController] Bottom scored. Score: {BottomScore}/{_targetScore}");
            }
            else if (scoringSide == PlayerSide.Top)
            {
                TopScore++;
                Debug.Log($"[PvpMatchStateController] Top scored. Score: {TopScore}/{_targetScore}");
            }
            else
            {
                Debug.LogWarning($"[PvpMatchStateController] Score ignored. Unknown side: {scoringSide}");
                return;
            }

            if (WinnerSide != PlayerSide.None)
            {
                SetState(PvpMatchState.MatchEnded);
                return;
            }

            StartRoundEndDelay();
        }

        /// <summary>증강 선택 완료를 권한 측에 알리며, 양쪽이 끝나면 다음 라운드가 시작된다.</summary>
        public void NotifyLocalAugmentSelectionCompleted(PlayerSide playerSide)
        {
            if (CurrentState != PvpMatchState.AugmentSelection)
            {
                Debug.LogWarning($"[PvpMatchStateController] Ignore augment ready. CurrentState: {CurrentState}");
                return;
            }

            if (Object.HasStateAuthority)
            {
                SetAugmentReady(playerSide);
                return;
            }

            RPC_SetAugmentReady(playerSide);
        }

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        private void RPC_SetAugmentReady(PlayerSide playerSide)
        {
            SetAugmentReady(playerSide);
        }

        private void SetAugmentReady(PlayerSide playerSide)
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            if (CurrentState != PvpMatchState.AugmentSelection)
            {
                return;
            }

            if (playerSide == PlayerSide.Bottom)
            {
                BottomAugmentReady = true;
                Debug.Log("[PvpMatchStateController] Bottom augment ready.");
            }
            else if (playerSide == PlayerSide.Top)
            {
                TopAugmentReady = true;
                Debug.Log("[PvpMatchStateController] Top augment ready.");
            }
            else
            {
                Debug.LogWarning($"[PvpMatchStateController] Augment ready ignored. Unknown side: {playerSide}");
                return;
            }

            if (BottomAugmentReady && TopAugmentReady)
            {
                PrepareNextRound();
            }
        }

        private void PrepareNextRound()
        {
            if (!Object.HasStateAuthority)
            {
                return;
            }

            BottomAugmentReady = false;
            TopAugmentReady = false;

            // 체력은 각 캐릭터가 카운트다운 진입을 보고 스스로 되돌린다.
            StartCountdown();

            Debug.Log("[PvpMatchStateController] Next round prepared.");
        }
    }
}
