using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대화 중인 NPC에게 아이템을 선물하는 컴포넌트.
/// 선물할 수 있는지 확인하고, 아이템 차감, 호감도 반영, 선물 퀘스트 완료, 반응 대사를 처리함.
/// </summary>
[RequireComponent(typeof(PlayerDialogueController))]
[RequireComponent(typeof(PlayerInventory))]
[DisallowMultipleComponent]
public class GiftController : MonoBehaviour
{
    [SerializeField] private AffinitySystem _affinitySystem;
    [SerializeField] private QuestManager _questManager;

    private PlayerDialogueController _dialogueController;
    private Inventory _inventory;

    /// <summary> 선물을 건넸을 때 호출됨. 받은 NPC와 아이템을 전달함. </summary>
    public event Action<NPCData, ItemData> Gifted;

    /// <summary> 지금 대화 중인 NPC가 선물을 받는 NPC인지 여부. </summary>
    public bool IsGiftTarget => 
        enabled && _affinitySystem.IsTarget(_dialogueController.CurrentNpcData);

    /// <summary> 지금 대화 중인 NPC에게 오늘 이미 선물했는지 여부. </summary>
    public bool HasGiftedToday => _affinitySystem.HasGiftedToday(_dialogueController.CurrentNpcData);

    /// <summary> 지금 선물할 수 있는지 여부. NPC의 응답을 기다리는 동안에는 할 수 없음. </summary>
    public bool CanGift =>
        IsGiftTarget && !HasGiftedToday 
        && _dialogueController.State == DialogueState.WaitingForInput;

    private void Awake()
    {
        _dialogueController = GetComponent<PlayerDialogueController>();
        _inventory = GetComponent<PlayerInventory>().Inventory;

        if (_affinitySystem == null || _questManager == null)
        {
            Debug.LogError($"[{nameof(GiftController)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    /// <summary> 보유한 아이템 중 지금 NPC에게 줄 수 있는 것과 개수를 results에 채움. </summary>
    public void GetGiftableItems(List<KeyValuePair<ItemData, int>> results)
    {
        results.Clear();
        if (!CanGift) return;

        foreach (KeyValuePair<ItemData, int> pair in _inventory.Counts)
        {
            if (_dialogueController.CurrentNpcData.GetGiftGrade(pair.Key) != GiftGrade.None)
                results.Add(pair);
        }
    }

    
    /// <summary> 아이템 1개를 선물함. 줄 수 없으면 아무것도 바꾸지 않고 false를 반환함. </summary>
    public bool TryGift(ItemData item)
    {
        if (!CanGift) return false;

        NPCData npc = _dialogueController.CurrentNpcData;
        GiftGrade grade = npc.GetGiftGrade(item);
        if (grade == GiftGrade.None || !_inventory.TryRemove(item, 1)) return false;

        _affinitySystem.ReceiveGift(npc, grade);

        Gifted?.Invoke(npc, item);

        // 진행 중인 선물 퀘스트의 아이템이면 완료하고, 완료 대사를 우선해서 보여줌.
        string line = null;
        QuestData quest = _questManager.ActiveQuest;
        if (quest != null && quest.TargetItem == item
            && _questManager.TryCompleteByEvent(quest))
            line = quest.CompleteLine;

        if (string.IsNullOrWhiteSpace(line))
            line = PlayerDialogueController.GetRandomLine(npc.GetGiftLines(grade));

        _dialogueController.ShowNpcLine(line, NpcEmotion.Joy);
        return true;
    }
}
