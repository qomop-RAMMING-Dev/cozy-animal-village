using System;
using UnityEngine;

/// <summary>
/// 지정한 퀘스트의 완료 여부에 따라 월드 오브젝트(다리, 차단벽, 이삿짐 상자)를 켜고 끄는 컴포넌트.
/// 완료 순간과 불러오기를 모두 ActiveQuestChanged 이벤트로 반영함.
/// </summary>
[DisallowMultipleComponent]
public class QuestActivator : MonoBehaviour
{
    [SerializeField] private QuestManager _questManager;

    [Tooltip("이 퀘스트를 완료하면 아래 오브젝트들의 상태가 바뀜.")]
    [SerializeField] private QuestData _quest;

    [Tooltip("퀘스트를 완료하면 켜지는 오브젝트(예: 다리, 이삿짐 상자).")]
    [SerializeField] private GameObject[] _showOnComplete = Array.Empty<GameObject>();

    [Tooltip("퀘스트를 완료하면 꺼지는 오브젝트(예: 차단벽).")]
    [SerializeField] private GameObject[] _hideOnComplete = Array.Empty<GameObject>();

    private void Awake()
    {
        if (_questManager == null || _quest == null)
        {
            Debug.LogError($"[{nameof(QuestActivator)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 자기 자신이나 부모를 끄면 이 컴포넌트도 꺼져서 이후 이벤트를 받지 못함.
        if (ContainsSelfOrParent(_showOnComplete) || ContainsSelfOrParent(_hideOnComplete))
        {
            Debug.LogError($"[{nameof(QuestActivator)}] 대상 목록에 자기 자신이나 부모 오브젝트가 있습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _questManager.ActiveQuestChanged += OnActiveQuestChanged;

        // 새 게임에서는 이벤트가 오지 않으므로, 씬에 놓인 상태와 상관없이 시작 상태를 맞춤.
        Apply();
    }

    private void OnDisable()
    {
        if (_questManager != null)
            _questManager.ActiveQuestChanged -= OnActiveQuestChanged;
    }

    // 완료 순간(CompleteActiveQuest)과 불러오기(Restore)가 모두 이 이벤트를 보냄.
    private void OnActiveQuestChanged(QuestData _) => Apply();

    private void Apply()
    {
        bool completed = _questManager.IsCompleted(_quest);
        SetActiveAll(_showOnComplete, completed);
        SetActiveAll(_hideOnComplete, !completed);
    }

    private static void SetActiveAll(GameObject[] targets, bool active)
    {
        foreach (GameObject target in targets)
        {
            if (target != null)
                target.SetActive(active);
        }
    }

    private bool ContainsSelfOrParent(GameObject[] targets)
    {
        foreach (GameObject target in targets)
        {
            // IsChildOf는 자기 자신일 때도 true를 반환함.
            if (target != null && transform.IsChildOf(target.transform))
                return true;
        }

        return false;
    }
}
