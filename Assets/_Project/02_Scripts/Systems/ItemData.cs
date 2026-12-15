using UnityEngine;

/// <summary>
/// 아이템의 고정 정보(이름, 아이콘, 설명)를 담는 설정 데이터.
/// 보유 개수 같은 런타임 상태는 Inventory가 관리함.
/// </summary>
[CreateAssetMenu(fileName = "ItemData", menuName = "CozyAnimalVillage/Items/Item Data")]
public class ItemData : ScriptableObject
{
    [Tooltip("저장 데이터에서 아이템을 구분하는 고유 ID (예: wood). 저장 기능이 생긴 뒤에는 바꾸지 않음.")]
    [SerializeField] private string _itemId;

    [Tooltip("UI와 안내 문구에 표시할 이름 (예: 나무)")]
    [SerializeField] private string _displayName;

    [SerializeField] private Sprite _icon;

    [Tooltip("아이템 설명. AI 대화 프롬프트에도 사용됨.")]
    [SerializeField, TextArea(2, 4)] private string _description;

    [Tooltip("판매대에서 1개당 받는 솔방울 개수. 0이면 팔 수 없음. 판매대 구매가보다 낮게 둬야 사고팔기 차익이 생기지 않음.")]
    [SerializeField, Min(0)] private int _sellPrice;

    public string ItemId => _itemId;
    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
    public string Description => _description;
    public int SellPrice => _sellPrice;
}
