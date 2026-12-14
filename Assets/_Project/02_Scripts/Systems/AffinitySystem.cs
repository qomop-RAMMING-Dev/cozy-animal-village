using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대상 NPC들의 호감도를 NPC별로 관리하는 컴포넌트.
/// 하루 첫 대화, 선물, 퀘스트 완료로 오르며, 내려가지 않음.
/// </summary>
[DisallowMultipleComponent]
public class AffinitySystem : MonoBehaviour
{
    public const int MAX_AFFINITY = 100;

    [SerializeField] private AffinitySettings _settings;

    [Tooltip("호감도를 쌓는 NPC 목록.")] [SerializeField]
    private NPCData[] _targetNpcs = Array.Empty<NPCData>();
    
    // shortcut: 퀘스트 보상 호감도는 모두 이 NPC가 받음.
    // 다른 NPC가 퀘스트를 주게 되면 QuestData에 의뢰 NPC를 두는 방식으로 바꿈.
    [Tooltip("퀘스트 완료 호감도를 받는 NPC (백당근). Target Npcs에도 들어 있어야 함.")] 
    [SerializeField] private NPCData _questRewardNpc;

    [SerializeField] private PlayerDialogueController _dialogueController;
    [SerializeField] private QuestManager _questManager;
    [SerializeField] private TimeManager _timeManager;

    private readonly Dictionary<NPCData, AffinityState> _states = new Dictionary<NPCData, AffinityState>();

    /// <summary> 단계 상승 이벤트를 보여줬을 때 호출됨. 사건 기억 기록용. </summary>
    public event Action<NPCData, NpcStory> StageEventShown;

    private void Awake()
    {
        if (_settings == null || _questRewardNpc == null || _dialogueController == null
            || _questManager == null || _timeManager == null)
        {
            Debug.LogError($"[{nameof(AffinitySystem)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        foreach (NPCData npc in _targetNpcs)
        {
            if (npc != null)
                _states[npc] = new AffinityState();
        }
        
        if (!_states.ContainsKey(_questRewardNpc))
            Debug.LogError($"[{nameof(AffinitySystem)}] Quest Reward Npc가 Target Npcs에 없습니다.", this);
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
        if (_settings == null || !TryGetState(npc, out AffinityState state))
            return RelationshipStage.Stranger;

        return _settings.GetStage(state.Value);
    }

    /// <summary> 호감도를 쌓는 NPC인지 여부. </summary>
    public bool IsTarget(NPCData npc) => TryGetState(npc, out _);

    /// <summary> 오늘 이 NPC에게 이미 선물했는지 여부. </summary>
    public bool HasGiftedToday(NPCData npc) =>
        TryGetState(npc, out AffinityState state) && state.LastGiftDay == _timeManager.Day;

    /// <summary> 선물 받은 것을 기록하고 호감도를 올림. 하루 1회 확인은 호출하는 쪽이 함. </summary>
    public void ReceiveGift(NPCData npc, GiftGrade grade)
    {
        if (!TryGetState(npc, out AffinityState state)) return;

        state.LastGiftDay = _timeManager.Day;
        Add(npc, state, _settings.GetGiftGain(grade));
    }
    
    /// <summary>
    /// 아직 보지 않은 단계 상승 이벤트를 하나 꺼내고 본 것으로 기록함.
    /// 고정 대사가 없는 단계는 건너뜀.
    /// </summary>
    public bool TryTakeStageEvent(NPCData npc, out NpcStory story)
    {
        story = default;
        if (!TryGetState(npc, out AffinityState state)) return false;

        RelationshipStage current = _settings.GetStage(state.Value);

        // 디버그 등으로 두 단계를 한 번에 넘었으면, 대화 한 번에 낮은 단계부터 하나씩 보여줌.
        while (state.SeenStage < current)
        {
            state.SeenStage++;
            if (npc.TryGetStageStory(state.SeenStage, out story))
            {
                StageEventShown?.Invoke(npc, story);
                return true;
            }
        }

        return false;
    }

    /// <summary> 불러오기 전용. 저장된 NPC별 호감도 상태를 적용함. 세이브에 없는 NPC는 초기 상태로 둠. </summary>
    public void Restore(IReadOnlyDictionary<string, AffinityState> saved)
    {
        if (saved == null) return;

        foreach (NPCData npc in _targetNpcs)
        {
            if (npc == null || !saved.TryGetValue(npc.NpcId, out AffinityState state) || state == null) continue;

            AffinityState restored = state.Clone();
            restored.Value = Mathf.Clamp(restored.Value, 0, MAX_AFFINITY);
            _states[npc] = restored;
        }
    }

    /// <summary> 저장 전용. NPC별 호감도 상태의 복사본을 NpcId 키로 돌려줌. </summary>
    public Dictionary<string, AffinityState> GetStates()
    {
        var result = new Dictionary<string, AffinityState>();
        foreach (KeyValuePair<NPCData, AffinityState> pair in _states)
            result[pair.Key.NpcId] = pair.Value.Clone();
        return result;
    }

    private void OnDialogueStarted(NPCData npc)
    {
        if (!TryGetState(npc, out AffinityState state) || state.LastTalkDay == _timeManager.Day) return;

        state.LastTalkDay = _timeManager.Day;
        Add(npc, state, _settings.DailyTalkGain);
    }

    private void OnQuestCompleted(QuestData quest)
    {
        if (TryGetState(_questRewardNpc, out AffinityState state))
            Add(_questRewardNpc, state, quest.RewardAffinity);
    }

    // Dictionary는 null 키를 조회하면 예외가 나므로 먼저 확인함.
    private bool TryGetState(NPCData npc, out AffinityState state)
    {
        state = null;
        return npc != null && _states.TryGetValue(npc, out state);
    }

    private void Add(NPCData npc, AffinityState state, int amount)
    {
        if (amount <= 0) return;

        state.Value = Mathf.Min(state.Value + amount, MAX_AFFINITY);
        Debug.Log($"[{nameof(AffinitySystem)}] {npc.DisplayName} 호감도 {state.Value} ({GetStage(npc)})", this);
    }

    // 테스트용: 플레이 중 Inspector의 컴포넌트 메뉴(:)로 실행함.
    [ContextMenu("Debug/퀘스트 보상 NPC 호감도 +10")]
    private void DebugAdd()
    {
        if (TryGetState(_questRewardNpc, out AffinityState state))
            Add(_questRewardNpc, state, 10);
    }
    
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    /// <summary>
    /// 개발용. 퀘스트 보상 NPC(백당근)의 호감도를 다음 단계 시작값까지 올림.
    /// 이미 절친이면 아무것도 하지 않음.
    /// 단계 이벤트는 다음 대화 시작 때 재생됨.
    /// </summary>
    public void DebugRaiseToNextStage()
    {
        if (!TryGetState(_questRewardNpc, out AffinityState state)) return;

        int target;
        switch (_settings.GetStage(state.Value))
        {
            case RelationshipStage.Stranger:
                target = _settings.FriendlyThreshold;
                break;
            case RelationshipStage.Friendly:
                target = _settings.BestFriendThreshold;
                break;
            default:
                return;
        }

        Add(_questRewardNpc, state, target - state.Value);
    }
#endif
}
