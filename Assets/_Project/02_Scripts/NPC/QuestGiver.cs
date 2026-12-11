using UnityEngine;

/// <summary>
/// 퀘스트를 주고 보고받는 NPC(백당근)에 붙이는 컴포넌트.
/// 말을 걸 때 진행 중인 퀘스트의 보고를 시도하고, 완료했으면 완료 대사를 돌려줌.
/// </summary>
[RequireComponent(typeof(NPC))]
[DisallowMultipleComponent]
public class QuestGiver : MonoBehaviour
{
    [SerializeField] private QuestManager _questManager;

    private void Awake()
    {
        if (_questManager == null)
        {
            Debug.LogError($"[{nameof(QuestGiver)}] QuestManager가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    /// <summary>
    /// 퀘스트 보고를 시도함 (완료했으면 true와 함께 완료 대사를 돌려줌).
    /// 완료 대사가 비어 있으면 line은 빈 값이며, 이때는 평소 인사말을 사용함.
    /// </summary>
    public bool TryTurnIn(out string line)
    {
        line = null;
        if (!isActiveAndEnabled) return false;

        if (!_questManager.TryTurnIn(out QuestData completedQuest)) return false;

        line = completedQuest.CompleteLine;
        return true;
    }
}
