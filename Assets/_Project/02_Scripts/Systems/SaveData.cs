using System.Collections.Generic;
using Newtonsoft.Json;

/// <summary>
/// 세이브 파일(save.json) 1개에 들어가는 게임 상태.
/// 옛 파일에 없는 필드는 기본값으로 읽히므로, 필드를 추가해도 기존 세이브를 읽을 수 있음.
/// </summary>
public sealed class SaveData
{
    /// <summary> 서버 대화 기록과 이 세이브를 묶는 키. </summary>
    [JsonProperty("saveId")] public string SaveId { get; set; }

    [JsonProperty("day")] public int Day { get; set; }

    /// <summary> 하루 시작 시각부터 지난 게임 분. 잠에서 깬 시각. </summary>
    [JsonProperty("elapsedMinutes")] public int ElapsedMinutes { get; set; }

    [JsonProperty("items")] public List<SavedItem> Items { get; set; } = new List<SavedItem>();

    /// <summary> 채집되어 재생성을 기다리는 자원의 순번(ResourceRespawner 기준). </summary>
    [JsonProperty("depletedResources")] public List<int> DepletedResources { get; set; } = new List<int>();

    /// <summary> 완료한 퀘스트의 ID (QuestData.QuestId). </summary>
    [JsonProperty("completedQuestIds")] public List<string> CompletedQuestIds { get; set; } = new List<string>();

    /// <summary> 열어 본 이삿짐 상자의 ID (MovingBox.BoxId). </summary>
    [JsonProperty("openedBoxIds")] public List<string> OpenedBoxIds { get; set; } = new List<string>();

    /// <summary> NPC별 호감도 상태. 키는 NPCData.NpcId. </summary>
    [JsonProperty("affinities")] public Dictionary<string, AffinityState> Affinities { get; set; } = new Dictionary<string, AffinityState>();

    /// <summary> 최근 게임 사건 문장 (GameEventLog). AI 대화에 들어감. </summary>
    [JsonProperty("recentEvents")] public List<string> RecentEvents { get; set; } = new List<string>();
}

/// <summary>
/// 인벤토리 항목 1개. ItemData 에셋 대신 itemId 문자열로 저장함.
/// </summary>
public sealed class SavedItem
{
    public SavedItem(string itemId, int count)
    {
        ItemId = itemId;
        Count = count;
    }

    [JsonProperty("itemId")] public string ItemId { get; }
    [JsonProperty("count")] public int Count { get; }
}

/// <summary>
/// NPC 1명의 호감도 상태.
/// AffinitySystem의 런타임 상태이자 세이브 항목으로 씀.
/// </summary>
public sealed class AffinityState
{
    /// <summary> 호감도 (0~100). </summary>
    [JsonProperty("value")] public int Value { get; set; }
    
    /// <summary> 마지막으로 첫 대화 호감도를 받은 날. 0이면 아직 없음. </summary>
    [JsonProperty("lastTalkDay")] public int LastTalkDay { get; set; }
    
    /// <summary> 마지막으로 선물한 날. 0이면 아직 없음. </summary>
    [JsonProperty("lastGiftDay")] public int LastGiftDay { get; set; }

    /// <summary> 단계 상승 이벤트를 마지막으로 본 단계. 옛 세이브에는 없으므로 Stranger로 읽힘. </summary>
    [JsonProperty("seenStage")] public RelationshipStage SeenStage { get; set; }

    /// <summary> 저장/불러오기 때 런타임 상태와 세이브 데이터가 같은 객체를 공유하지 않도록 복사함. </summary>
    public AffinityState Clone() => (AffinityState)MemberwiseClone();
}
