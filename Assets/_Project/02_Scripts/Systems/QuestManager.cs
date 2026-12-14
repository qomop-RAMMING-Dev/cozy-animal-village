using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 퀘스트 진행을 관리하는 컴포넌트.
/// 퀘스트는 목록 순서대로 하나씩 진행하며, 완료하면 다음 퀘스트가 자동으로 시작됨.
/// 완료 판정, 아이템 차감, 솔방울 지급을 담당하고, 결과는 이벤트로 알림.
/// </summary>
[DisallowMultipleComponent]
public class QuestManager : MonoBehaviour
{
    [Tooltip("진행 순서대로 넣은 퀘스트 목록 (T1 -> M3).")]
    [SerializeField] private QuestData[] _quests = Array.Empty<QuestData>();

    [Tooltip("목표 아이템을 확인 및 차감하고 보수를 지급할 인벤토리.")]
    [SerializeField] private PlayerInventory _playerInventory;

    [Tooltip("보수로 지급할 솔방울 아이템.")]
    [SerializeField] private ItemData _pineconeItem;

    // 진행 중인 퀘스트의 순번. 이보다 앞의 퀘스트는 모두 완료된 것임.
    // _quests.Length와 같으면 모든 퀘스트를 완료한 상태.
    private int _activeIndex;

    /// <summary> 퀘스트를 완료했을 때 호출됨. 호감도, 사건 기억 등이 구독함. </summary>
    public event Action<QuestData> QuestCompleted;

    /// <summary> 진행 중인 퀘스트가 바뀌었을 때 호출됨. 모두 완료했으면 null을 전달함. </summary>
    public event Action<QuestData> ActiveQuestChanged;

    /// <summary> 진행 중인 퀘스트의 목표 아이템 개수가 바뀌었을 때 호출됨. </summary>
    public event Action<QuestData> ProgressChanged;

    /// <summary> 진행 중인 퀘스트. 모두 완료했으면 null. </summary>
    public QuestData ActiveQuest => _activeIndex < _quests.Length ? _quests[_activeIndex] : null;

    /// <summary> 진행 순서대로 놓인 전체 퀘스트 목록 (읽기 전용). </summary>
    public IReadOnlyList<QuestData> Quests => _quests;

    private Inventory Inventory => _playerInventory.Inventory;

    private void Awake()
    {
        if (_playerInventory == null || _pineconeItem == null)
        {
            Debug.LogError($"[{nameof(QuestManager)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        ValidateQuests();
    }

    private void OnEnable()
    {
        Inventory.ItemCountChanged += OnItemCountChanged;
    }

    private void OnDisable()
    {
        if (_playerInventory != null)
            Inventory.ItemCountChanged -= OnItemCountChanged;
    }

    /// <summary> 퀘스트를 완료했는지 여부. 목록에 없는 퀘스트는 false. </summary>
    public bool IsCompleted(QuestData quest)
    {
        int index = Array.IndexOf(_quests, quest);
        return index >= 0 && index < _activeIndex;
    }

    /// <summary>
    /// 진행 중인 퀘스트의 현재 목표 개수(DeliverItem이 아니면 0).
    /// 목표 수량을 넘게 가지고 있어도 목표 수량까지만 반환함.
    /// </summary>
    public int GetProgress()
    {
        QuestData quest = ActiveQuest;
        if (quest == null || quest.ObjectiveType != QuestObjectiveType.DeliverItem) return 0;

        return Mathf.Min(Inventory.GetCount(quest.TargetItem), quest.TargetAmount);
    }

    /// <summary>
    /// 퀘스트를 준 NPC에게 말을 걸었을 때 호출함.
    /// 진행 중인 퀘스트가 Talk이거나 목표 아이템을 다 모은 DeliverItem이면 완료하고 true를 반환함.
    /// </summary>
    public bool TryTurnIn(out QuestData completedQuest)
    {
        completedQuest = null;
        QuestData quest = ActiveQuest;
        if (quest == null) return false;

        switch (quest.ObjectiveType)
        {
            case QuestObjectiveType.Talk:
                break;
            case QuestObjectiveType.DeliverItem:
                // 개수가 부족하면 TryRemove가 아무 것도 바꾸지 않고 false를 반환함.
                if (!Inventory.TryRemove(quest.TargetItem, quest.TargetAmount)) return false;
                break;
            // Gift와 ReachArea는 말을 걸어서는 완료되지 않음.
            default:
                return false;
        }

        CompleteActiveQuest();
        completedQuest = quest;
        return true;
    }

    /// <summary>
    /// 선물, 지역 도달 같은 게임 이벤트로 퀘스트를 완료함.
    /// 지정한 퀘스트가 진행 중이고 종류가 Gift 또는 ReachArea일 때만 완료하고 true를 반환함.
    /// </summary>
    public bool TryCompleteByEvent(QuestData quest)
    {
        if (quest == null || quest != ActiveQuest) return false;

        if (quest.ObjectiveType != QuestObjectiveType.Gift
            && quest.ObjectiveType != QuestObjectiveType.ReachArea) 
            return false;

        CompleteActiveQuest();
        return true;
    }

    /// <summary> 저장용. 완료한 퀘스트의 ID 목록. </summary>
    public List<string> GetCompletedQuestIds()
    {
        var ids = new List<string>(_activeIndex);
        for (int i = 0; i < _activeIndex; i++)
            ids.Add(_quests[i].QuestId);
        return ids;
    }

    /// <summary>
    /// 불러오기 전용.
    /// 저장된 완료 목록으로 진행 상태를 맞춤 (보상은 다시 지급하지 않음).
    /// 순서대로 진행하므로, 목록 앞에서부터 완료된 퀘스트가 이어지는 곳까지를 완료로 봄.
    /// </summary>
    public void Restore(IReadOnlyCollection<string> completedIds)
    {
        var completed = new HashSet<string>(completedIds ?? Array.Empty<string>());

        _activeIndex = 0;
        while (_activeIndex < _quests.Length 
            && completed.Contains(_quests[_activeIndex].QuestId))
            _activeIndex++;

        // 완료 연출은 없이, 다리/상자/HUD가 불러온 상태를 반영하게 함.
        ActiveQuestChanged?.Invoke(ActiveQuest);
    }

    private void CompleteActiveQuest()
    {
        QuestData quest = ActiveQuest;

        if (quest.RewardPinecones > 0)
            Inventory.Add(_pineconeItem, quest.RewardPinecones);

        _activeIndex++;

        QuestCompleted?.Invoke(quest);
        ActiveQuestChanged?.Invoke(ActiveQuest);
    }

    private void OnItemCountChanged(ItemData item, int newCount)
    {
        QuestData quest = ActiveQuest;
        if (quest == null || quest.ObjectiveType != QuestObjectiveType.DeliverItem) return;
        if (item != quest.TargetItem) return;

        ProgressChanged?.Invoke(quest);
    }

    private void ValidateQuests()
    {
        var ids = new HashSet<string>();
        foreach (QuestData quest in _quests)
        {
            if (quest == null)
            {
                Debug.LogError($"[{nameof(QuestManager)}] 퀘스트 목록에 빈 칸이 있습니다.", this);
                enabled = false;
                return;
            }

            if (!ids.Add(quest.QuestId))
                Debug.LogWarning($"[{nameof(QuestManager)}] Quest Id가 중복됩니다: '{quest.QuestId}'", quest);
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 테스트용: Inspector의 컴포넌트 메뉴(:)와 DebugPanel에서 실행함.
    [ContextMenu("Debug/현재 퀘스트 완료")]
    public void DebugCompleteActiveQuest()
    {
        if (ActiveQuest != null)
            CompleteActiveQuest();
    }
#endif
}
