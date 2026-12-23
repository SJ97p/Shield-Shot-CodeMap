using UnityEngine;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>게임에서 구분하는 씬의 종류를 정의한다.</summary>
    public enum SceneType
    {
        None,
        Intro,
        Title,
        Lobby,
        InGame,
        PvpBattle,
        Result,
        Loading
    }
}
