using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// PlayerInteractor의 홀드 진행도를 게이지로 표시하는 UI 컴포넌트.
/// 홀드 중에만 표시되며, 진행도가 바뀔 때만 채움 값을 갱신함.
/// </summary>
public class HoldGaugeView : MonoBehaviour
{
    [SerializeField] private PlayerInteractor _interactor;

    [Tooltip("홀드 중에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _gaugePanel;

    [Tooltip("진행도를 표시할 이미지. Image Type은 Filled여야 함.")]
    [SerializeField] private Image _fillImage;

    private void Awake()
    {
        if (_interactor == null || _gaugePanel == null || _fillImage == null)
        {
            Debug.LogError($"[{nameof(HoldGaugeView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_gaugePanel == gameObject)
        {
            Debug.LogError($"[{nameof(HoldGaugeView)}] Gauge Panel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        if (_fillImage.type != Image.Type.Filled)
            Debug.LogWarning($"[{nameof(HoldGaugeView)}] Fill Image의 Image Type이 Filled가 아니어서 진행도가 표시되지 않습니다.", this);

        _gaugePanel.SetActive(false);
    }

    private void OnEnable()
    {
        _interactor.HoldStateChanged += OnHoldStateChanged;
        _interactor.HoldProgressChanged += OnHoldProgressChanged;

        // 구독하기 전에 이미 홀드 중이었을 수 있으므로 현재 상태로 맞춰 줌.
        OnHoldStateChanged(_interactor.IsHolding);
    }

    private void OnDisable()
    {
        // 플레이어가 먼저 파괴된 경우에는 구독을 해제할 대상이 없음.
        if (_interactor != null)
        {
            _interactor.HoldStateChanged -= OnHoldStateChanged;
            _interactor.HoldProgressChanged -= OnHoldProgressChanged;
        }

        if (_gaugePanel != null)
            _gaugePanel.SetActive(false);
    }

    private void OnHoldStateChanged(bool isHolding)
    {
        // 새 홀드가 시작될 때 이전 진행도가 잠깐 보이지 않도록 비우고 표시함.
        if (isHolding)
            _fillImage.fillAmount = 0f;

        _gaugePanel.SetActive(isHolding);
    }

    private void OnHoldProgressChanged(float progress)
    {
        _fillImage.fillAmount = progress;
    }
}
