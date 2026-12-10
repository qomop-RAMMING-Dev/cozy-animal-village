using TMPro;
using UnityEngine;

/// <summary>
/// 진행 중인 퀘스트의 제목, 목표, 진행도를 표시하는 HUD 컴포넌트.
/// QuestManager의 이벤트가 올 때만 갱신하며, 모든 퀘스트를 완료하면 패널을 숨김.
/// </summary>
public class QuestHudView : MonoBehaviour
{
    [SerializeField] private QuestManager _questManager;

    [Tooltip("퀘스트가 있을 때만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _panel;

    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _descriptionText;

    [Tooltip("DeliverItem 퀘스트에서만 표시되는 진행도 (예: 12 / 20).")]
    [SerializeField] private TMP_Text _progressText;

    private void Awake()
    {
        if (_questManager == null || _panel == null || _titleText == null
            || _descriptionText == null || _progressText == null)
        {
            Debug.LogError($"[{nameof(QuestHudView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_panel == gameObject)
        {
            Debug.LogError($"[{nameof(QuestHudView)}] Panel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _questManager.ActiveQuestChanged += OnActiveQuestChanged;
        _questManager.ProgressChanged += OnProgressChanged;

        // 새 게임의 첫 퀘스트는 ActiveQuestChanged가 오지 않으므로 직접 1번 갱신함.
        Refresh();
    }

    private void OnDisable()
    {
        if (_questManager != null)
        {
            _questManager.ActiveQuestChanged -= OnActiveQuestChanged;
            _questManager.ProgressChanged -= OnProgressChanged;
        }
    }

    // 전달받은 퀘스트 대신 매니저의 현재 상태를 다시 읽어, HUD가 항상 매니저와 같은 상태를 보이게 함.
    private void OnActiveQuestChanged(QuestData _) => Refresh();
    private void OnProgressChanged(QuestData _) => RefreshProgress(_questManager.ActiveQuest);

    private void Refresh()
    {
        QuestData quest = _questManager.ActiveQuest;
        if (quest == null)
        {
            _panel.SetActive(false);
            return;
        }

        _titleText.SetText(quest.Title);

        _descriptionText.SetText(quest.Description);
        RefreshProgress(quest);
        _panel.SetActive(true);
    }

    private void RefreshProgress(QuestData quest)
    {
        bool showProgress = 
            quest != null && quest.ObjectiveType == QuestObjectiveType.DeliverItem;

        _progressText.gameObject.SetActive(showProgress);
        if (!showProgress) return;

        // 숫자 오버로드라 새 문자열을 만들지 않음.
        // {0}은 소수점 없이 표시됨.
        // float로 명시: 안 하면 SetText(ReadOnlySpan<char>, int, int)와 모호해짐.
        _progressText.SetText("{0} / {1}", (float)_questManager.GetProgress(), (float)quest.TargetAmount);
    }
}
