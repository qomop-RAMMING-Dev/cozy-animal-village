using TMPro;
using UnityEngine;

/// <summary>
/// 보유한 솔방울 개수를 표시하는 HUD 컴포넌트.
/// 개수가 바뀔 때만 갱신함.
/// </summary>
public class PineconeHudView : MonoBehaviour
{
    [SerializeField] private PlayerInventory _playerInventory;
    [SerializeField] private ItemData _pineconeItem;
    [SerializeField] private TMP_Text _countText;

    private void Awake()
    {
        if (_playerInventory == null || _pineconeItem == null || _countText == null)
        {
            Debug.LogError($"[{nameof(PineconeHudView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _playerInventory.Inventory.ItemCountChanged += OnItemCountChanged;

        // 0개인 새 게임에서는 이벤트가 오지 않으므로 직접 1번 갱신함.
        Refresh(_playerInventory.Inventory.GetCount(_pineconeItem));
    }

    private void OnDisable()
    {
        if (_playerInventory != null)
            _playerInventory.Inventory.ItemCountChanged -= OnItemCountChanged;
    }

    private void OnItemCountChanged(ItemData item, int newCount)
    {
        if (item == _pineconeItem)
            Refresh(newCount);
    }

    // float 명시: QuestHudView와 같은 이유로 SetText 오버로드가 모호해지는 것을 막음.
    private void Refresh(int count) => _countText.SetText("솔방울 {0}", (float)count);
}
