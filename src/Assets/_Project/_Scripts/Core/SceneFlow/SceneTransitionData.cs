using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>씬 전환의 목적지와 함께 넘길 값들을 담는다.</summary>
    public sealed class SceneTransitionData
    {
        public SceneType ToScene { get; }

        private readonly Dictionary<string, object> _payloads = new();

        /// <summary>목적지 씬만 정한 빈 전환 데이터를 만든다.</summary>
        public SceneTransitionData(SceneType toScene)
        {
            ToScene = toScene;
        }

        /// <summary>출발지와 사유를 함께 넘기던 호출부가 쓰는 생성자이며, 목적지만 보관한다.</summary>
        public SceneTransitionData(
    SceneType fromScene,
    SceneType toScene,
    SceneTransitionReason reason)
            : this(toScene)
        {
        }
        /// <summary>키에 값을 저장하거나 덮어쓰며, 키가 비어 있으면 무시한다.</summary>
        public void Set<T>(string key, T value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            _payloads[key] = value;
        }

        /// <summary>키의 값이 요청한 타입이면 돌려주고, 없거나 타입이 다르면 false를 준다.</summary>
        public bool TryGet<T>(string key, out T value)
        {
            value = default;

            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            if (!_payloads.TryGetValue(key, out object rawValue))
            {
                return false;
            }

            if (rawValue is not T typedValue)
            {
                return false;
            }

            value = typedValue;
            return true;
        }
    }
}
