using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// NPC 설정 데이터.
/// 런타임 상태(대화 중 여부 등)는 저장하지 않고, 읽기 전용 프로퍼티로만 값을 제공함.
/// </summary>
[CreateAssetMenu(fileName = "NPCData", menuName = "CozyAnimalVillage/NPC/NPC Data")]
public class NPCData : ScriptableObject
{
    // Server/schemas.py의 MAX_PERSONA_LENGTH, MAX_LIST_ITEM_LENGTH와 같은 값.
    private const int MAX_PERSONA_LENGTH = 4000;
    private const int MAX_STORY_LENGTH = 100;

    [Header("Identity")]
    [Tooltip("저장 데이터와 AI 대화 기록의 키로 사용. 한 번 정하면 바꾸지 않음.")]
    [SerializeField] private string _npcId;

    [Tooltip("화면에 표시할 이름.")]
    [SerializeField] private string _displayName;

    [Tooltip("종 이름. 표시 및 AI 프롬프트에 사용.")]
    [SerializeField] private string _species;

    [Header("Dialogue")]
    [Tooltip("대화를 시작할 때 보여줄 대사. AI 대화를 쓰지 않는 NPC는 응답으로도 사용함.")]
    [SerializeField] private string[] _greetings = System.Array.Empty<string>();

    [Tooltip("AI 서버 연결 실패나 시간 초과 시 보여줄 대사. 비어 있으면 인사말을 대신 사용함.")]
    [SerializeField] private string[] _fallbackLines = System.Array.Empty<string>();

    [Header("AI Chat")]
    [Tooltip("AI 프롬프트의 캐릭터 설정(말투, 성격, 아는 것). 비어 있으면 AI 대화를 쓰지 않고 대체 대사만 보여줌.")]
    [SerializeField, TextArea(5, 30)] private string _persona;

    [Tooltip("호감도 단계에 따라 털어놓을 수 있는 숨은 이야기.")]
    [SerializeField] private NpcStory[] _stories = System.Array.Empty<NpcStory>();

    [Header("Gift")]
    [Tooltip("좋아하는 선물. 여기와 보통 선물에 모두 없는 아이템은 줄 수 없음.")]
    [SerializeField] private ItemData[] _likedGifts = System.Array.Empty<ItemData>();
    [SerializeField] private ItemData[] _normalGifts = System.Array.Empty<ItemData>();

    [Tooltip("좋아하는 선물을 받았을 때의 대사.")]
    [SerializeField] private string[] _likedGiftLines = System.Array.Empty<string>();

    [Tooltip("보통 선물을 받았을 때의 대사.")]
    [SerializeField] private string[] _normalGiftLines = System.Array.Empty<string>();

    public string NpcId => _npcId;
    public string DisplayName => _displayName;
    public string Species => _species;

    /// <summary> 인사말 목록. 외부에서 수정하지 못하도록 읽기 전용으로 제공함. </summary>
    public IReadOnlyList<string> Greetings => _greetings;

    /// <summary> AI 대화 실패 시 보여줄 대사 목록. </summary>
    public IReadOnlyList<string> FallbackLines => _fallbackLines;

    /// <summary> AI 대화에 쓸 페르소나. </summary>
    public string Persona => _persona;

    /// <summary> 페르소나가 있어 AI 대화를 쓸 수 있는지 여부. </summary>
    public bool UsesAiChat => !string.IsNullOrWhiteSpace(_persona);

    /// <summary> 단계별 숨은 이야기 목록. </summary>
    public IReadOnlyList<NpcStory> Stories => _stories;

    /// <summary> 이 NPC가 아이템을 선물로 얼마나 좋아하는지. 목록에 없으면 None. </summary>
    public GiftGrade GetGiftGrade(ItemData item)
    {
        if (System.Array.IndexOf(_likedGifts, item) >= 0)
            return GiftGrade.Liked;
        if (System.Array.IndexOf(_normalGifts, item) >= 0)
            return GiftGrade.Normal;
        return GiftGrade.None;
    }

    /// <summary> 선물 등급에 맞는 반응 대사 목록. </summary>
    public IReadOnlyList<string> GetGiftLines(GiftGrade grade) =>
        grade == GiftGrade.Liked ? _likedGiftLines : _normalGiftLines;
    
    /// <summary> 해당 단계에 도달했을 때 보여줄 고정 대사가 있는 이야기를 찾음. </summary>
    public bool TryGetStageStory(RelationshipStage stage, out NpcStory story)
    {
        foreach (NpcStory candidate in _stories)
        {
            if (candidate.RequiredStage == stage
                && !string.IsNullOrWhiteSpace(candidate.UnlockLine))
            {
                story = candidate;
                return true;
            }
        }

        story = default;
        return false;
    }

    private void OnValidate()
    {
        // Id는 저장 데이터의 키이므로 자동으로 채우지 않고, 비어있으면 경고만 함.
        if (string.IsNullOrWhiteSpace(_npcId))
            Debug.LogWarning($"[{nameof(NPCData)}] '{name}'의 NPC Id가 비어 있습니다.", this);

        // 서버(Server/schemas.py)가 길이를 넘는 요청을 거부하므로, 미리 알 수 있게 경고함.
        if (_persona != null && _persona.Trim().Length > MAX_PERSONA_LENGTH)
            Debug.LogWarning($"[{nameof(NPCData)}] '{name}'의 페르소나가 {MAX_PERSONA_LENGTH}자를 넘습니다.", this);

        foreach (NpcStory story in _stories)
        {
            if (story.Text != null && story.Text.Trim().Length > MAX_STORY_LENGTH)
                Debug.LogWarning($"[{nameof(NPCData)}] '{name}'의 숨은 이야기가 {MAX_STORY_LENGTH}자를 넘습니다.", this);
        }
    }
}
