using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// AI 대화 요청에 들어갈 게임 상태(세이브, 날짜, 시간대, 호감도, 퀘스트)를 모아 ChatRequest를 만드는 컴포넌트.
/// 날짜, 시간대, 시각은 TimeManager에서 읽음.
/// </summary>
[DisallowMultipleComponent]
public class ChatContextProvider : MonoBehaviour
{
    [Tooltip("AI 대화에 넣을 날짜, 시간대, 시각을 제공함.")]
    [SerializeField] private TimeManager _timeManager;

    [Tooltip("서버 대화 기록의 세이브 구분 키(SaveId)를 제공함.")]
    [SerializeField] private SaveManager _saveManager;

    [Tooltip("진행 중인 퀘스트와 마을 발전 상황을 제공함.")]
    [SerializeField] private QuestManager _questManager;

    [Tooltip("NPC와의 관계 단계를 제공함.")]
    [SerializeField] private AffinitySystem _affinitySystem;

    [Tooltip("퀘스트 완료, 선물 같은 최근 사건을 제공함.")]
    [SerializeField] private GameEventLog _gameEventLog;

    private void Awake()
    {
        if (_timeManager == null || _saveManager == null
            || _questManager == null || _affinitySystem == null || _gameEventLog == null)
            Debug.LogError($"[{nameof(ChatContextProvider)}] 필요한 참조가 할당되지 않았습니다.", this);
    }

    /// <summary>
    /// 현재 게임 상태와 NPC 설정으로 대화 요청을 만듦. 
    /// 숨은 이야기는 현재 단계에서 열린 것만 넣음.
    /// </summary>
    public ChatRequest CreateRequest(NPCData npc, string playerMessage)
    {
        var world = new ChatWorldState(
            _timeManager.Day,
            _timeManager.CurrentTimeOfDay,
            _timeManager.Hour,
            _timeManager.Minute,
            _timeManager.ElapsedMinutes,
            GetActiveQuests(),
            GetVillageProgress(),
            _gameEventLog.GetEvents());

        RelationshipStage stage = _affinitySystem.GetStage(npc);

        var relationship = new ChatRelationship(stage);
        var npcContext = new ChatNpcContext(npc.Persona, 
            GetUnlockedStories(npc, stage));

        return new ChatRequest(_saveManager.SaveId, npc.NpcId, playerMessage,
            world, relationship, npcContext);
    }

    /// <summary>
    /// 저장하지 않은 대화 기록을 지우는 요청을 만듦.
    /// 새 게임이면 지울 기록이 없으므로 null.
    /// </summary>
    public RollbackRequest CreateRollbackRequest()
    {
        return _saveManager.TryGetLoadedSavePoint(out int day, out int elapsedMinutes)
            ? new RollbackRequest(_saveManager.SaveId, day, elapsedMinutes)
            : null;
    }

    /// <summary>
    /// 대화 종료 시 서버에 기억 정리를 요청할 때 쓰는 요청을 만듦.
    /// 최근 사건은 지금 시점의 복사본이라, 응답을 기다리는 동안 사건이 늘어도 영향이 없음.
    /// </summary>
    public DialogueEndRequest CreateDialogueEndRequest(NPCData npc)
    {
        return new DialogueEndRequest(_saveManager.SaveId, npc.NpcId, _gameEventLog.GetEvents());
    }

    // 서버는 빈 문장이 하나라도 있으면 요청 전체를 거부하므로, 빈 문장은 목록에 넣지 않음.
    private List<string> GetActiveQuests()
    {
        var quests = new List<string>(1);
        QuestData quest = _questManager.ActiveQuest;
        if (quest == null) return quests;

        string text = quest.ChatText;
        if (text.Length > 0)
            quests.Add(text);
        return quests;
    }

    // 마을 발전은 저장하지 않고, 완료한 퀘스트의 문장에서 매번 계산함.
    private List<string> GetVillageProgress()
    {
        var progress = new List<string>();
        foreach (QuestData quest in _questManager.Quests)
        {
            if (_questManager.IsCompleted(quest)
                && !string.IsNullOrWhiteSpace(quest.VillageProgressText))
                progress.Add(quest.VillageProgressText);
        }

        return progress;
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
