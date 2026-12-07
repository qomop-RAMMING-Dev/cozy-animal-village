using TMPro;
using UnityEngine;

/// <summary>
/// "곡괭이가 필요해" 같은 짧은 안내 문구를 일정 시간 동안 표시하는 UI 컴포넌트.
/// 현재는 PlayerInteractor의 상호작용 막힘 안내를 표시하며, 다른 기능에서도 Show()로 사용할 수 있음.
/// </summary>
public class NotificationView : MonoBehaviour
{
    [SerializeField] private PlayerInteractor _interactor;

    [Tooltip("안내 중에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _notificationPanel;

    [SerializeField] private TMP_Text _messageText;

    [Tooltip("안내 문구를 표시하는 시간 (초)")]
    [SerializeField, Min(0.1f)] private float _displayDuration = 1.5f;

    private float _hideTimer;

    private void Awake()
    {
        if (_interactor == null || _notificationPanel == null || _messageText == null)
        {
            Debug.LogError($"[{nameof(NotificationView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_notificationPanel == gameObject)
        {
            Debug.LogError($"[{nameof(NotificationView)}] Notification Panel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        _notificationPanel.SetActive(false);
    }

    private void OnEnable()
    {
        _interactor.InteractionBlocked += Show;
    }

    private void OnDisable()
    {
        // 플레이어가 먼저 파괴된 경우에는 구독을 해제할 대상이 없음.
        if (_interactor != null)
            _interactor.InteractionBlocked -= Show;

        if (_notificationPanel != null)
            _notificationPanel.SetActive(false);
    }

    private void Update()
    {
        if (!_notificationPanel.activeSelf) return;

        _hideTimer -= Time.deltaTime;
        if (_hideTimer <= 0f)
            _notificationPanel.SetActive(false);
    }

    /// <summary>
    /// 안내 문구를 표시함. 이미 표시 중이면 문구를 바꾸고 표시 시간을 처음부터 다시 셈.
    /// </summary>
    public void Show(string message)
    {
        // 비활성 상태에서 표시하면 Update가 돌지 않아 패널이 사라지지 않음.
        if (!isActiveAndEnabled) return;
        if (string.IsNullOrEmpty(message)) return;

        _messageText.SetText(message);
        _hideTimer = _displayDuration;
        _notificationPanel.SetActive(true);
    }
}
