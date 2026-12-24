using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>새로 눌린 포인터를 막을지 판단하는 약속을 정한다.</summary>
    public interface IPointerStartBlockPolicy
    {
        /// <summary>눌림 시작 샘플을 차단해야 하면 true를 준다.</summary>
        bool ShouldBlock(
            in PointerSample beganSample);
    }
}
