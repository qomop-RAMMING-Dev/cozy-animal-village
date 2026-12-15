using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 타이틀 화면의 이어하기, 처음부터, 종료 버튼을 처리하는 UI 컴포넌트.
/// 세이브 파일이 없으면 이어하기를 숨기고, 처음부터는 세이브가 있을 때만 확인 창을 띄움.
/// 씬 사이에 값을 넘기지 않으며, 게임 씬의 SaveManager가 세이브 파일 유무로 이어하기와 새 게임을 구분함.
/// </summary>
public class TitleMenuView : MonoBehaviour
{
    [Tooltip("이어하기 또는 처음부터를 고르면 불러올 게임씬 이름. Build Settings에 등록되어 있어야 함.")]
    [SerializeField] private string _gameSceneName = "Village";

    [Header("Main Buttons")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _newGameButton;
    [SerializeField] private Button _quitButton;

    [Header("New Game Confirm")]
    [Tooltip("처음부터를 눌렀을 때 세이브 삭제를 확인하는 창. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _confirmPanel;
    [SerializeField] private Button _confirmYesButton;
    [SerializeField] private Button _confirmNoButton;

    [Header("Settings")] [Tooltip("설정 버튼을 누르면 여는 패널. 이 컴포넌트가 붙은 오브젝트나 그 부모이면 안 됨.")]
    [SerializeField] private GameObject _settingsPanel;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _settingsCloseButton;
    
    [Header("AI Chat")]
    [Tooltip("처음부터를 고르면 이전 세이브의 서버 대화 기록을 지우는 데 씀. 비어있으면 서버 기록은 남음 (게임 진행에는 영향 없음).")]
    [SerializeField] private AiChatSettings _aiChatSettings;

    // 씬을 불러오는 동안 버튼이 다시 눌려 중복으로 불러오지 않게 함.
    private bool _isLoading;

    private void Awake()
    {
        if (_continueButton == null || _newGameButton == null || _quitButton == null
            || _confirmPanel == null || _confirmYesButton == null || _confirmNoButton == null
            || _settingsPanel == null || _settingsButton == null || _settingsCloseButton == null)
        {
            Debug.LogError($"[{nameof(TitleMenuView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 버튼 구독이 끊어짐.
        if (_confirmPanel == gameObject || _settingsPanel == gameObject)
        {
            Debug.LogError($"[{nameof(TitleMenuView)}] 패널은 이 컴포넌트가 붙은 오브젝트와 달라야 합니다.", this);
            enabled = false;
            return;
        }

        // 씬 이름 오타나 Build Settings 누락을 버튼을 누르기 전에 알림.
        if (!Application.CanStreamedLevelBeLoaded(_gameSceneName))
            Debug.LogError($"[{nameof(TitleMenuView)}] '{_gameSceneName}' 씬을 불러올 수 없습니다. Build Settings를 확인하세요.", this);

        _confirmPanel.SetActive(false);
        _settingsPanel.SetActive(false);
    }

    private void OnEnable()
    {
        _continueButton.onClick.AddListener(HandleContinueClicked);
        _newGameButton.onClick.AddListener(HandleNewGameClicked);
        _quitButton.onClick.AddListener(HandleQuitClicked);
        _confirmYesButton.onClick.AddListener(HandleConfirmYesClicked);
        _confirmNoButton.onClick.AddListener(HandleConfirmNoClicked);
        _settingsButton.onClick.AddListener(HandleSettingsClicked);
        _settingsCloseButton.onClick.AddListener(HandleSettingsCloseClicked);

        // 숨김 버튼은 Layout Group이 건너뛰므로 남은 버튼이 빈칸 없이 붙음.
        _continueButton.gameObject.SetActive(SaveFile.Exists);
    }

    private void OnDisable()
    {
        // 파괴 순서에 따라 버튼이 먼저 사라졌을 수 있음.
        if (_continueButton != null)
            _continueButton.onClick.RemoveListener(HandleContinueClicked);
        if (_newGameButton != null)
            _newGameButton.onClick.RemoveListener(HandleNewGameClicked);
        if (_quitButton != null)
            _quitButton.onClick.RemoveListener(HandleQuitClicked);
        if (_confirmYesButton != null)
            _confirmYesButton.onClick.RemoveListener(HandleConfirmYesClicked);
        if (_confirmNoButton != null)
            _confirmNoButton.onClick.RemoveListener(HandleConfirmNoClicked);
        if (_settingsButton != null)
            _settingsButton.onClick.RemoveListener(HandleSettingsClicked);
        if (_settingsCloseButton != null)
            _settingsCloseButton.onClick.RemoveListener(HandleSettingsCloseClicked);
    }

    private void HandleContinueClicked()
    {
        LoadGameScene();
    }

    private void HandleNewGameClicked()
    {
        // 지울 세이브가 없으면 확인할 필요 없이 바로 시작함.
        if (SaveFile.Exists)
            SetPanelVisible(_confirmPanel, true);
        else
            LoadGameScene();
    }

    private void HandleConfirmYesClicked()
    {
        // 파일을 지우면 세이브 ID를 읽을 수 없으므로 먼저 읽어 둠.
        string oldSaveId = SaveFile.TryLoad(out SaveData oldData) ? oldData.SaveId : null;
        
        // 지우지 못한 채 시작하면 게임 씬이 이전 세이브를 불러오므로 진행하지 않음.
        if (!SaveFile.TryDelete())
        {
            SetPanelVisible(_confirmPanel, false);
            return;
        }

        if (_aiChatSettings != null && !string.IsNullOrWhiteSpace(oldSaveId))
            _ = DeleteServerMemoryAsync(new AiChatClient(_aiChatSettings), oldSaveId);

        LoadGameScene();
    }

    private void HandleConfirmNoClicked()
    {
        SetPanelVisible(_confirmPanel, false);
    }

    private void HandleSettingsClicked()
    {
        SetPanelVisible(_settingsPanel, true);
    }

    private void HandleSettingsCloseClicked()
    {
        SetPanelVisible(_settingsPanel, false);
    }

    private void HandleQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetPanelVisible(GameObject panel, bool visible)
    {
        // 숨겨진 버튼이 선택된 채로 남지 않게 함.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        panel.SetActive(visible);
    }

    private void LoadGameScene()
    {
        if (_isLoading) return;

        _isLoading = true;
        SceneManager.LoadScene(_gameSceneName);
    }

    private static async Awaitable DeleteServerMemoryAsync(AiChatClient client, string saveId)
    {
        try
        {
            await client.DeleteSaveAsync(saveId, CancellationToken.None);
        }
        catch (Exception e)
        {
            // 기다리지 않고 호출하므로 예상하지 못한 예외는 여기서 기록함.
            Debug.LogException(e);
        }
    }
}
