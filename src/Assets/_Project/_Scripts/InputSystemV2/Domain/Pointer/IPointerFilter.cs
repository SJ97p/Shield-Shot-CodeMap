using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>포인터 샘플을 통과시킬지 판단하는 약속을 정한다.</summary>
    public interface IPointerFilter
    {
        /// <summary>샘플을 다음 단계로 넘겨도 되면 true를 준다.</summary>
        bool Accept(in PointerSample sample);
    }
}
