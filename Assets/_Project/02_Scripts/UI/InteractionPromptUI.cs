using TMPro;
using UnityEngine;

/// <summary>
/// PlayerInteractor가 선택한 상호작용 대상의 안내 문구를 화면에 표시하는 UI 컴포넌트.
/// 대상이 바뀔 때만 갱신하며, 대상 감지 로직은 포함하지 않음.
/// </summary>
public class InteractionPromptUI : MonoBehaviour
{
    [SerializeField] private PlayerInteractor _interactor;

    [Tooltip("대상이 있을 때만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _promptPanel;

    [Tooltip("상호작용 안내 문구(예: 대화하기)를 표시할 텍스트")]
    [SerializeField] private TMP_Text _promptText;

    [SerializeField] private PlayerInputReader _inputReader;

    [Tooltip("상호작용 키 이름(예: [F])을 표시할 텍스트")]
    [SerializeField] private TMP_Text _keyText;

    private void Awake()
    {
        if (_interactor == null || _promptPanel == null || _promptText == null
            || _inputReader == null || _keyText == null)
        {
            Debug.LogError($"[{nameof(InteractionPromptUI)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_promptPanel == gameObject)
        {
            Debug.LogError($"[{nameof(InteractionPromptUI)}] Prompt Panel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        _promptPanel.SetActive(false);
    }

    private void Start()
    {
        // PlayerInputReader.Awake에서 키 설정이 적용된 뒤이므로 Start에서 읽음. 게임 중에는 키가 바뀌지 않음.
        _keyText.SetText($"[{_inputReader.InteractKeyName}]");
    }

    private void OnEnable()
    {
        _interactor.CurrentTargetChanged += UpdatePrompt;

        // 구독하기 전에 이미 대상이 정해져 있었을 수 있으므로 현재 상태로 한 번 맞춰 줌.
        UpdatePrompt(_interactor.CurrentTarget);
    }

    private void OnDisable()
    {
        // 플레이어가 먼저 파괴된 경우에는 구독을 해제할 대상이 없음.
        if (_interactor != null)
            _interactor.CurrentTargetChanged -= UpdatePrompt;

        if (_promptPanel != null)
            _promptPanel.SetActive(false);
    }

    /// <summary>
    /// 대상 유무에 따라 패널을 표시하거나 숨기고, 표시할 때 문구를 갱신함.
    /// </summary>
    private void UpdatePrompt(IInteractable target)
    {
        if (target == null)
        {
            _promptPanel.SetActive(false);
            return;
        }

        _promptText.SetText(target.InteractionPrompt);
        _promptPanel.SetActive(true);
    }
}
