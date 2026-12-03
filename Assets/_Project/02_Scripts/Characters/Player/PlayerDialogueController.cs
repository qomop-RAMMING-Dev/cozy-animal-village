using System;
using UnityEngine;

/// <summary>
/// 플레이어와 NPC 사이의 대화 세션을 관리하는 컴포넌트.
/// 대화 시작/종료, 진행 상태, 입력 모드 및 커서 전환을 담당하고, 화면 표시는 이벤트를 통해 UI에 맡김.
/// </summary>
[RequireComponent(typeof(PlayerInputReader))]
[RequireComponent(typeof(PlayerInteractor))]
[RequireComponent(typeof(DialogueInputReader))]
[DisallowMultipleComponent]
public class PlayerDialogueController : MonoBehaviour
{
    // 인사말이 없는 NPC에게 말을 걸었을 때 표시할 대체 대사.
    private const string FALLBACK_LINE = "...";

    [SerializeField] private CursorLockController _cursorLockController;

    private PlayerInputReader _playerInputReader;
    private PlayerInteractor _playerInteractor;
    private DialogueInputReader _dialogueInputReader;

    private NPC _currentNpc;
    private DialogueState _state = DialogueState.Idle;

    /// <summary> 대화가 시작되었을 때 호출됨. 대화 상대의 설정 데이터를 전달함. </summary>
    public event Action<NPCData> DialogueStarted;

    /// <summary> 표시할 NPC 대사가 바뀌었을 때 호출됨. </summary>
    public event Action<string> NpcLineChanged;

    /// <summary> 대화 진행 상태가 바뀌었을 때 호출됨. </summary>
    public event Action<DialogueState> StateChanged;

    /// <summary> 대화가 종료되었을 때 호출됨. </summary>
    public event Action DialogueEnded;

    public DialogueState State => _state;
    public bool IsInDialogue => _state != DialogueState.Idle;

    private void Awake()
    {
        _playerInputReader = GetComponent<PlayerInputReader>();
        _playerInteractor = GetComponent<PlayerInteractor>();
        _dialogueInputReader = GetComponent<DialogueInputReader>();

        // Inspector에서 체크를 깜빡해도 게임 시작 시 Dialogue 입력이 켜져 있지 않도록 보장함.
        _dialogueInputReader.enabled = false;

        if (_cursorLockController == null)
        {
            Debug.LogError($"[{nameof(PlayerDialogueController)}] CursorLockController가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _dialogueInputReader.CancelPressed += OnCancelPressed;
    }

    private void OnDisable()
    {
        _dialogueInputReader.CancelPressed -= OnCancelPressed;

        // 대화 도중 비활성화되면 플레이어가 조작 불가 상태로 남지 않도록 대화를 정리함.
        EndDialogue();
    }

    /// <summary>
    /// 지정한 NPC와 대화를 시작함. 이미 대화 중이거나 대상이 유효하지 않으면 false를 반환함.
    /// </summary>
    public bool StartDialogue(NPC npc)
    {
        if (!enabled || IsInDialogue) return false;

        if (npc == null || npc.Data == null)
        {
            Debug.LogWarning($"[{nameof(PlayerDialogueController)}] 대화 대상 NPC 또는 NPCData가 없습니다.", this);
            return false;
        }

        _currentNpc = npc;

        SetDialogueInputMode(true);
        _cursorLockController.UnlockCursor();

        DialogueStarted?.Invoke(npc.Data);
        NpcLineChanged?.Invoke(GetRandomGreeting(npc.Data));
        SetState(DialogueState.WaitingForInput);

        return true;
    }

    /// <summary>
    /// 플레이어가 입력한 메시지를 전송함. 입력 대기 상태가 아니거나 내용이 비어 있으면 무시하고 false를 반환함.
    /// </summary>
    public bool SubmitPlayerMessage(string message)
    {
        if (_state != DialogueState.WaitingForInput) return false;
        if (string.IsNullOrWhiteSpace(message)) return false;

        SetState(DialogueState.WaitingForResponse);
        RequestNpcReply(message.Trim());

        return true;
    }

    /// <summary>
    /// 진행 중인 대화를 종료하고 게임플레이 조작으로 복귀함. 대화 중이 아니면 아무것도 하지 않음.
    /// </summary>
    public void EndDialogue()
    {
        if (!IsInDialogue) return;

        _currentNpc = null;
        SetState(DialogueState.Idle);

        SetDialogueInputMode(false);

        // 컴포넌트 파괴 순서에 따라 커서 컨트롤러가 먼저 사라졌을 수 있음.
        if (_cursorLockController != null)
            _cursorLockController.LockCursor();

        DialogueEnded?.Invoke();
    }

    /// <summary>
    /// NPC에게 응답을 요청함.
    /// AI 연동 전까지는 인사말 중 하나를 즉시 응답으로 사용하며, 이후 비동기 AI 호출로 교체할 예정.
    /// </summary>
    private void RequestNpcReply(string playerMessage)
    {
        ReceiveNpcReply(GetRandomGreeting(_currentNpc.Data));
    }

    /// <summary>
    /// NPC의 응답을 받아 표시하고 다시 입력 대기 상태로 전환함.
    /// </summary>
    private void ReceiveNpcReply(string reply)
    {
        // 응답을 기다리는 동안 대화가 종료되었으면 늦게 도착한 응답은 버림.
        if (_state != DialogueState.WaitingForResponse) return;

        // 응답을 기다리는 동안 NPC가 파괴되거나 비활성화되었으면 대화를 종료함.
        if (_currentNpc == null || !_currentNpc.isActiveAndEnabled)
        {
            EndDialogue();
            return;
        }

        NpcLineChanged?.Invoke(reply);
        SetState(DialogueState.WaitingForInput);
    }

    /// <summary>
    /// 대화 입력 모드와 게임플레이 입력 모드를 전환함.
    /// </summary>
    private void SetDialogueInputMode(bool isDialogue)
    {
        // PlayerInputReader가 꺼지면 Gameplay 맵이 비활성화되어, 입력창에 타이핑해도 캐릭터가 움직이지 않음.
        _playerInputReader.enabled = !isDialogue;

        // PlayerInteractor가 꺼지면 OnDisable에서 대상이 비워져 상호작용 안내 UI도 함께 숨겨짐.
        _playerInteractor.enabled = !isDialogue;

        _dialogueInputReader.enabled = isDialogue;
    }

    private void SetState(DialogueState newState)
    {
        if (_state == newState) return;

        _state = newState;
        StateChanged?.Invoke(_state);
    }

    private void OnCancelPressed()
    {
        EndDialogue();
    }

    private static string GetRandomGreeting(NPCData data)
    {
        var greetings = data.Greetings;
        if (greetings.Count == 0) return FALLBACK_LINE;

        // Random.Range(int, int)는 최댓값을 포함하지 않으므로 Count를 그대로 사용함.
        return greetings[UnityEngine.Random.Range(0, greetings.Count)];
    }
}
