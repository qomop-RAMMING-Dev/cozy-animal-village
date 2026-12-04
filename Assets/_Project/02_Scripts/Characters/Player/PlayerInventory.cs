using System.Threading;
using UnityEngine;

/// <summary>
/// 플레이어가 보유한 인벤토리를 소유하고 외부에 제공하는 컴포넌트.
/// 아이템 획득 및 사용은 다른 컴포넌트가 Inventory를 통해 직접 처리함.
/// </summary>
[DisallowMultipleComponent]
public class PlayerInventory : MonoBehaviour
{
    [Tooltip("아이템 개수가 바뀔 때 콘솔에 로그를 남김. 인벤토리 UI가 생기기 전 확인용.")]
    [SerializeField] private bool _logChanges = true;

    /// <summary> 플레이어의 인벤토리. </summary>
    /// Awake가 아닌 필드 초기화로 생성함.
    /// 다른 컴포넌트가 자신의 Awake에서 접근해도 실행 순서와 관계없이 null이 아니게 하기 위함.
    public Inventory Inventory { get; } = new Inventory();

    private void OnEnable()
    {
        if (_logChanges)
            Inventory.ItemCountChanged += LogItemCountChanged;
    }

    private void OnDisable()
    {
        // 구독하지 않은 상태에서 해제해도 문제가 없으므로 조건 없이 해제함.
        Inventory.ItemCountChanged -= LogItemCountChanged;
    }

    private void LogItemCountChanged(ItemData item, int newCount)
    {
        Debug.Log($"[{nameof(PlayerInventory)}] {item.DisplayName}: {newCount}개", this);
    }
}
