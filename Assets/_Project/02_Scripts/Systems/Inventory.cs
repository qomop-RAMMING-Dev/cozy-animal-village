using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 아이템별 보유 개수를 관리하는 클래스.
/// MonoBehaviour가 아니므로 PlayerInventory 같은 소유자가 인스턴스를 만들어 보관함.
/// </summary>
public class Inventory
{
    private readonly Dictionary<ItemData, int> _counts = new Dictionary<ItemData, int>();

    /// <summary> 아이템 개수가 바뀌었을 때 (아이템, 변경 후 개수)를 전달함. </summary>
    public event Action<ItemData, int> ItemCountChanged;

    /// <summary> 보유 중인 아이템과 개수. 0개인 항목은 없음. 저장할 때 사용함. </summary>
    public IReadOnlyDictionary<ItemData, int> Counts => _counts;

    /// <summary> 보유 개수를 반환함. 없으면 0 </summary>
    public int GetCount(ItemData item)
    {
        if (item == null) return 0;

        return _counts.TryGetValue(item, out int count) ? count : 0;
    }

    /// <summary> 아이템을 저장한 개수만큼 추가함. </summary>
    public void Add(ItemData item , int amount)
    {
        if (!IsValidRequest(item, amount, nameof(Add))) return;

        int newCount = GetCount(item) + amount;
        _counts[item] = newCount;

        ItemCountChanged?.Invoke(item, newCount);
    }

    /// <summary>
    /// 아이템을 지정한 개수만큼 제거함.
    /// 보유 개수가 부족하면 아무것도 바꾸지 않고 false를 반환함.
    /// </summary>
    public bool TryRemove(ItemData item, int amount)
    {
        if (!IsValidRequest(item, amount, nameof(TryRemove))) return false;

        int currentCount = GetCount(item);
        if (currentCount < amount) return false;

        int newCount = currentCount - amount;

        // 0개인 항목은 남겨 두지 않음.
        // 저장 데이터와 목록 표시에서 빈 항목이 생기지 않게 하기 위함.
        if (newCount == 0)
            _counts.Remove(item);
        else
            _counts[item] = newCount;

        ItemCountChanged?.Invoke(item, newCount);
        return true;
    }

    private static bool IsValidRequest(ItemData item, int amount, string methodName)
    {
        // ItemData는 UnityEngine.Object이므로 == null로 파괴된 에셋까지 검사함.
        if (item == null)
        {
            Debug.LogWarning($"[{nameof(Inventory)}] {methodName}: 아이템이 null입니다.");
            return false;
        }

        if (amount <= 0)
        {
            Debug.LogWarning($"[{nameof(Inventory)}] {methodName}: 개수는 1 이상이어야 합니다. ({item.name}, {amount})");
            return false;
        }

        return true;
    }
}
