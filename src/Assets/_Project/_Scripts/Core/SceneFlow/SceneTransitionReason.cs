namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>씬 전환이 일어난 이유의 종류를 정의한다.</summary>
    public enum SceneTransitionReason
    {
        None,
        IntroToTitle,
        TitleToLobby,
        QuickMatchFound,
        LobbyToInGame,
        BattleFinished,
        ReturnToLobby,
        Retry
    }
}
