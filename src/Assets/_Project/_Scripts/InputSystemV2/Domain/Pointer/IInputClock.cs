namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>입력 처리에 쓰는 현재 시각을 제공하는 약속을 정한다.</summary>
    public interface IInputClock
    {
        double Now { get; }
    }
}
