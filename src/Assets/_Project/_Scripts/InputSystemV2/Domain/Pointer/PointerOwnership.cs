namespace Shield_Shot.InputSystemV2.Domain
{
    /// <summary>먼저 잡은 포인터 하나만 주인으로 두고, 놓을 때까지 다른 포인터를 받지 않는다.</summary>
    public sealed class PointerOwnership
    {
        private PointerKey owner;

        /// <summary>주인 포인터가 있으면 true다.</summary>
        public bool HasOwner { get; private set; }

        /// <summary>주인이 없을 때만 포인터를 주인으로 삼고 true를 준다.</summary>
        public bool TryAcquire(
            PointerKey pointer)
        {
            if (HasOwner)
            {
                return false;
            }

            owner = pointer;
            HasOwner = true;

            return true;
        }

        /// <summary>포인터가 지금 주인이면 true를 준다.</summary>
        public bool IsOwner(
            PointerKey pointer)
        {
            return HasOwner &&
                   owner == pointer;
        }

        /// <summary>주인을 비워 다음 포인터가 잡을 수 있게 한다.</summary>
        public void Release()
        {
            owner = default;
            HasOwner = false;
        }
    }
}
