using UnityEngine;

/// <summary>
/// 대화하는 동안 게임 시계를 멈추는 연결 컴포넌트.
/// 대화 중에도 시간이 흐르게 바꾸려면 이 컴포넌트를 제거하거나 비활성화하면 됨.
/// </summary>
[DisallowMultipleComponent]
public class DialogueTimePause : MonoBehaviour
{
    [SerializeField] private PlayerDialogueController _dialogueController;
    [SerializeField] private TimeManager _timeManager;

    private void Awake()
    {
        if (_dialogueController == null || _timeManager == null)
        {
            Debug.LogError($"[{nameof(DialogueTimePause)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _dialogueController.DialogueStarted += OnDialogueStarted;
        _dialogueController.DialogueEnded += OnDialogueEnded;

        // 대화 도중에 켜진 경우에도 현재 상태에 맞춰 시계를 멈춤.
        if (_dialogueController.IsInDialogue)
            _timeManager.AddPause(this);
    }

    private void OnDisable()
    {
        if (_dialogueController != null)
        {
            _dialogueController.DialogueStarted -= OnDialogueStarted;
            _dialogueController.DialogueEnded -= OnDialogueEnded;
        }

        // 대화 도중 꺼지더라도 시계가 멈춘 채로 남지 않도록 이 컴포넌트의 정지 요청을 해제함.
        if (_timeManager != null)
            _timeManager.RemovePause(this);
    }

    private void OnDialogueStarted(NPCData npcData)
    {
        _timeManager.AddPause(this);
    }

    private void OnDialogueEnded()
    {
        _timeManager.RemovePause(this);
    }
}
