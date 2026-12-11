using UnityEngine;

/// <summary>
/// 무인 판매대. 홀드하면 솔방울을 내고 아이템 1개를 삼.
/// 솔방울이 부족하면 이유를 안내하고 구매를 막음.
/// </summary>
[DisallowMultipleComponent]
public class ShopStand : MonoBehaviour, IInteractable
{
    [Header("Goods")]
    [Tooltip("판매할 아이템.")]
    [SerializeField] private ItemData _item;

    [Tooltip("값으로 받을 솔방울 아이템.")]
    [SerializeField] private ItemData _pineconeItem;

    [Tooltip("1개당 가격 (솔방울 개수).")]
    [SerializeField, Min(1)] private int _price = 20;

    [Header("Interaction")]
    [Tooltip("구매에 필요한 홀드 시간 (초).")]
    [SerializeField, Min(0.1f)] private float _holdDuration = 1f;

    public string InteractionPrompt { get; private set; }

    public Vector3 InteractionPosition => transform.position;

    public float HoldDuration => _holdDuration;

    private void Awake()
    {
        // PlayerInteractor는 감지된 Collider와 같은 오브젝트에서 IInteractable을 찾음.
        if (_item == null || _pineconeItem == null || !TryGetComponent(out Collider _))
        {
            Debug.LogError($"[{nameof(ShopStand)}] '{name}'에 필요한 참조나 Collider가 없습니다.", this);
            enabled = false;
            return;
        }

        InteractionPrompt = $"{_item.DisplayName} 사기 (솔방울 {_price}개)";
    }

    public bool CanInteract(PlayerInteractor interactor, out string blockedReason)
    {
        blockedReason = null;

        if (!interactor.TryGetComponent(out PlayerInventory playerInventory))
        {
            Debug.LogWarning($"[{nameof(ShopStand)}] '{interactor.name}'에 PlayerInventory가 없습니다.", this);
            return false;
        }

        if (playerInventory.Inventory.GetCount(_pineconeItem) >= _price) return true;

        blockedReason = "솔방울이 부족해.";
        return false;
    }

    public void Interact(PlayerInteractor interactor)
    {
        if (!interactor.TryGetComponent(out PlayerInventory playerInventory)) return;

        // 솔방울을 실제로 냈을 때만 아이템을 지급함.
        if (playerInventory.Inventory.TryRemove(_pineconeItem, _price))
            playerInventory.Inventory.Add(_item, 1);
    }
}
