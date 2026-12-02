using System;
using UnityEngine;

/// <summary>
/// 플레이어 주변의 상호작용 대상을 감지하고, 상호작용 입력 시 선택된 대상과 상호작용을 실행하는 컴포넌트.
/// 상호작용의 구체적인 내용은 IInteractable 구현체가 담당함.
/// </summary>
[RequireComponent(typeof(PlayerInputReader))]
public class PlayerInteractor : MonoBehaviour
{
    // 한 번의 감지에서 처리할 수 있는 최대 Collider 수. 초과분은 무시됨.
    private const int MAX_DETECTED_COLLIDERS = 16;

    // 이 값보다 가까운 대상은 방향을 계산할 수 없으므로 정면에 있는 것으로 간주함.
    private const float MIN_SQR_MAGNITUDE = 0.001f;

    [SerializeField] private InteractionSettings _settings;

    private PlayerInputReader _inputReader;
    private readonly Collider[] _detectedColliders = new Collider[MAX_DETECTED_COLLIDERS];

    private IInteractable _currentTarget;
    private float _detectionTimer;

    /// <summary> 상호작용 대상이 바뀌었을 때 호출됨. 대상이 없어지면 null을 전달함. </summary>
    public event Action<IInteractable> CurrentTargetChanged;

    /// <summary> 현재 선택된 상호작용 대상. 없거나 파괴되었으면 null. </summary>
    public IInteractable CurrentTarget => IsValid(_currentTarget) ? _currentTarget : null;

    private void Awake()
    {
        _inputReader = GetComponent<PlayerInputReader>();

        if (_settings == null)
        {
            Debug.LogError($"[{nameof(PlayerInteractor)}] InteractionSettings가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _inputReader.InteractPressed += OnInteractPressed;

        // 활성화 직후 첫 Update에서 바로 감지하도록 타이머를 초기화함.
        _detectionTimer = 0f;
    }

    private void OnDisable()
    {
        _inputReader.InteractPressed -= OnInteractPressed;

        // 비활성화된 동안 안내 UI가 남아 있지 않도록 대상을 비움.
        SetCurrentTarget(null);
    }

    private void Update()
    {
        _detectionTimer -= Time.deltaTime;
        if (_detectionTimer > 0f) return;

        _detectionTimer = _settings.DetectionInterval;
        SetCurrentTarget(FindBestTarget());
    }

    /// <summary>
    /// 감지 반경 및 정면 각도 안의 대상 중 점수가 가장 낮은(가깝고 정면에 가까운) 대상을 찾음.
    /// </summary>
    private IInteractable FindBestTarget()
    {
        Vector3 origin = transform.position;
        float radius = _settings.DetectionRadius;
        float maxAngle = _settings.MaxAngle;

        int count = Physics.OverlapSphereNonAlloc(
            origin,
            radius,
            _detectedColliders,
            _settings.InteractableLayer,
            QueryTriggerInteraction.Collide);

        IInteractable bestTarget = null;
        float bestScore = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (!_detectedColliders[i].TryGetComponent(out IInteractable candidate))
                continue;
            if (!IsValid(candidate)) continue;

            // 높이 차이는 무시하고 수평(xz) 방향만 비교함.
            // 키가 큰 동물이나 높은 곳에 있는 사물도 각도가 왜곡되지 않도록 하기 위함.
            Vector3 toTarget = candidate.InteractionPosition - origin;
            toTarget.y = 0f;

            float sqrDistance = toTarget.sqrMagnitude;
            float angle = sqrDistance < MIN_SQR_MAGNITUDE
                ? 0f : Vector3.Angle(transform.forward, toTarget);

            if (angle > maxAngle) continue;

            // 거리와 각도를 각각 0~1 범위로 정규화해 더함.
            // 값이 작을수록 "가깝고 정면에 있는" 대상이며, AngleWeight로 각도의 비중을 조절함.
            float distance = Mathf.Sqrt(sqrDistance);
            float score = distance / radius + angle / maxAngle * _settings.AngleWeight;

            if (score < bestScore)
            {
                bestScore = score;
                bestTarget = candidate;
            }
        }

        return bestTarget;
    }

    /// <summary>
    /// 대상이 바뀐 경우에만 갱신하고 이벤트를 발생시킴.
    /// </summary>
    private void SetCurrentTarget(IInteractable newTarget)
    {
        if (ReferenceEquals(_currentTarget, newTarget)) return;

        _currentTarget = newTarget;
        CurrentTargetChanged?.Invoke(_currentTarget);
    }

    private void OnInteractPressed()
    {
        // 상호작용 도중 대상이 바뀌어도 영향을 받지 않도록 지역 변수에 담아 사용함.
        IInteractable target = _currentTarget;

        if (!IsValid(target)) return;
        if (!target.CanInteract(this)) return;

        target.Interact(this);
    }

    /// <summary>
    /// 대상이 존재하고, 파괴되지 않았으며, 활성화 상태인지 확인함.
    /// </summary>
    private static bool IsValid(IInteractable target)
    {
        // 인터페이스 변수의 == null은 C# 참조 비교라서, 파괴된 Unity 오브젝트를 null로 판단하지 못함.
        // Behaviour로 변환한 뒤 Unity가 재정의한 == 연산자로 파괴 여부를 검사함.
        if (target is Behaviour behaviour)
            return behaviour != null && behaviour.isActiveAndEnabled;

        return target != null;
    }

    private void OnDrawGizmosSelected()
    {
        if (_settings == null) return;

        Vector3 origin = transform.position;
        float radius = _settings.DetectionRadius;

        // 감지 반경
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(origin, radius);

        // 정면 기준 좌우 허용 각도의 경계선
        Vector3 leftBoundary = Quaternion.Euler(0f, -_settings.MaxAngle, 0f) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0f, _settings.MaxAngle, 0f) * transform.forward;

        Gizmos.DrawLine(origin, origin + leftBoundary * radius);
        Gizmos.DrawLine(origin, origin + rightBoundary * radius);

        // 현재 선택된 대상
        IInteractable target = CurrentTarget;
        if (target != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(origin, target.InteractionPosition);
        }
    }
}
