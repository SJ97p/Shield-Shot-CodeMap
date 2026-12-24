namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>증강 선택의 제한 시간과 여유 시간이 지났는지 틱으로 판정한다.</summary>
    public static class PvpAugmentSelectionLimit
    {
        /// <summary>제한 시간이 끝나는 틱에서 graceSeconds초가 더 지났으면 true를 준다. graceSeconds가 0이면 제한 시간이 지났는지를 뜻한다.</summary>
        public static bool HasPassed(int currentTick, int limitTick, float secondsPerTick, float graceSeconds)
        {
            return currentTick >= limitTick &&
                   (currentTick - limitTick) * secondsPerTick >= graceSeconds;
        }
    }
}
