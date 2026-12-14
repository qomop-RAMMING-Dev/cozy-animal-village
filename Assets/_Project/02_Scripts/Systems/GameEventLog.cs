using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 퀘스트 완료, 선물, 단계 상승 이벤트 같은 게임 사건을 문장으로 기록하는 컴포넌트.
/// 세이브에 함께 저장되므로 이어하기 때 저장 이후의 사건은 사라짐.
/// AI 대화 요청에 최근 있었던 일로 들어감.
/// </summary>
[DisallowMultipleComponent]
public class GameEventLog : MonoBehaviour
{
    // Server/schemas.py의 MAX_LIST_ITEMS, MAX_EVENT_LENGTH와 같은 값.
    private const int MAX_EVENTS = 10;
    private const int MAX_EVENT_LENGTH = 200;

    [SerializeField] private QuestManager _questManager;
    [SerializeField] private GiftController _giftController;
    [SerializeField] private AffinitySystem _affinitySystem;
    [SerializeField] private TimeManager _timeManager;
    
    // 오래된 사건부터 놓임. 가득 차면 가장 오래된 사건을 지움.
    private readonly List<string> _events = new List<string>(MAX_EVENTS);

    private void Awake()
    {
        if (_questManager == null || _giftController == null
           || _affinitySystem == null || _timeManager == null)
        {
            Debug.LogError($"[{nameof(GameEventLog)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _questManager.QuestCompleted += OnQuestCompleted;
        _giftController.Gifted += OnGifted;
        _affinitySystem.StageEventShown += OnStageEventShown;
    }

    private void OnDisable()
    {
        if (_questManager != null)
            _questManager.QuestCompleted -= OnQuestCompleted;

        if (_giftController != null)
            _giftController.Gifted -= OnGifted;

        if (_affinitySystem != null)
            _affinitySystem.StageEventShown -= OnStageEventShown;
    }

    /// <summary> 저장과 AI 요청용. 최근 사건 목록의 복사본. </summary>
    public List<string> GetEvents() => new List<string>(_events);

    /// <summary> 불러오기 전용. 저장된 사건 목록을 적용함. 옛 세이브(null)는 빈 목록으로 처리함. </summary>
    public void Restore(IReadOnlyCollection<string> events)
    {
        _events.Clear();
        if (events == null) return;

        foreach (string text in events)
            Add(text);
    }

    private void OnQuestCompleted(QuestData quest)
    {
        if (!string.IsNullOrWhiteSpace(quest.Title))
            Record($"플레이어가 '{quest.Title}' 일을 끝냄.");
    }

    private void OnGifted(NPCData npc, ItemData item)
    {
        string text = $"플레이어가 {npc.DisplayName}에게 {item.DisplayName}을(를) 선물함.";
        
        // 바깥세상 물건처럼 설명이 있는 아이템은 NPC가 사연을 알 수 있도록 덧붙임.
        if (!string.IsNullOrWhiteSpace(item.Description))
            text += $" (물건 이야기: {item.Description.Trim()})";

        Record(text);
    }

    private void OnStageEventShown(NPCData npc, NpcStory story)
    {
        Record($"{npc.DisplayName}이(가) 플레이어에게 처음으로 속마음을 털어놓음: {story.Text.Trim()}");
    }

    private void Record(string text)
    {
        Add($"({_timeManager.Day}일차) {text}");
    }

    /// <summary>
    /// 서버는 규칙을 어긴 문장이 하나라도 있으면 대화 요청 전체를 거부하므로, 넣기 전에 맞춤.
    /// </summary>
    private void Add(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        text = text.Trim();
        if (text.Length > MAX_EVENT_LENGTH)
            text = text.Substring(0, MAX_EVENT_LENGTH);

        if (_events.Count == MAX_EVENTS)
            _events.RemoveAt(0);

        _events.Add(text);
    }
}
