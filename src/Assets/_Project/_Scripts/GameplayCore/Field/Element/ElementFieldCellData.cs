using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>칸 하나의 지형, 현재 속성, 단계, 남은 시간, 마지막 반응을 담는 값이다.</summary>
    public struct ElementFieldCellData
    {
        public Vector2Int Coord;
        public TerrainElementType TerrainElement;
        public ElementType CurrentElement;
        public int ElementLevel;
        public float RemainingTime;
        public ElementReactionType LastReactionType;

        public bool IsActive => CurrentElement != ElementType.None && RemainingTime > 0f;

        public ElementFieldCellData(Vector2Int coord, TerrainElementType terrainElement)
        {
            Coord = coord;
            TerrainElement = terrainElement;
            CurrentElement = ElementType.None;
            ElementLevel = 1;
            RemainingTime = 0f;
            LastReactionType = ElementReactionType.None;
        }

        /// <summary>지형은 둔 채 속성, 단계, 남은 시간, 반응 기록을 초기화한다.</summary>
        public void Clear()
        {
            CurrentElement = ElementType.None;
            ElementLevel = 1;
            RemainingTime = 0f;
            LastReactionType = ElementReactionType.None;
        }
    }
}
