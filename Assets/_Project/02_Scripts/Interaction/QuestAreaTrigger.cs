using UnityEngine;

/// <summary>
/// 플레이어가 영역에 들어오면 지정한 ReachArea 퀘스트(M3: 강 건너편 도착)를 완료하는 컴포넌트.
/// 퀘스트가 진행 중이 아닐 때 들어오면 아무 일도 일어나지 않음.
/// </summary>
[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class QuestAreaTrigger : MonoBehaviour
{
    [SerializeField] private QuestManager _questManager;

    [Tooltip("영역에 도착하면 완료할 퀘스트. Objective Type이 ReachArea여야 함.")]
    [SerializeField] private QuestData _quest;

    private void Awake()
    {
        if (_questManager == null || _quest == null)
        {
            Debug.LogError($"[{nameof(QuestAreaTrigger)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        if (!GetComponent<Collider>().isTrigger)
            Debug.LogWarning($"[{nameof(QuestAreaTrigger)}] '{name}'의 Collider가 Trigger가 아닙니다.", this);

        // ReachArea가 아니면 TryCompleteByEvent가 항상 false를 반환해 퀘스트가 끝나지 않음.
        if (_quest.ObjectiveType != QuestObjectiveType.ReachArea)
            Debug.LogWarning($"[{nameof(QuestAreaTrigger)}] '{_quest.name}'은(는) ReachArea 퀘스트가 아닙니다.", this);
    }

    private void OnTriggerEnter(Collider other)
    {
        // 충돌 메시지는 꺼진 컴포넌트에도 전달되므로 직접 확인함.
        if (!enabled) return;

        // Player에 태그가 없어서 PlayerInventory가 있는지로 플레이어를 판별함.
        if (!other.TryGetComponent(out PlayerInventory _)) return;

        _questManager.TryCompleteByEvent(_quest);
    }
}
