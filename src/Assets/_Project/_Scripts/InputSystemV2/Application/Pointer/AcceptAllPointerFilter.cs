using Shield_Shot.InputSystemV2.Domain;

namespace Shield_Shot.InputSystemV2.Application
{
    /// <summary>모든 포인터 샘플을 거르지 않고 통과시키는 필터이다.</summary>
    public sealed class AcceptAllPointerFilter : IPointerFilter
    {
        /// <summary>샘플 내용과 상관없이 항상 true를 돌려준다.</summary>
        public bool Accept(in PointerSample sample)
        {
            return true;
        }
    }
}