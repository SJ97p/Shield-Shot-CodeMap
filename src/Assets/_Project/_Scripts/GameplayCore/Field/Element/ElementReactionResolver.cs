using UnityEngine;

namespace Shield_Shot.GameplayCore.Field
{
    /// <summary>지형, 현재 속성, 들어온 속성을 조합해 어떤 반응이 일어날지와 그 반응이 확산을 시작하고 퍼질 수 있는지 정한다.</summary>
    public static class ElementReactionResolver
    {
        /// <summary>들어온 속성을 기본 단계와 배율로 반응 계산해 돌려준다.</summary>
        public static ElementReactionResult Resolve(
            TerrainElementType terrain,
            ElementType current,
            ElementType incoming)
        {
            return Resolve(
                terrain,
                current,
                new ElementPaintContext(incoming)
            );
        }

        /// <summary>칸의 지금 값에 속성이 들어올 때의 반응을 돌려준다. 빙결 중인 얼음 지형에 얼음이 들어오면 물을 얼릴 때와 같은 얼리기 반응이다.</summary>
        public static ElementReactionResult Resolve(ElementFieldCellData data, ElementPaintContext paintContext)
        {
            if (paintContext.Element == ElementType.Ice && IsFrozenIce(data))
            {
                return CreateFreeze(paintContext);
            }

            return Resolve(data.TerrainElement, data.CurrentElement, paintContext);
        }

        /// <summary>지형, 현재 속성, 단계에 따른 반응 결과와 지속 및 확산 값을 돌려준다.</summary>
        public static ElementReactionResult Resolve(
            TerrainElementType terrain,
            ElementType current,
            ElementPaintContext paintContext)
        {
            ElementType incoming = paintContext.Element;

            if (incoming == ElementType.None)
            {
                return ElementReactionResult.None;
            }

            // Grass + Fire: fire spreads wider and lasts longer.
            if (terrain == TerrainElementType.Grass && incoming == ElementType.Fire)
            {
                int level = Mathf.Max(1, paintContext.ElementLevel);
                int spreadCellRadius = level >= 5
                    ? 3
                    : level >= 3
                        ? 2
                        : 1;

                float durationMultiplier = (1.2f + level * 0.15f) * paintContext.PowerMultiplier;
                float spreadDelay = Mathf.Max(0.03f, 0.1f - level * 0.01f);
                float spreadDurationMultiplier = Mathf.Min(1.2f, 0.65f + level * 0.05f);

                return new ElementReactionResult(
                    ElementReactionType.SpreadFire,
                    ElementType.Fire,
                    durationMultiplier: durationMultiplier,
                    spreadCellRadius: spreadCellRadius,
                    spreadDelay: spreadDelay,
                    spreadDurationMultiplier: spreadDurationMultiplier
                );
            }

            // Sand + Wind: hot wind burns enemies standing in the cell.
            if (terrain == TerrainElementType.Sand && incoming == ElementType.Wind)
            {
                int level = Mathf.Max(1, paintContext.ElementLevel);
                int spreadCellRadius = level >= 5
                    ? 3
                    : level >= 3
                        ? 2
                        : 1;
                float durationMultiplier = (1f + level * 0.15f) * paintContext.PowerMultiplier;
                float spreadDurationMultiplier = Mathf.Min(1.25f, 0.65f + level * 0.08f);

                return new ElementReactionResult(
                    ElementReactionType.HotWind,
                    ElementType.Wind,
                    durationMultiplier: durationMultiplier,
                    spreadCellRadius: spreadCellRadius,
                    spreadElement: ElementType.Fire,
                    spreadDelay: 0.04f,
                    spreadDurationMultiplier: spreadDurationMultiplier
                );
            }

            // Water + Ice: freeze the water terrain permanently.
            if (terrain == TerrainElementType.Water && incoming == ElementType.Ice)
            {
                return CreateFreeze(paintContext);
            }

            // Current Ice + Fire: melt ice into water.
            if (current == ElementType.Ice && incoming == ElementType.Fire)
            {
                return new ElementReactionResult(
                    ElementReactionType.Melt,
                    ElementType.Water,
                    durationMultiplier: 0.8f
                );
            }

            // Current Fire + Ice: steam burst.
            if (current == ElementType.Fire && incoming == ElementType.Ice)
            {
                return new ElementReactionResult(
                    ElementReactionType.Steam,
                    ElementType.Water,
                    durationMultiplier: 0.6f
                );
            }

            // Poison field + Fire: toxic smoke reaction.
            if (current == ElementType.Poison && incoming == ElementType.Fire)
            {
                return new ElementReactionResult(
                    ElementReactionType.ToxicSmoke,
                    ElementType.Poison,
                    durationMultiplier: 0.8f
                );
            }

            // Default: incoming element overrides or activates the cell.
            return new ElementReactionResult(
                ElementReactionType.Ignite,
                incoming,
                durationMultiplier: 1f
            );
        }

        /// <summary>칠한 뒤의 칸 값을 돌려준다. 같은 속성이면 높은 단계를, 남은 시간은 긴 쪽을 남기고 지형은 바꾸지 않는다.</summary>
        public static ElementFieldCellData ApplyPaint(
            ElementFieldCellData data,
            ElementType resultElement,
            int paintLevel,
            float paintDuration,
            ElementReactionResult reaction)
        {
            data.ElementLevel = data.CurrentElement == resultElement
                ? Mathf.Max(data.ElementLevel, paintLevel)
                : paintLevel;
            data.CurrentElement = resultElement;
            data.RemainingTime = Mathf.Max(
                data.RemainingTime,
                paintDuration * Mathf.Max(0f, reaction.DurationMultiplier));
            data.LastReactionType = reaction.ReactionType;
            return data;
        }

        /// <summary>반응이 확산을 새로 시작할 수 있는지 알려 준다. 확산 반경이 있고, 같은 출발 칸에서 같은 반응의 확산이 퍼지는 중이 아니어야 한다.</summary>
        public static bool CanStartSpread(ElementReactionResult reaction, bool isSameSpreadRunning)
        {
            return reaction.SpreadCellRadius > 0 && !isSameSpreadRunning;
        }

        /// <summary>반응이 그 칸으로 퍼질 수 있는지 알려 준다. 번지는 불은 풀 지형으로만, 열풍은 바람이 없는 칸으로만 퍼진다.</summary>
        public static bool CanSpreadTo(
            ElementReactionType reactionType,
            TerrainElementType targetTerrain,
            ElementType targetElement)
        {
            if (reactionType == ElementReactionType.SpreadFire)
            {
                return targetTerrain == TerrainElementType.Grass;
            }

            if (reactionType == ElementReactionType.HotWind)
            {
                return targetElement != ElementType.Wind;
            }

            return true;
        }

        private static bool IsFrozenIce(ElementFieldCellData data)
        {
            return data.TerrainElement == TerrainElementType.Ice &&
                   data.CurrentElement == ElementType.Ice &&
                   data.LastReactionType == ElementReactionType.Freeze;
        }

        // 물을 얼릴 때와 언 칸을 다시 얼릴 때가 같은 지속 시간을 써야 칸을 도는 순서와 상관없이 결과가 같다.
        private static ElementReactionResult CreateFreeze(ElementPaintContext paintContext)
        {
            int level = Mathf.Max(1, paintContext.ElementLevel);
            float durationMultiplier = (1.2f + level * 0.1f) * paintContext.PowerMultiplier;

            return new ElementReactionResult(
                ElementReactionType.Freeze,
                ElementType.Ice,
                durationMultiplier: durationMultiplier
            );
        }
    }
}
