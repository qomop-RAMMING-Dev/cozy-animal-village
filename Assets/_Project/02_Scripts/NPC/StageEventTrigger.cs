using UnityEngine;

/// <summary>
/// 호감도 단계 상승 이벤트가 있는 NPC(백당근)에 붙이는 컴포넌트.
/// 말을 걸 때 아직 보지 않은 단계 이벤트가 있으면 고정 대사를 돌려줌.
/// </summary>
[RequireComponent(typeof(NPC))]
[DisallowMultipleComponent]
public class StageEventTrigger : MonoBehaviour
{
    [SerializeField] private AffinitySystem _affinitySystem;

    private NPC _npc;

    private void Awake()
    {
        _npc = GetComponent<NPC>();

        if (_affinitySystem == null)
        {
            Debug.LogError($"[{nameof(StageEventTrigger)}] AffinitySystem이 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    /// <summary> 보여줄 단계 이벤트가 있으면 true와 함께 고정 대사를 돌려줌. </summary>
    public bool TryPlay(out string line)
    {
        line = null;
        if (!isActiveAndEnabled) return false;

        if (!_affinitySystem.TryTakeStageEvent(_npc.Data, out NpcStory story)) return false;

        line = story.UnlockLine;
        return true;
    }
}
