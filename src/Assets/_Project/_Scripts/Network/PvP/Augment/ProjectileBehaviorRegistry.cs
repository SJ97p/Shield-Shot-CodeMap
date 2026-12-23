using System.Collections.Generic;
using Shield_Shot.GameplayCore.Weapon.Projectile;
using UnityEngine;

namespace Shield_Shot.GameplayCore.Network.Pvp
{
    /// <summary>네트워크 코드로 투사체 행동 에셋을 찾아주는 목록을 관리한다.</summary>
    public sealed class ProjectileBehaviorRegistry : MonoBehaviour
    {
        [Header("Projectile Behaviors")]
        [SerializeField] private List<ProjectileBehaviorSO> _behaviors = new();

        private readonly Dictionary<int, ProjectileBehaviorSO> _behaviorByCode = new();

        private void Awake()
        {
            BuildRegistry();
        }

        /// <summary>네트워크 코드에 해당하는 행동 에셋을 주고, 없으면 false를 준다.</summary>
        public bool TryGet(int behaviorCode, out ProjectileBehaviorSO behaviorSO)
        {
            return _behaviorByCode.TryGetValue(behaviorCode, out behaviorSO);
        }

        private void BuildRegistry()
        {
            _behaviorByCode.Clear();

            for (int i = 0; i < _behaviors.Count; i++)
            {
                ProjectileBehaviorSO behaviorSO = _behaviors[i];
                if (behaviorSO == null)
                {
                    continue;
                }

                int code = behaviorSO.NetworkCode;
                if (code == 0)
                {
                    Debug.LogWarning($"[ProjectileBehaviorRegistry] Behavior has invalid network code 0: {behaviorSO.name}");
                    continue;
                }

                if (_behaviorByCode.ContainsKey(code))
                {
                    Debug.LogError($"[ProjectileBehaviorRegistry] Duplicate behavior code {code}: {behaviorSO.name}");
                    continue;
                }

                _behaviorByCode.Add(code, behaviorSO);
            }

            Debug.Log($"[ProjectileBehaviorRegistry] Registered {_behaviorByCode.Count} projectile behaviors.");
        }
    }
}
