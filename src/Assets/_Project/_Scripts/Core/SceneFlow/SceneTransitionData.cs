using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shield_Shot.Core.SceneFlow
{
    /// <summary>씬 전환의 출발지, 목적지, 사유와 함께 넘길 값들을 담는다.</summary>
    public sealed class SceneTransitionData
    {
        public SceneType FromScene { get; }
        public SceneType ToScene { get; }
        public SceneTransitionReason Reason { get; }
        public DateTime CreatedAt { get; }

        private readonly Dictionary<string, object> _payloads = new();

        public SceneTransitionData(
    SceneType fromScene,
    SceneType toScene,
    SceneTransitionReason reason)
        {
            FromScene = fromScene;
            ToScene = toScene;
            Reason = reason;
            CreatedAt = DateTime.UtcNow;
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
        /// <summary>해당 키로 저장된 값이 있는지 알려 준다.</summary>
        public bool Has(string key)
        {
            return !string.IsNullOrWhiteSpace(key) && _payloads.ContainsKey(key);
        }
    }
}
