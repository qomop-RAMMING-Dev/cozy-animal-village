using UnityEngine;

/// <summary>
/// NPC의 정체성 (설정 데이터)을 보유하고 다른 NPC 컴포넌트에 제공하는 컴포넌트.
/// 이동, 상호작용, 대화 등 NPC 관련 컴포넌트는 이 컴포넌트를 통해 NPCData에 접근함.
/// </summary>
[DisallowMultipleComponent]
public class NPC : MonoBehaviour
{
    [SerializeField] private NPCData _data;

    /// <summary> 이 NPC의 설정 데이터. 할당되지 않았으면 null. </summary>
    public NPCData Data => _data;

    private void Awake()
    {
        if (_data == null)
            Debug.LogError($"[{nameof(NPC)}] '{name}'에 NPCData가 할당되지 않았습니다.", this);
    }
}
