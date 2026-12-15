using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 채집물 판매대. 홀드하면 판매가가 있는 아이템을 한 번에 모두 팔고 솔방울을 받음.
/// 진행 중인 퀘스트의 목표 아이템은 목표 수량만큼 남겨 둠.
/// </summary>
[DisallowMultipleComponent]
public class SellStand : MonoBehaviour, IInteractable
{
    [Tooltip("값으로 줄 솔방울 아이템.")]
    [SerializeField] private ItemData _pineconeItem;

    [Tooltip("진행 중인 퀘스트의 목표 아이템을 남겨 두기 위해 참조함.")]
    [SerializeField] private QuestManager _questManager;

    [SerializeField] private string _interactionPrompt = "채집물 팔기";

    [Tooltip("판매에 필요한 홀드 시간 (초).")]
    [SerializeField, Min(0.1f)] private float _holdDuration = 1f;

    // 판매할 (아이템, 개수) 목록. 상호작용마다 새로 만들지 않도록 재사용함.
    private readonly List<KeyValuePair<ItemData, int>> _sellList = new List<KeyValuePair<ItemData, int>>();

    /// <summary> 판매했을 때 호출됨. 받은 솔방울 총 개수를 전달함. </summary>
    public event Action<int> Sold;

    public string InteractionPrompt => _interactionPrompt;

    public Vector3 InteractionPosition => transform.position;

    public float HoldDuration => _holdDuration;

    private void Awake()
    {
        // PlayerInteractor는 감지된 Collider와 같은 오브젝트에서 IInteractable을 찾음.
        if (_pineconeItem == null || _questManager == null || !TryGetComponent(out Collider _))
        {
            Debug.LogError($"[{nameof(SellStand)}] '{name}'에 필요한 참조나 Collider가 없습니다.", this);
            enabled = false;
        }
    }

    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;

        if (!interactor.TryGetComponent(out PlayerInventory playerInventory))
        {
            Debug.LogWarning($"[{nameof(SellStand)}] '{interactor.name}'에 PlayerInventory가 없습니다.", this);
            return false;
        }

        if (BuildSellList(playerInventory.Inventory) > 0) return true;

        blockedReason = "팔 수 있는 게 없어.";
        return false;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!interactor.TryGetComponent(out PlayerInventory playerInventory)) return;

        Inventory inventory = playerInventory.Inventory;
        BuildSellList(inventory);

        // 실제로 차감된 아이템 값만 합산함.
        int total = 0;
        foreach (KeyValuePair<ItemData, int> pair in _sellList)
        {
            if (inventory.TryRemove(pair.Key, pair.Value))
                total += pair.Key.SellPrice * pair.Value;
        }

        if (total <= 0) return;

        inventory.Add(_pineconeItem, total);
        Sold?.Invoke(total);
    }

    /// <summary>
    /// 팔 아이템과 개수를 _sellList에 채우고, 받을 솔방울 총합을 반환함.
    /// </summary>
    private int BuildSellList(Inventory inventory)
    {
        _sellList.Clear();

        QuestData quest = _questManager.ActiveQuest;
        int total = 0;

        // Counts를 순회하는 도중 TryRemove를 호출하면 컬렉션 변경 예외가 나므로, 목록에 먼저 담기만 함.
        foreach (KeyValuePair<ItemData, int> pair in inventory.Counts)
        {
            ItemData item = pair.Key;

            // 솔방울을 솔방울로 파는 설정 실수가 무한 수입이 되지 않도록 막음.
            if (item.SellPrice <= 0 || item == _pineconeItem) continue;

            int amount = pair.Value;

            // 퀘스트 보고 때 목표 수량을 한꺼번에 차감하므로 목표 수량 전체를 남김.
            if (quest != null && quest.TargetItem == item)
                amount -= quest.TargetAmount;

            if (amount <= 0) continue;

            _sellList.Add(new KeyValuePair<ItemData, int>(item, amount));
            total += item.SellPrice * amount;
        }

        return total;
    }
}
