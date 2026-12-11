using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// PlayerDialogueController의 대화 상태를 화면에 표시하고, 플레이어의 입력을 컨트롤러에 전달하는 UI 컴포넌트.
/// 대화 진행 로직은 포함하지 않으며, 컨트롤러의 이벤트를 받아 갱신함.
/// </summary>
public class DialogueUI : MonoBehaviour
{
    // NPC 응답을 기다리는 동안 대사 자리에 보여줄 문구.
    private const string THINKING_TEXT = "생각 중...";

    [SerializeField] private PlayerDialogueController _controller;

    [Tooltip("대화 중에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _dialoguePanel;

    [SerializeField] private TMP_Text _npcNameText;
    [SerializeField] private TMP_Text _npcLineText;
    [SerializeField] private TMP_InputField _inputField;

    // 입력창 포커스를 이번 프레임의 입력 처리가 끝난 뒤에 주기 위한 요청 플래그.
    private bool _isFocusRequested;

    // 대화 시작 키(F)의 문자 입력이 입력창에 들어가지 않도록, 눌린 키가 떼어질 때까지 포커스를 미룸.
    private bool _isWaitingForKeyRelease;

    // 이 컴포넌트가 바꾸기 전의 IME 설정. 파괴될 때 원래대로 되돌리기 위해 보관함.
    private IMECompositionMode _previousImeMode;

    private void Awake()
    {
        if (_controller == null || _dialoguePanel == null || 
            _npcNameText == null || _npcLineText == null || _inputField == null)
        {
            Debug.LogError($"[{nameof(DialogueUI)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_dialoguePanel == gameObject)
        {
            Debug.LogError($"[{nameof(DialogueUI)}] Dialogue Panel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        _dialoguePanel.SetActive(false);

        // 게임플레이 중에는 IME를 꺼서, 이동 및 상호작용 키가 한글 조합(예: F -> ㄹ)으로 남지 않게 함.
        // 입력창이 활성화되면 TMP_InputField가 IME를 다시 켬.
        _previousImeMode = Input.imeCompositionMode;
        Input.imeCompositionMode = IMECompositionMode.Off;
    }

    private void OnEnable()
    {
        _controller.DialogueStarted += HandleDialogueStarted;
        _controller.NpcLineChanged += HandleNpcLineChanged;
        _controller.StateChanged += HandleStateChanged;
        _controller.DialogueEnded += HandleDialogueEnded;

        _inputField.onSubmit.AddListener(HandleInputSubmitted);
    }

    private void OnDisable()
    {
        // 플레이어가 먼저 파괴된 경우에는 구독을 해제할 대상이 없음.
        if (_controller != null)
        {
            _controller.DialogueStarted -= HandleDialogueStarted;
            _controller.NpcLineChanged -= HandleNpcLineChanged;
            _controller.StateChanged -= HandleStateChanged;
            _controller.DialogueEnded -= HandleDialogueEnded;
        }

        if (_inputField != null)
            _inputField.onSubmit.RemoveListener(HandleInputSubmitted);

        if (_dialoguePanel != null)
            _dialoguePanel.SetActive(false);

        _isFocusRequested = false;
        _isWaitingForKeyRelease = false;
    }

    private void OnDestroy()
    {
        // IME 설정은 게임 전체에 적용되므로, 씬 전환이나 Play Mode 종료 시 원래 값으로 되돌림.
        Input.imeCompositionMode = _previousImeMode;
    }

    private void LateUpdate()
    {
        if (!_isFocusRequested) return;
        
        // 대화를 시작한 키가 아직 눌려 있으면 다음 프레임에 다시 확인함.
        if (_isWaitingForKeyRelease)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.isPressed) return;

            _isWaitingForKeyRelease = false;
        }

        _isFocusRequested = false;

        // 요청 이후 대화가 끝났거나 응답 대기로 바뀌었을 수 있으므로 다시 확인함.
        if (!_dialoguePanel.activeInHierarchy || !_inputField.interactable) return;

        _inputField.Select();
        _inputField.ActivateInputField();
    }

    private void HandleDialogueStarted(NPCData data)
    {
        _npcNameText.SetText(data.DisplayName);
        _npcLineText.SetText(string.Empty);
        _inputField.text = string.Empty;

        _isWaitingForKeyRelease = true;
        _dialoguePanel.SetActive(true);
    }

    private void HandleNpcLineChanged(string line)
    {
        _npcLineText.SetText(line);

        // 선물 버튼을 눌러 잃은 입력창 포커스를 되돌림.
        _isFocusRequested = true;
    }

    private void HandleStateChanged(DialogueState state)
    {
        // 응답을 기다리는 동안에는 입력과 전송을 막음.
        bool canInput = state == DialogueState.WaitingForInput;
        _inputField.interactable = canInput;

        if (canInput)
            _isFocusRequested = true;
        else if (state == DialogueState.WaitingForResponse)
            _npcLineText.SetText(THINKING_TEXT);
    }

    private void HandleDialogueEnded()
    {
        _inputField.DeactivateInputField();
        _inputField.text = string.Empty;

        // TMP는 비활성화 시 IME를 Auto로 되돌리므로, 게임플레이 복귀 시 다시 끔.
        Input.imeCompositionMode = IMECompositionMode.Off;

        _dialoguePanel.SetActive(false);
        _isFocusRequested = false;
        _isWaitingForKeyRelease = false;
    }

    private void HandleInputSubmitted(string text)
    {
        // 전송에 성공했을 때만 입력 내용을 비움.
        // 빈 입력 등으로 무시된 경우에는 포커스만 되돌림.
        if (_controller.SubmitPlayerMessage(text))
            _inputField.text = string.Empty;

        // Enter로 전송하면 입력창이 포커스를 잃으므로 다시 포커스를 요청함.
        _isFocusRequested = true;
    }
}
