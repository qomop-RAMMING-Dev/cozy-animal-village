using System.Collections.Generic;
using Newtonsoft.Json;

// AI 채팅 서버(POST /chat)와 주고받는 JSON 형식.
// Server/schemas.py와 같은 camelCase 키를 쓰며, 한쪽을 바꾸면 다른 쪽도 함께 고쳐야 함.

/// <summary>
/// 플레이어 메시지 1개에 대한 대화 요청.
/// </summary>
public sealed class ChatRequest
{
    public ChatRequest(
        string saveId,
        string npcId,
        string message,
        ChatWorldState world,
        ChatRelationship relationship,
        ChatNpcContext npc)
    {
        SaveId = saveId;
        NpcId = npcId;
        Message = message;
        World = world;
        Relationship = relationship;
        Npc = npc;
    }

    [JsonProperty("saveId")] public string SaveId { get; }
    [JsonProperty("npcId")] public string NpcId { get; }
    [JsonProperty("message")] public string Message { get; }
    [JsonProperty("world")] public ChatWorldState World { get; }
    [JsonProperty("relationship")] public ChatRelationship Relationship { get; }
    [JsonProperty("npc")] public ChatNpcContext Npc { get; }
}

/// <summary>
/// 게임 세계의 현재 상태. 퀘스트와 마을 발전 문장은 프롬프트에 그대로 들어감.
/// </summary>
public sealed class ChatWorldState
{
    public ChatWorldState(
        int day,
        TimeOfDay timeOfDay,
        int hour,
        int minute,
        int elapsedMinutes,
        IReadOnlyList<string> activeQuests,
        IReadOnlyList<string> villageProgress,
        IReadOnlyList<string> recentEvents)
    {
        Day = day;
        TimeOfDay = timeOfDay;
        Hour = hour;
        Minute = minute;
        ElapsedMinutes = elapsedMinutes;
        ActiveQuests = activeQuests;
        VillageProgress = villageProgress;
        RecentEvents = recentEvents;
    }

    [JsonProperty("day")] public int Day { get; }
    [JsonProperty("timeOfDay")] public TimeOfDay TimeOfDay { get; }

    /// <summary> 시계 기준 시 (0~23). </summary>
    [JsonProperty("hour")] public int Hour { get; }

    /// <summary> 시계 기준 분 (0~59). </summary>
    [JsonProperty("minute")] public int Minute { get; }

    /// <summary> 하루 시작 시각부터 지난 게임 분. 서버가 저장 시각과 비교해 저장하지 않은 대화를 구분함. </summary>
    [JsonProperty("elapsedMinutes")] public int ElapsedMinutes { get; }
    
    [JsonProperty("activeQuests")] public IReadOnlyList<string> ActiveQuests { get; }
    [JsonProperty("villageProgress")] public IReadOnlyList<string> VillageProgress { get; }
    
    /// <summary> 퀘스트 완료, 선물 같은 최근 사건 문장. 오래된 것부터 놓임. </summary>
    [JsonProperty("recentEvents")] public IReadOnlyList<string> RecentEvents { get; }
}

/// <summary>
/// 플레이어와 NPC의 관계.
/// </summary>
public sealed class ChatRelationship
{
    public ChatRelationship(RelationshipStage stage)
    {
        Stage = stage;
    }

    [JsonProperty("stage")] public RelationshipStage Stage { get; }
}

/// <summary>
/// NPC 캐릭터 정보. 현재 단계에서 꺼낼 수 있는 이야기만 담음 (정보 차단은 Unity 쪽 책임).
/// </summary>
public sealed class ChatNpcContext
{
    public ChatNpcContext(string persona, IReadOnlyList<string> unlockedStories)
    {
        Persona = persona;
        UnlockedStories = unlockedStories;
    }

    [JsonProperty("persona")] public string Persona { get; }
    [JsonProperty("unlockedStories")] public IReadOnlyList<string> UnlockedStories { get; }
}

/// <summary>
/// 성공 응답. NPC 대사와 감정.
/// </summary>
public sealed class ChatResponse
{
    // Newtonsoft는 [JsonProperty]가 붙은 private setter에도 값을 넣을 수 있음.
    [JsonProperty("dialogue")] public string Dialogue { get; private set; }
    [JsonProperty("emotion")] public NpcEmotion Emotion { get; private set; }
}

/// <summary>
/// 실패 응답. error 값은 로그에만 쓰고, 화면에는 NPC 고정 대사를 보여줌.
/// </summary>
public sealed class ChatErrorResponse
{
    [JsonProperty("error")] public string Error { get; private set; }
    [JsonProperty("retryAfterSec")] public float? RetryAfterSec { get; private set; }
}

/// <summary>
/// 이어하기 시 저장하지 않은 대화 기록을 지우는 요청 (POST /saves/{saveId}/rollback).
/// 서버는 이 시각과 그 이후의 기록을 지움.
/// </summary>
public sealed class RollbackRequest
{
    public RollbackRequest(string saveId, int day, int elapsedMinutes)
    {
        SaveId = saveId;
        Day = day;
        ElapsedMinutes = elapsedMinutes;
    }
    
    /// <summary> 요청 주소에 들어가므로 본문에는 넣지 않음. </summary>
    [JsonIgnore] public string SaveId { get; }
    
    [JsonProperty("day")] public int Day { get; }
    [JsonProperty("elapsedMinutes")] public int ElapsedMinutes { get; }
}

/// <summary>
/// 대화가 끝났을 때 아직 정리하지 않은 대화를 장기 기억으로 요약하라는 요청 (POST /dialogue/end).
/// 최근 사건도 함께 보낸 선물, 퀘스트처럼 대화 밖에서 함께 한 일이 기억에 남게 함.
/// </summary>
public sealed class DialogueEndRequest
{
    public DialogueEndRequest(string saveId, string npcId, IReadOnlyList<string> recentEvents)
    {
        SaveId = saveId;
        NpcId = npcId;
        RecentEvents = recentEvents;
    }
    
    [JsonProperty("saveId")] public string SaveId { get; }
    [JsonProperty("npcId")] public string NpcId { get; }
    [JsonProperty("recentEvents")] public IReadOnlyList<string> RecentEvents { get; }
}
