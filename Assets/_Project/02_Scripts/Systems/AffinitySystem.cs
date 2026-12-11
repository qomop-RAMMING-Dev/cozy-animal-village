using UnityEngine;

/// <summary>
/// 대상 NPC(백당근)의 호감도를 관리하는 컴포넌트.
/// 하루 첫 대화, 선물, 퀘스트 완료로 오르며, 내려가지 않음.
/// </summary>
[DisallowMultipleComponent]
public class AffinitySystem : MonoBehaviour
{
    public const int MAX_AFFINITY = 100;

    [SerializeField] private AffinitySettings _settings;

    [Tooltip("호감도를 쌓는 NPC (백당근).")]
    [SerializeField] private NPCData _targetNpc;

    [SerializeField] private PlayerDialogueController _dialogueController;
    [SerializeField] private QuestManager _questManager;
    [SerializeField] private TimeManager _timeManager;

    /// <summary> 현재 호감도 (0~100). </summary>
    public int Value { get; private set; }

    /// <summary> 마지막으로 첫 대화 호감도를 받은 날. 0이면 아직 없음(날짜는 1일부터 시작). </summary>
    public int LastTalkDay { get; private set; }

    /// <summary> 마지막으로 선물한 날. 0이면 아직 없음. </summary>
    public int LastGiftDay { get; private set; }

    /// <summary> 오늘 이미 선물했는지 여부. </summary>
    public bool HasGiftedToday => LastGiftDay == _timeManager.Day;

    private void Awake()
    {
        if (_settings == null || _targetNpc == null || _dialogueController == null
            || _questManager == null || _timeManager == null)
        {
            Debug.LogError($"[{nameof(AffinitySystem)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _dialogueController.DialogueStarted += OnDialogueStarted;
        _questManager.QuestCompleted += OnQuestCompleted;
    }

    private void OnDisable()
    {
        if (_dialogueController != null)
            _dialogueController.DialogueStarted -= OnDialogueStarted;

        if (_questManager != null)
            _questManager.QuestCompleted -= OnQuestCompleted;
    }

    /// <summary> NPC와의 관계 단계. 호감도 대상이 아닌 NPC는 항상 Stranger. </summary>
    public RelationshipStage GetStage(NPCData npc)
    {
        // 설정이 빠져 있어도 AI 대화는 계속되도록 기본 단계를 반환함.
        if (_settings == null || npc != _targetNpc)
            return RelationshipStage.Stranger;

        return _settings.GetStage(Value);
    }

    /// <summary> 불러오기 전용. 저장된 호감도 상태를 적용함. </summary>
    public void Restore(int value, int lastTalkDay, int lastGiftDay)
    {
        Value = Mathf.Clamp(value, 0, MAX_AFFINITY);
        LastTalkDay = lastTalkDay;
        LastGiftDay = lastGiftDay;
    }

    /// <summary> 호감도를 쌓는 NPC인지 여부. </summary>
    public bool IsTarget(NPCData npc) => npc != null && npc == _targetNpc;

    /// <summary> 선물 받은 것을 기록하고 호감도를 올림. 하루 1회 확인은 호출하는 쪽이 함. </summary>
    public void ReceiveGift(GiftGrade grade)
    {
        LastGiftDay = _timeManager.Day;
        Add(_settings.GetGiftGain(grade));
    }

    private void OnDialogueStarted(NPCData npc)
    {
        if (npc != _targetNpc || LastTalkDay == _timeManager.Day) return;

        LastTalkDay = _timeManager.Day;
        Add(_settings.DailyTalkGain);
    }

    private void OnQuestCompleted(QuestData quest)
    {
        Add(quest.RewardAffinity);
    }

    private void Add(int amount)
    {
        if (amount <= 0) return;

        Value = Mathf.Min(Value + amount, MAX_AFFINITY);
        Debug.Log($"[{nameof(AffinitySystem)}] 호감도 {Value} ({GetStage(_targetNpc)})", this);
    }

    // 테스트용: 플레이 중 Inspector의 컴포넌트 메뉴(:)로 실행함.
    [ContextMenu("Debug/호감도 +10")]
    private void DebugAdd() => Add(10);
}
