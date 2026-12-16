using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 게임 중 Esc로 여는 일시정지 메뉴. 계속하기, 설정, 타이틀로, 게임 종료 버튼으로 구성됨.
/// 열려 있는 동안 Time.timeScale을 0으로 두어 게임 시계와 캐릭터를 멈추고, 플레이어 조작을 끄며 커서를 풂.
/// 여는 키는 Gameplay 맵의 Pause 액션이라 대화, 수면 메뉴, 디버그 패널처럼 조작이 꺼진 동안에는 열리지 않음.
/// 저장은 잠에서 깰 때만 하므로, 타이틀로 가거나 종료하기 전에 확인 창으로 알림.
/// </summary>
[DisallowMultipleComponent]
public class PauseMenuView : MonoBehaviour
{
    private const string TITLE_CONFIRM_MESSAGE = "타이틀로 돌아갈까요?\n마지막으로 잠든 뒤의 진행은 저장되지 않아요.";
    private const string QUIT_CONFIRM_MESSAGE = "게임을 종료할까요?\n마지막으로 잠든 뒤의 진행은 저장되지 않아요.";

    [Tooltip("타이틀로를 골랐을 때 불러올 씬 이름. Build Settings에 등록되어 있어야 함.")]
    [SerializeField] private string _titleSceneName = "Title";

    // Gameplay 맵은 메뉴가 열린 동안 꺼지므로, 닫는 키는 메뉴가 열린 동안에만 켜는 별도 액션으로 받음.
    // Button 타입이어야 함. Value 타입은 켜질 때 초기 상태 검사를 해서, 메뉴를 연 Esc 입력에 바로 닫혀 버림.
    [Tooltip("메뉴가 열려 있을 때 한 단계 뒤로 가는 키. 확인 창이면 확인 창을, 아니면 메뉴를 닫음.")]
    [SerializeField] private InputAction _backAction =
        new InputAction("PauseMenuBack", InputActionType.Button, "<Keyboard>/escape");

    [Tooltip("메뉴가 열린 동안에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _menuPanel;

    [Header("Main Buttons")]
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _titleButton;
    [SerializeField] private Button _quitButton;

    [Header("Confirm")]
    [Tooltip("타이틀로, 게임 종료를 눌렀을 때 띄우는 확인 창. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _confirmPanel;
    [SerializeField] private TMP_Text _confirmMessageText;
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;

    [Header("Settings")]
    [Tooltip("설정 버튼을 누르면 여는 SettingsView. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _settingsPanel;
    [SerializeField] private Button _settingsCloseButton;

    [Header("Player")]
    [Tooltip("플레이어의 PlayerInputReader. 같은 오브젝트의 PlayerInteractor도 함께 끔.")]
    [SerializeField] private PlayerInputReader _playerInputReader;
    [SerializeField] private CursorLockController _cursorLockController;

    private PlayerInteractor _playerInteractor;
    private float _timeScaleBeforePause = 1f;

    // 확인 창의 예를 눌렀을 때 종료할지(true), 타이틀로 갈지(false).
    private bool _isQuitPending;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        if (_menuPanel == null || _resumeButton == null || _settingsButton == null
            || _titleButton == null || _quitButton == null || _confirmPanel == null
            || _confirmMessageText == null || _confirmYesButton == null || _confirmNoButton == null
            || _settingsPanel == null || _settingsCloseButton == null
            || _playerInputReader == null || _cursorLockController == null)
        {
            Debug.LogError($"[{nameof(PauseMenuView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_menuPanel == gameObject || _confirmPanel == gameObject || _settingsPanel == gameObject)
        {
            Debug.LogError($"[{nameof(PauseMenuView)}] 패널은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(_titleSceneName))
            Debug.LogError($"[{nameof(PauseMenuView)}] '{_titleSceneName}' 씬을 불러올 수 없습니다. Build Settings를 확인하세요.", this);

        _playerInputReader.TryGetComponent(out _playerInteractor);
        HidePanels();
    }

    private void OnEnable()
    {
        _playerInputReader.PausePressed += Open;
        _backAction.performed += OnBackPerformed;

        _resumeButton.onClick.AddListener(Close);
        _settingsButton.onClick.AddListener(HandleSettingsClicked);
        _titleButton.onClick.AddListener(HandleTitleClicked);
        _quitButton.onClick.AddListener(HandleQuitClicked);
        _confirmYesButton.onClick.AddListener(HandleConfirmYesClicked);
        _confirmNoButton.onClick.AddListener(HandleConfirmNoClicked);
        _settingsCloseButton.onClick.AddListener(HandleSettingsCloseClicked);
    }

    private void OnDisable()
    {
        if (_playerInputReader != null)
            _playerInputReader.PausePressed -= Open;
        _backAction.performed -= OnBackPerformed;

        // 파괴 순서에 따라 버튼이 먼저 사라졌을 수 있음.
        if (_resumeButton != null)
            _resumeButton.onClick.RemoveListener(Close);
        if (_settingsButton != null)
            _settingsButton.onClick.RemoveListener(HandleSettingsClicked);
        if (_titleButton != null)
            _titleButton.onClick.RemoveListener(HandleTitleClicked);
        if (_quitButton != null)
            _quitButton.onClick.RemoveListener(HandleQuitClicked);
        if (_confirmYesButton != null)
            _confirmYesButton.onClick.RemoveListener(HandleConfirmYesClicked);
        if (_confirmNoButton != null)
            _confirmNoButton.onClick.RemoveListener(HandleConfirmNoClicked);
        if (_settingsCloseButton != null)
            _settingsCloseButton.onClick.RemoveListener(HandleSettingsCloseClicked);

        // 열린 채로 꺼지거나 씬이 바뀌어도 시간이 멈춘 채로, 조작이 꺼진 채로 남지 않도록 닫음.
        Close();
    }

    private void OnDestroy()
    {
        _backAction.Dispose();
    }

    /// <summary>
    /// 일시정지 메뉴를 엶. 이미 열려 있거나 다른 UI가 조작을 가져간 상태면 열지 않음.
    /// </summary>
    public void Open()
    {
        if (!enabled || IsOpen || !_playerInputReader.enabled) return;

        IsOpen = true;

        // 입력을 먼저 꺼야 함. 도구 휠을 연 채로 누르면 휠이 닫히며 커서를 잠그므로, 그 뒤에 커서를 풀어야 함.
        SetMenuInputMode(true);

        _timeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;

        _menuPanel.SetActive(true);
        _backAction.Enable();
    }

    /// <summary>
    /// 일시정지 메뉴를 닫고 게임을 이어 함. 열려 있지 않으면 아무것도 하지 않음.
    /// </summary>
    public void Close()
    {
        if (!IsOpen) return;

        IsOpen = false;
        _backAction.Disable();
        Time.timeScale = _timeScaleBeforePause;

        HidePanels();
        SetMenuInputMode(false);
    }

    private void OnBackPerformed(InputAction.CallbackContext context)
    {
        // 설정 화면의 키 변경은 Esc로 대기를 취소하므로, 설정이 열려 있으면 닫기 버튼으로만 닫음.
        if (_settingsPanel.activeSelf) return;

        if (_confirmPanel.activeSelf)
            SetPanelVisible(_confirmPanel, false);
        else
            Close();
    }

    private void HandleSettingsClicked()
    {
        SetPanelVisible(_settingsPanel, true);
    }

    private void HandleSettingsCloseClicked()
    {
        SetPanelVisible(_settingsPanel, false);
    }

    private void HandleTitleClicked()
    {
        ShowConfirm(isQuit: false);
    }

    private void HandleQuitClicked()
    {
        ShowConfirm(isQuit: true);
    }

    private void ShowConfirm(bool isQuit)
    {
        _isQuitPending = isQuit;
        _confirmMessageText.SetText(isQuit ? QUIT_CONFIRM_MESSAGE : TITLE_CONFIRM_MESSAGE);
        SetPanelVisible(_confirmPanel, true);
    }

    private void HandleConfirmNoClicked()
    {
        SetPanelVisible(_confirmPanel, false);
    }

    private void HandleConfirmYesClicked()
    {
        if (_isQuitPending)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        // timeScale은 씬이 바뀌어도 유지되므로 반드시 되돌린 뒤 불러옴.
        Close();
        SceneManager.LoadScene(_titleSceneName);
    }

    private void HidePanels()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (_menuPanel != null)
            _menuPanel.SetActive(false);
        if (_confirmPanel != null)
            _confirmPanel.SetActive(false);
        if (_settingsPanel != null)
            _settingsPanel.SetActive(false);
    }

    private void SetPanelVisible(GameObject panel, bool visible)
    {
        // 숨겨진 버튼이 선택된 채로 남지 않게 함.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        panel.SetActive(visible);
    }

    private void SetMenuInputMode(bool isMenu)
    {
        // 컴포넌트 파괴 순서에 따라 참조 대상이 먼저 사라졌을 수 있음.
        if (_playerInputReader != null)
            _playerInputReader.enabled = !isMenu;

        // PlayerInteractor가 꺼지면 OnDisable에서 대상이 비워져 상호작용 안내 UI도 함께 숨겨짐.
        if (_playerInteractor != null)
            _playerInteractor.enabled = !isMenu;

        if (_cursorLockController == null) return;

        if (isMenu)
            _cursorLockController.UnlockCursor();
        else
            _cursorLockController.LockCursor();
    }
}
