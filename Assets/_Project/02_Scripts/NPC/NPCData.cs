using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NPC 설정 데이터.
/// 런타임 상태(대화 중 여부 등)는 저장하지 않고, 읽기 전용 프로퍼티로만 값을 제공함.
/// </summary>
[CreateAssetMenu(fileName = "NPCData", menuName = "CozyAnimalVillage/NPC/NPC Data")]
public class NPCData : ScriptableObject
{
    [Header("Identity")]
    [Tooltip("저장 데이터와 AI 대화 기록의 키로 사용. 한 번 정하면 바꾸지 않음.")]
    [SerializeField] private string _npcId;

    [Tooltip("화면에 표시할 이름.")]
    [SerializeField] private string _displayName;

    [Tooltip("종 이름. 표시 및 AI 프롬프트에 사용.")]
    [SerializeField] private string _species;

    [Header("Dialogue")]
    [Tooltip("대화 시스템이 생기기 전 테스트용이자, 이후 대체 대사로 사용.")]
    [SerializeField] private string[] _greetings = System.Array.Empty<string>();

    public string NpcId => _npcId;
    public string DisplayName => _displayName;
    public string Species => _species;

    /// <summary> 인사말 목록. 외부에서 수정하지 못하도록 읽기 전용으로 제공함. </summary>
    public IReadOnlyList<string> Greetings => _greetings;

    private void OnValidate()
    {
        // Id는 저장 데이터의 키이므로 자동으로 채우지 않고, 비어있으면 경고만 함.
        if (string.IsNullOrWhiteSpace(_npcId))
            Debug.LogWarning($"[{nameof(NPCData)}] '{name}'의 NPC Id가 비어 있습니다.", this);
    }
}
