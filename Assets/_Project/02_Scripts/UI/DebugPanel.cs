using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 데모 시연용 디버그 패널. F1로 열고 닫음.
/// 열려 있는 동안 시계를 멈추고 플레이어 조작을 끄며 커서를 풂.
/// 대화, 수면 메뉴, 도구 휠, 일시정지 메뉴가 열려 있으면 열리지 않음 (커서 및 입력 상태를 서로 덮어쓰지 않게 함).
/// 개발 빌드와 에디터에서만 동작함.
/// </summary>
[DisallowMultipleComponent]
public class DebugPanel : MonoBehaviour
{
    private const int MINUTES_PER_HOUR = 60;

    [Tooltip("패널 열기/닫기 키. 게임 조작 입력 에셋과 따로 두어 대화 중 맵 전환의 영향을 받지 않음.")] [SerializeField]
    private InputAction _toggleAction =
        new InputAction("ToggleDebugPanel", binding: "<Keyboard>/f1");

    [Tooltip("실제로 보이고 숨겨지는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _panelRoot;

    [Header("Buttons")] 
    [SerializeField] private Button _raiseAffinityButton;
    [SerializeField] private Button _skipHourButton;
    [SerializeField] private Button _nextMorningButton;
    [SerializeField] private Button _completeQuestButton;

    [Header("Systems")] 
    [SerializeField] private AffinitySystem _affinitySystem;
    [SerializeField] private TimeManager _timeManager;
    [SerializeField] private SleepController _sleepController;
    [SerializeField] private QuestManager _questManager;

    [Header("Player")] 
    [SerializeField] private PlayerDialogueController _dialogueController;
    [SerializeField] private ToolWheelController _toolWheelController;
    [SerializeField] private CursorLockController _cursorLockController;

    [Tooltip("플레이어의 PlayerInputReader. 같은 오브젝트의 PlayerInteractor도 함께 끔.")]
    [SerializeField] private PlayerInputReader _playerInputReader;

    private PlayerInteractor _playerInteractor;
    
    public bool IsOpen { get; private set; }

    private void Awake()
    {
#if !DEBUG
        // 릴리스 빌드에서는 패널을 숨기고 아무 입력도 받지 않음.
        if (_panelRoot != null)
            _panelRoot.SetActive(false);
        enabled = false;
#else
        if (_panelRoot == null || _raiseAffinityButton == null
                               || _skipHourButton == null || _nextMorningButton == null
                               || _completeQuestButton == null || _affinitySystem == null
                               || _timeManager == null || _sleepController == null
                               || _questManager == null || _dialogueController == null
                               || _toolWheelController == null || _cursorLockController == null
                               || _playerInputReader == null)
        {
            Debug.LogError($"[{nameof(DebugPanel)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }
        
        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 키 입력과 버튼 구독이 끊어짐.
        if (_panelRoot == gameObject)
        {
            Debug.LogError($"[{nameof(DebugPanel)}] Panel Root는 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        _playerInputReader.TryGetComponent(out _playerInteractor);
        _panelRoot.SetActive(false);
#endif        
    }

    private void OnEnable()
    {
        _toggleAction.performed += OnTogglePerformed;
        _toggleAction.Enable();

        _raiseAffinityButton.onClick.AddListener(HandleRaiseAffinityClicked);

        _skipHourButton.onClick.AddListener(HandleSkipHourClicked);

        _nextMorningButton.onClick.AddListener(HandleNextMorningClicked);

        _completeQuestButton.onClick.AddListener(HandleCompleteQuestClicked);
    }

    private void OnDisable()
    {
        _toggleAction.performed -= OnTogglePerformed;
        _toggleAction.Disable();
        
        // 파괴 순서에 따라 버튼이 먼저 사라졌을 수 있음.
        if (_raiseAffinityButton != null)
            _raiseAffinityButton.onClick.RemoveListener(HandleRaiseAffinityClicked);
        if (_skipHourButton != null)
            _skipHourButton.onClick.RemoveListener(HandleSkipHourClicked);
        if (_nextMorningButton != null)
            _nextMorningButton.onClick.RemoveListener(HandleNextMorningClicked);
        if (_completeQuestButton != null)
            _completeQuestButton.onClick.RemoveListener(HandleCompleteQuestClicked);
        
        // 열린 채로 꺼지면 플레이어가 조작 불가 상태로, 시계가 멈춘 채로 남지 않도록 닫음.
        Close();
    }

    private void OnTogglePerformed(InputAction.CallbackContext context)
    {
        if (IsOpen)
            Close();
        else
            TryOpen();
    }

    private bool TryOpen()
    {
        // PlayerInputReader가 꺼져 있으면 일시정지 메뉴 등 다른 UI가 조작을 가져간 상태임.
        if (IsOpen || _dialogueController.IsInDialogue
                   || _sleepController.IsMenuOpen || _toolWheelController.IsOpen
                   || !_playerInputReader.enabled)
            return false;

        IsOpen = true;
        _panelRoot.SetActive(true);
        _timeManager.AddPause(this);
        SetPanelInputMode(true);
        return true;
    }

    private void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;

        if (_panelRoot != null)
            _panelRoot.SetActive(false);
        if (_timeManager != null)
            _timeManager.RemovePause(this);

        SetPanelInputMode(false);
    }

    private void SetPanelInputMode(bool isPanel)
    {
        if (_playerInputReader != null)
            _playerInputReader.enabled = !isPanel;
        
        // PlayerInteractor가 꺼지면 OnDisable에서 대상이 비워져 상호작용 안내 UI도 숨겨짐.
        if (_playerInteractor != null)
            _playerInteractor.enabled = !isPanel;

        if (_cursorLockController == null) return;

        if (isPanel)
            _cursorLockController.UnlockCursor();
        else
            _cursorLockController.LockCursor();
    }

    private void HandleRaiseAffinityClicked()
    {
#if DEBUG
        _affinitySystem.DebugRaiseToNextStage();
#endif        
    }
    
    // 시계가 멈춰 있어도 SkipForward는 동작함.
    // 02:00에 닿으면 자동 수면(저장 포함)으로 이어짐.
    private void HandleSkipHourClicked() => _timeManager.SkipForward(MINUTES_PER_HOUR);

    private void HandleNextMorningClicked() => _sleepController.SleepUntilNextMorning();

    private void HandleCompleteQuestClicked()
    {
#if DEBUG
        _questManager.DebugCompleteActiveQuest();
#endif        
    }
}
