using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

/// <summary>
/// 플레이어와 NPC 사이의 대화 세션을 관리하는 컴포넌트.
/// 대화 시작/종료, 진행 상태, 입력 모드 및 커서 전환, AI 서버 응답 요청을 담당하고, 화면 표시는 이벤트를 통해 UI에 맡김.
/// </summary>
[RequireComponent(typeof(PlayerInputReader))]
[RequireComponent(typeof(PlayerInteractor))]
[RequireComponent(typeof(DialogueInputReader))]
[DisallowMultipleComponent]
public class PlayerDialogueController : MonoBehaviour
{
    // 인사말과 대체 대사가 모두 없는 NPC에게 표시할 대사.
    private const string FALLBACK_LINE = "...";

    [SerializeField] private CursorLockController _cursorLockController;

    [Header("AI Chat")]
    [Tooltip("비어 있으면 AI 서버를 호출하지 않고 NPC의 대체 대사만 보여줌.")]
    [SerializeField] private AiChatSettings _aiChatSettings;

    [Tooltip("AI 대화 요청에 들어갈 게임 상태를 제공함. AI Chat Settings가 있으면 필수.")]
    [SerializeField] private ChatContextProvider _chatContextProvider;

    private PlayerInputReader _playerInputReader;
    private PlayerInteractor _playerInteractor;
    private DialogueInputReader _dialogueInputReader;

    // AI 설정이 없거나 잘못되었으면 null이며, 이때는 대체 대사만 사용함.
    private AiChatClient _aiChatClient;

    // 진행 중인 AI 요청의 취소용. 대화가 끝나면 취소해서 늦게 온 응답이 다음 대화에 섞이지 않게 함.
    private CancellationTokenSource _replyCancellation;
    
    // 이어하기 후 서버에서 저장하지 않은 대화를 지웠는지 여부.
    // 성공할 때까지 AI 요청마다 먼저 다시 시도함.
    private bool _isMemoryRolledBack;

    private NPC _currentNpc;
    private DialogueState _state = DialogueState.Idle;

    /// <summary> 대화가 시작되었을 때 호출됨. 대화 상대의 설정 데이터를 전달함. </summary>
    public event Action<NPCData> DialogueStarted;

    /// <summary> 표시할 NPC 대사가 바뀌었을 때 호출됨. </summary>
    public event Action<string> NpcLineChanged;

    /// <summary> 대화 진행 상태가 바뀌었을 때 호출됨. </summary>
    public event Action<DialogueState> StateChanged;

    /// <summary> NPC의 감정이 정해졌을 때 호출됨. 평온이면 표시할 감정이 없다는 뜻. </summary>
    public event Action<NpcEmotion> EmotionChanged;

    /// <summary> 대화가 종료되었을 때 호출됨. </summary>
    public event Action DialogueEnded;

    public DialogueState State => _state;
    public bool IsInDialogue => _state != DialogueState.Idle;

    /// <summary> 대화 중인 NPC의 설정 데이터. 대화 중이 아니면 null. </summary>
    public NPCData CurrentNpcData => _currentNpc != null ? _currentNpc.Data : null;

    /// <summary> 대화 중인 NPC의 Transform. 대화 중이 아니면 null. </summary>
    public Transform CurrentNpcTransform => _currentNpc != null ? _currentNpc.transform : null;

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
            return;
        }

        InitializeAiChat();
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
    /// openingLine이 있으면 인사말 대신 첫 대사로 보여줌 (예: 퀘스트 완료 대사).
    /// </summary>
    public bool StartDialogue(NPC npc, string openingLine = null)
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
        NpcLineChanged?.Invoke(string.IsNullOrWhiteSpace(openingLine)
            ? GetRandomGreeting(npc.Data) : openingLine);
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

        // 응답은 나중에 도착하므로 기다리지 않고 바로 반환함. 결과는 ReceiveNpcReply에서 처리함.
        _ = RequestNpcReplyAsync(message.Trim());

        return true;
    }

    /// <summary>
    /// AI 응답이 아닌 NPC 대사를 감정과 함께 보여줌 (예: 선물 반응).
    /// 입력 대기 상태가 아니면 무시함.
    /// </summary>
    public void ShowNpcLine(string line, NpcEmotion emotion)
    {
        if (_state != DialogueState.WaitingForInput) return;
        
        NpcLineChanged?.Invoke(line);
        EmotionChanged?.Invoke(emotion);
    }

    /// <summary>
    /// 진행 중인 대화를 종료하고 게임플레이 조작으로 복귀함. 대화 중이 아니면 아무것도 하지 않음.
    /// </summary>
    public void EndDialogue()
    {
        if (!IsInDialogue) return;

        CancelPendingReply();
        RequestMemorySummary(_currentNpc);
        _currentNpc = null;
        SetState(DialogueState.Idle);

        SetDialogueInputMode(false);

        // 컴포넌트 파괴 순서에 따라 커서 컨트롤러가 먼저 사라졌을 수 있음.
        if (_cursorLockController != null)
            _cursorLockController.LockCursor();

        DialogueEnded?.Invoke();
    }

    /// <summary>
    /// AI 설정을 확인하고 서버 클라이언트를 만듦. 설정이 없으면 대체 대사만 쓰는 모드로 동작함.
    /// </summary>
    private void InitializeAiChat()
    {
        if (_aiChatSettings == null) return;

        if (_chatContextProvider == null)
        {
            Debug.LogWarning($"[{nameof(PlayerDialogueController)}] ChatContextProvider가 없어 AI 대화를 사용하지 않습니다.", this);
            return;
        }

        _aiChatClient = new AiChatClient(_aiChatSettings);
    }

    /// <summary>
    /// NPC에게 응답을 요청함. AI 대화를 쓰는 NPC는 서버를 호출하고, 실패하면 대체 대사를 보여줌.
    /// </summary>
    private async Awaitable RequestNpcReplyAsync(string playerMessage)
    {
        NPCData npcData = _currentNpc.Data;

        if (_aiChatClient == null || !npcData.UsesAiChat)
        {
            // 고정 대사 주민은 태도에 맞는 대사로, 나머지는 대체 대사로 답함.
            string line = _currentNpc.TryGetComponent(out ScriptedNpc scriptedNpc)
                ? scriptedNpc.GetLine()
                : null;
            
            ReceiveNpcReply(line ?? GetFallbackLine(npcData));
            return;
        }

        CancelPendingReply();
        _replyCancellation = new CancellationTokenSource();
        CancellationToken token = _replyCancellation.Token;

        string reply;
        NpcEmotion emotion = NpcEmotion.Calm; // 실패 시 대체 대사에는 감정이 없음.

        try
        {
            if (!_isMemoryRolledBack)
            {
                // 되돌리기가 성공하기 전에는 /chat을 보내지 않으므로, 다시 보내도 이번 판의 대화는 지워지지 않음.
                RollbackRequest rollback = _chatContextProvider.CreateRollbackRequest();
                _isMemoryRolledBack = rollback == null || await _aiChatClient.RollbackAsync(rollback, token);
            }
            
            // 지난 판의 저장하지 않은 대화가 기억에 섞이지 않도록, 지우기 전에는 AI를 부르지 않음.
            ChatResult result = _isMemoryRolledBack
                ? await _aiChatClient.SendAsync(_chatContextProvider.CreateRequest(npcData, playerMessage), token)
                : ChatResult.Failure("저장하지 않은 대화 기록을 지우지 못함.");

            if (result.IsSuccess)
            {
                reply = result.Dialogue;
                emotion = result.Emotion;
            }
            else
            {
                Debug.LogWarning($"[{nameof(PlayerDialogueController)}] AI 응답 실패, 대체 대사 사용: {result.Error}", this);
                reply = GetFallbackLine(npcData);
            }
        }
        catch (OperationCanceledException)
        {
            // 응답을 기다리는 동안 대화가 끝남. 결과를 버림.
            return;
        }
        catch (Exception e)
        {
            // fire-and-forget으로 호출되므로, 예상하지 못한 예외도 여기서 기록하고 대화가 멈추지 않게 함.
            Debug.LogException(e, this);
            reply = GetFallbackLine(npcData);
        }

        ReceiveNpcReply(reply, emotion);
    }

    private void CancelPendingReply()
    {
        if (_replyCancellation == null) return;

        _replyCancellation.Cancel();
        _replyCancellation.Dispose();
        _replyCancellation = null;
    }

    /// <summary>
    /// 끝난 대화를 서버가 장기 기억으로 정리하도록 요청함.
    /// 결과를 기다리지 않음.
    /// </summary>
    private void RequestMemorySummary(NPC npc)
    {
        // 되돌리기 전이면 이번 판에서 보낸 대화가 없고, 지난 판의 대화가 기억에 섞일 수 있어 보내지 않음.
        if (_aiChatClient == null || !_isMemoryRolledBack) return;
        
        // 씬이 정리될 때는 NPC나 ChatContextProvider가 먼저 파괴되었을 수 있음.
        if (npc == null || npc.Data == null || !npc.Data.UsesAiChat || _chatContextProvider == null) return;
        
        // 요청은 지금 만들어서 SaveId를 고정함.
        // 응답을 기다리는 동안 세이브가 바뀌어도 안전함.
        _ = SendDialogueEndAsync(_chatContextProvider.CreateDialogueEndRequest(npc.Data));
    }

    private async Awaitable SendDialogueEndAsync(DialogueEndRequest request)
    {
        try
        {
            // 대화가 끝난 뒤 보내는 요청이라 취소하지 않음.
            // 실패하면 다음 대화 종료 때 함께 정리됨.
            await _aiChatClient.EndDialogueAsync(request, CancellationToken.None);
        }
        catch (Exception e)
        {
            // 결과를 기다리지 않고 보내므로, 예외를 여기서 기록하지 않으면 그대로 사라짐.
            Debug.LogException(e, this);
        }
    }

    /// <summary>
    /// NPC의 응답을 받아 표시하고 다시 입력 대기 상태로 전환함.
    /// </summary>
    private void ReceiveNpcReply(string reply, NpcEmotion emotion = NpcEmotion.Calm)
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
        EmotionChanged?.Invoke(emotion);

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
        return GetRandomLine(data.Greetings);
    }

    /// <summary>
    /// AI 응답 대신 보여줄 대사. 대체 대사가 없으면 인사말을 사용함.
    /// </summary>
    private static string GetFallbackLine(NPCData data)
    {
        return data.FallbackLines.Count > 0
            ? GetRandomLine(data.FallbackLines)
            : GetRandomLine(data.Greetings);
    }

    /// <summary>
    /// 목록에서 대사 하나를 무작위로 고름.
    /// 목록이 비어 있으면 "..."을 반환함.
    /// </summary>
    public static string GetRandomLine(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return FALLBACK_LINE;

        // Random.Range(int, int)는 최댓값을 포함하지 않으므로 Count를 그대로 사용함.
        return lines[UnityEngine.Random.Range(0, lines.Count)];
    }
}
