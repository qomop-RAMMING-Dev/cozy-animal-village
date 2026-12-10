using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI 대화 요청에 들어갈 게임 상태(세이브, 날짜, 시간대, 호감도, 퀘스트)를 모아 ChatRequest를 만드는 컴포넌트.
/// 날짜, 시간대, 시각은 TimeManager에서 읽음.
/// 임시 구현: 퀘스트, 호감도 시스템이 아직 없어서 Inspector 값을 사용함.
/// 각 시스템이 생기면 해당 필드를 실제 시스템 참조로 교체함.
/// </summary>
[DisallowMultipleComponent]
public class ChatContextProvider : MonoBehaviour
{
    [Tooltip("AI 대화에 넣을 날짜, 시간대, 시각을 제공함.")]
    [SerializeField] private TimeManager _timeManager;

    [Tooltip("서버 대화 기록의 세이브 구분 키(SaveId)를 제공함.")]
    [SerializeField] private SaveManager _saveManager;

    [Header("임시 값 (해당 시스템 구현 후 교체)")]
    [Tooltip("AffinitySystem으로 교체 예정. 모든 NPC에 같은 값을 씀.")]
    [SerializeField] private RelationshipStage _relationshipStage = RelationshipStage.Stranger;

    [Tooltip("진행 중인 퀘스트 문장. QuestManager로 교체 예정.")]
    [SerializeField] private string[] _activeQuests = System.Array.Empty<string>();

    [Tooltip("마을 발전 상황 문장. QuestManager로 교체 예정.")]
    [SerializeField] private string[] _villageProgress = System.Array.Empty<string>();

    private void Awake()
    {
        if (_timeManager == null || _saveManager == null)
            Debug.LogError($"[{nameof(ChatContextProvider)}] 필요한 참조가 할당되지 않았습니다.", this);
    }

    /// <summary>
    /// 현재 게임 상태와 NPC 설정으로 대화 요청을 만듦. 
    /// 숨은 이야기는 현재 단계에서 열린 것만 넣음.
    /// </summary>
    public ChatRequest CreateRequest(NPCData npc, string playerMessage)
    {
        var world = new ChatWorldState(
            _timeManager.Day, _timeManager.CurrentTimeOfDay,
            _timeManager.Hour, _timeManager.Minute,
            _activeQuests, _villageProgress);
        var relationship = new ChatRelationship(_relationshipStage);
        var npcContext = new ChatNpcContext(npc.Persona, 
            GetUnlockedStories(npc, _relationshipStage));

        return new ChatRequest(_saveManager.SaveId, npc.NpcId, playerMessage,
            world, relationship, npcContext);
    }

    private static List<string> GetUnlockedStories(NPCData npc, RelationshipStage stage)
    {
        // 대화 요청마다 1번 만드는 작은 목록이라 할당을 따로 줄이지 않음.
        var stories = new List<string>();
        foreach (NpcStory story in npc.Stories)
        {
            if (story.IsUnlocked(stage) && !string.IsNullOrWhiteSpace(story.Text))
                stories.Add(story.Text);
        }
        return stories;
    }
}
