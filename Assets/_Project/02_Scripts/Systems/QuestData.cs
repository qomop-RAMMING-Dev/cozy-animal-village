using UnityEngine;

/// <summary>
/// 퀘스트 1개의 고정 정보(목표, 대사, 보상)를 담는 설정 데이터.
/// 진행 상태(완료 여부 등)는 QuestManager가 관리함.
/// </summary>
[CreateAssetMenu(fileName = "QuestData", menuName = "CozyAnimalVillage/Quests/Quest Data")]
public class QuestData : ScriptableObject
{
    // 서버(Server/schemas.py MAX_LIST_ITEM_LENGTH)가 대화 요청의 퀘스트 문장에 허용하는 최대 길이.
    private const int MAX_CHAT_TEXT_LENGTH = 100;

    [Header("Identity")]
    [Tooltip("저장 데이터에서 퀘스트를 구분하는 고유 ID (예: t1_welcome). 한 번 정하면 바꾸지 않음.")]
    [SerializeField] private string _questId;

    [Tooltip("HUD에 표시할 제목 (예: 다리 복구)")]
    [SerializeField] private string _title;

    [Tooltip("HUD와 AI 대화에 쓸 목표 설명 (예: 나무 20개를 모아 백당근에게 가져가기)")]
    [SerializeField, TextArea(2, 4)] private string _description;

    [Header("Objective")]
    [SerializeField] private QuestObjectiveType _objectiveType;

    [Tooltip("DeliverItem과 Gift에서 사용. 모아서 건네거나 선물할 아이템.")]
    [SerializeField] private ItemData _targetItem;

    [Tooltip("DeliverItem일 때만 사용. 모아야 하는 개수.")]
    [SerializeField, Min(1)] private int _targetAmount = 1;

    [Header("Dialogue")]
    [Tooltip("보고할 때 인사말 대신 보여줄 대사. 다음 퀘스트 부탁도 이 대사에 함께 씀.")]
    [SerializeField, TextArea(2, 5)] private string _completeLine;

    [Header("Reward")]
    [Tooltip("완료 시 지급할 솔방울 개수.")]
    [SerializeField, Min(0)] private int _rewardPinecones;

    [Tooltip("완료 시 오를 호감도. AffinitySystem이 QuestCompleted 이벤트로 읽음.")]
    [SerializeField, Min(0)] private int _rewardAffinity;

    [Tooltip("완료 후 AI 대화에 넣을 마을 상황 (예: 강 건너편으로 가는 다리가 생겼다). 없으면 비워둠.")]
    [SerializeField, TextArea(1, 3)] private string _villageProgressText;

    public string QuestId => _questId;
    public string Title => _title;
    public string Description => _description;
    public QuestObjectiveType ObjectiveType => _objectiveType;
    public ItemData TargetItem => _targetItem;
    public int TargetAmount => _targetAmount;
    public string CompleteLine => _completeLine;
    public int RewardPinecones => _rewardPinecones;
    public int RewardAffinity => _rewardAffinity;
    public string VillageProgressText => _villageProgressText;

    /// <summary>
    /// AI 대화에 넣을 진행 중인 일 문장 ("제목: 설명").
    /// 둘 중 하나만 있으면 그것만, 둘 다 비어 있으면 빈 문자열을 반환함.
    /// </summary>
    public string ChatText
    {
        get
        {
            bool hasTitle = !string.IsNullOrWhiteSpace(_title);
            bool hasDescription = !string.IsNullOrWhiteSpace(_description);

            if (hasTitle && hasDescription)
                return $"{_title}: {_description}";
            if (hasTitle) return _title;
            return hasDescription ? _description : string.Empty;
        }
    }

    private void OnValidate()
    {
        // Id는 저장 데이터의 키이므로 자동으로 채우지 않고, 비어 있으면 경고만 함.
        if (string.IsNullOrWhiteSpace(_questId))
            Debug.LogWarning($"[{nameof(QuestData)}] '{name}'의 Quest Id가 비어 있습니다.", this);

        // 목표 아이템이 없으면 QuestManager가 진행도를 셀 수 없어 퀘스트가 끝나지 않음.
        if ((_objectiveType == QuestObjectiveType.DeliverItem 
            || _objectiveType == QuestObjectiveType.Gift) && _targetItem == null)
            Debug.LogWarning($"[{nameof(QuestData)}] '{name}'은(는) {_objectiveType}인데 Target Item이 없습니다.", this);

        // 서버는 100자를 넘는 문장이 하나라도 있으면 대화 요청 전체를 거부함.
        int chatLength = ChatText.Length;
        if (chatLength > MAX_CHAT_TEXT_LENGTH)
            Debug.LogWarning($"[{nameof(QuestData)}] '{name}'의 '제목: 설명'이 {MAX_CHAT_TEXT_LENGTH}자를 넘습니다 ({chatLength}자). AI 대화가 실패합니다.", this);

        if (_villageProgressText != null && _villageProgressText.Length > MAX_CHAT_TEXT_LENGTH)
            Debug.LogWarning($"[{nameof(QuestData)}] '{name}'의 Village Progress Text가 {MAX_CHAT_TEXT_LENGTH}자를 넘습니다. AI 대화가 실패합니다.", this);
    }
}
