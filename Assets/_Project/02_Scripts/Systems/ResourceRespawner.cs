using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 새로운 날이 시작되면 채집된 자원(나무, 돌)을 모두 다시 나타나게 하는 컴포넌트.
/// 같은 날 낮잠은 DayStarted를 보내지 않으므로 재생성되지 않음.
/// 저장 및 불러오기를 위해 채집된 자원의 순번을 제공하고 복원함.
/// </summary>
[DisallowMultipleComponent]
public class ResourceRespawner : MonoBehaviour
{
    [SerializeField] private TimeManager _timeManager;

    [Tooltip("재생성할 ResourceNode들의 부모. 이 오브젝트 아래(자식 포함)의 자원을 모두 재생성함.")]
    [SerializeField] private Transform _resourcesRoot;

    private ResourceNode[] _resourceNodes;

    private void Awake()
    {
        if (_timeManager == null || _resourcesRoot == null)
        {
            Debug.LogError($"[{nameof(ResourceRespawner)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 자원은 게임 중에 새로 생기지 않으므로 시작할 때 1번만 모아 둠.
        // 비활성 오브젝트에 붙은 자원도 빠지지 않도록 includeInactive를 true로 넘김.
        _resourceNodes =
            _resourcesRoot.GetComponentsInChildren<ResourceNode>(true);
    }

    private void OnEnable()
    {
        _timeManager.DayStarted += OnDayStarted;
    }

    private void OnDisable()
    {
        if (_timeManager != null)
            _timeManager.DayStarted -= OnDayStarted;
    }

    private void OnDayStarted(int day)
    {
        foreach (ResourceNode node in _resourceNodes)
        {
            // 게임 도중 자원 오브젝트가 파괴되었을 수 있음.
            if (node != null)
                node.Respawn();
        }
    }

    /// <summary>
    /// 채집된 자원의 순번 목록을 반환함. 저장할 때 사용함.
    /// </summary>
    public List<int> GetDepletedIndices()
    {
        var indices = new List<int>();
        if (_resourceNodes == null) return indices;

        for (int i = 0; i < _resourceNodes.Length; i++)
        {
            if (_resourceNodes[i] != null && _resourceNodes[i].IsDepleted)
                indices.Add(i);
        }

        return indices;
    }

    /// <summary>
    /// 저장된 순번의 자원을 채집된 상태로 되돌림. 불러오기 전용.
    /// </summary>
    public void RestoreDepleted(IReadOnlyList<int> indices)
    {
        // shortcut: 씬에서 자원을 추가 및 삭제하면 순번이 밀려 옛 세이브에서 다른 자원이 하루 동안 숨겨질 수 있음.
        // 씬 편집 후에도 정확해야 하면 ResourceNode에 고유 ID를 두는 방식으로 바꿈.
        if (_resourceNodes == null) return;

        foreach (int index in indices)
        {
            if (index < 0 || index >= _resourceNodes.Length)
            {
                Debug.LogWarning($"[{nameof(ResourceRespawner)}] 저장된 자원 순번({index})이 범위를 벗어났습니다.", this);
                continue;
            }

            if (_resourceNodes[index] != null)
                _resourceNodes[index].RestoreDepleted();
        }
    }
}
