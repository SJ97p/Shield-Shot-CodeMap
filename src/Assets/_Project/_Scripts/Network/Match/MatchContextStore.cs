namespace Shield_Shot.GameplayCore.Network.Match
{
    /// <summary>현재 매치 정보를 씬이 바뀌어도 꺼내 쓸 수 있게 정적으로 보관한다.</summary>
    public static class MatchContextStore
    {
        public static MatchContext Current { get; private set; }

        /// <summary>전달한 매치 정보를 현재 값으로 저장한다.</summary>
        public static void Set(MatchContext matchContext)
        {
            Current = matchContext;
        }

        /// <summary>저장된 매치 정보를 주고, 비어 있으면 false를 준다.</summary>
        public static bool TryGet(out MatchContext matchContext)
        {
            matchContext = Current;
            return matchContext != null;
        }

        /// <summary>저장한 매치 정보를 비운다.</summary>
        public static void Clear()
        {
            Current = null;
        }
    }
}
