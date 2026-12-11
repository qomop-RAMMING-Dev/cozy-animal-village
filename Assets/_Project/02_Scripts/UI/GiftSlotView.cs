using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 선물 목록의 아이템 칸 하나를 표시하는 UI 컴포넌트.
/// </summary>
public class GiftSlotView : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private TMP_Text _label;

    private ItemData _item;

    /// <summary>
    /// 칸을 생성한 직후 1번 호출함.
    /// 클릭되면 이 칸의 아이템을 전달함.
    /// </summary>
    public void Initialize(Action<ItemData> onClicked)
    {
        _button.onClick.AddListener(() => onClicked(_item));
    }

    /// <summary> 표시할 아이템과 보유 개수를 설정함. </summary>
    public void SetItem(ItemData item, int count)
    {
        _item = item;
        _label.SetText($"{item.DisplayName} ({count}개)");
    }
}
