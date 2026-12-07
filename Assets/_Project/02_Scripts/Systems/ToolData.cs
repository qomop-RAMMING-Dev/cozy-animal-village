using UnityEngine;

/// <summary>
/// 도구의 고정 정보(이름, 아이콘)를 담는 설정 데이터.
/// 현재 든 도구 같은 런타임 상태는 ToolController가 관리함.
/// </summary>
[CreateAssetMenu(fileName = "ToolData", menuName = "CozyAnimalVillage/Tools/Tool Data")]
public class ToolData : ScriptableObject
{
    [Tooltip("도구 휠과 안내 문구에 표시할 이름 (예: 곡괭이)")]
    [SerializeField] private string _displayName;

    [Tooltip("도구 휠 칸에 표시할 아이콘")]
    [SerializeField] private Sprite _icon;

    public string DisplayName => _displayName;
    public Sprite Icon => _icon;
}
