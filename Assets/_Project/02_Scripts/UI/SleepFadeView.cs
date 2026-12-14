using UnityEngine;

/// <summary>
/// 잠에서 깰 때 검은 화면에서 서서히 밝아지는 기상 연출을 표시하는 UI 컴포넌트.
/// SleepController.WokeUp을 받아 표시만 하며, 잠자기 흐름에는 관여하지 않음.
/// </summary>
public class SleepFadeView : MonoBehaviour
{
    [SerializeField] private SleepController _sleepController;

    [Tooltip("화면 전체를 덮는 검은 Image의 CanvasGroup. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private CanvasGroup _fadeGroup;

    [Tooltip("검은 화면에서 완전히 밝아질 때까지 걸리는 시간 (초).")]
    [SerializeField, Min(0.1f)] private float _fadeInDuration = 1.2f;

    private float _elapsed;

    private void Awake()
    {
        if (_sleepController == null || _fadeGroup == null)
        {
            Debug.LogError($"[{nameof(SleepFadeView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }
        
        // 페이드 대상이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_fadeGroup.gameObject == gameObject)
        {
            Debug.LogError($"[{nameof(SleepFadeView)}] Fade Group은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }
        
        // 페이드 중에도 버튼 클릭과 마우스 입력을 막지 않음.
        _fadeGroup.blocksRaycasts = false;
        _fadeGroup.interactable = false;

        Hide();
    }

    private void OnEnable()
    {
        _sleepController.WokeUp += HandleWokeUp;
    }

    private void OnDisable()
    {
        if (_sleepController != null)
            _sleepController.WokeUp -= HandleWokeUp;

        if (_fadeGroup != null)
            Hide();
    }

    private void Update()
    {
        if (!_fadeGroup.gameObject.activeSelf) return;

        _elapsed += Time.deltaTime;
        float progress = _elapsed / _fadeInDuration;

        if (progress >= 1f)
        {
            Hide();
            return;
        }

        _fadeGroup.alpha = 1f - progress;
    }

    private void HandleWokeUp()
    {
        _elapsed = 0f;
        _fadeGroup.alpha = 1f;
        _fadeGroup.gameObject.SetActive(true);
    }

    private void Hide()
    {
        _fadeGroup.alpha = 0f;
        _fadeGroup.gameObject.SetActive(false);
    }
}
