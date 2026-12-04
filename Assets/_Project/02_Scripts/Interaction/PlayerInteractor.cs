using System;
using UnityEngine;

/// <summary>
/// 플레이어 주변의 상호작용 대상을 감지하고, 상호작용 입력 시 선택된 대상과 상호작용을 실행하는 컴포넌트.
/// 대상의 HoldDuration이 0보다 크면 키를 누르고 있는 동안 진행도를 채운 뒤 실행함.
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

    // 홀드 중인 대상. 홀드 중이 아니면 null.
    private IInteractable _holdTarget;
    private float _holdElapsed;

    // 홀드를 시작한 시점의 필요 시간. 홀드 도중 값이 바뀌어도 영향을 받지 않도록 보관함.
    private float _holdDuration;

    /// <summary> 상호작용 대상이 바뀌었을 때 호출됨. 대상이 없어지면 null을 전달함. </summary>
    public event Action<IInteractable> CurrentTargetChanged;

    /// <summary> 홀드가 시작되면 true, 완료되거나 취소되면 false를 전달함. </summary>
    public event Action<bool> HoldStateChanged;

    /// <summary> 홀드 진행도(0~1)가 바뀔 때 호출됨. 홀드 중에만 호출됨. </summary>
    public event Action<float> HoldProgressChanged;

    /// <summary> 상호작용이 막혔고 플레이어에게 이유를 알려야 할 때 호출됨 (예: "곡괭이가 필요해."). </summary>
    public event Action<string> InteractionBlocked;

    /// <summary> 현재 선택된 상호작용 대상. 없거나 파괴되었으면 null. </summary>
    public IInteractable CurrentTarget => IsValid(_currentTarget) ? _currentTarget : null;

    /// <summary> 현재 홀드 상호작용을 진행 중인지 여부. </summary>
    public bool IsHolding => _holdTarget != null;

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
        _inputReader.InteractReleased += OnInteractReleased;

        // 활성화 직후 첫 Update에서 바로 감지하도록 타이머를 초기화함.
        _detectionTimer = 0f;
    }

    private void OnDisable()
    {
        _inputReader.InteractPressed -= OnInteractPressed;
        _inputReader.InteractReleased -= OnInteractReleased;

        // 대화 시작 등으로 비활성화되면 진행 중인 홀드를 취소하고 게이지를 숨김
        CancelHold();

        // 비활성화된 동안 안내 UI가 남아 있지 않도록 대상을 비움.
        SetCurrentTarget(null);
    }

    private void Update()
    {
        // 홀드는 매 프레임 진행해야 하므로, 감지 주기에 따라 return하는 아래 코드보다 먼저 처리함.
        UpdateHold(Time.deltaTime);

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
    /// 홀드 중인 대상에서 벗어나면 홀드를 취소함.
    /// </summary>
    private void SetCurrentTarget(IInteractable newTarget)
    {
        if (ReferenceEquals(_currentTarget, newTarget)) return;

        if (IsHolding && !ReferenceEquals(_holdTarget, newTarget))
            CancelHold();

        _currentTarget = newTarget;
        CurrentTargetChanged?.Invoke(_currentTarget);
    }

    private void OnInteractPressed()
    {
        // 이미 홀드 중이면 새 입력은 무시함.
        if (IsHolding) return;

        // 상호작용 도중 대상이 바뀌어도 영향을 받지 않도록 지역 변수에 담아 사용함.
        IInteractable target = _currentTarget;

        if (!IsValid(target)) return;
        if (!ValidateInteraction(target)) return;

        if (target.HoldDuration <= 0f)
        {
            target.Interact(this);
            return;
        }

        StartHold(target);
    }

    /// <summary>
    /// 대상과 상호작용할 수 있는지 확인하고, 막혔으며 이유가 있으면 InteractionBlocked를 발생시킴.
    /// </summary>
    private bool ValidateInteraction(IInteractable target)
    {
        if (target.CanInteract(this, out string blockedReason)) return true;

        if (!string.IsNullOrEmpty(blockedReason))
            InteractionBlocked?.Invoke(blockedReason);

        return false;
    }

    private void OnInteractReleased()
    {
        CancelHold();
    }

    private void StartHold(IInteractable target)
    {
        _holdTarget = target;
        _holdDuration = target.HoldDuration;
        _holdElapsed = 0f;

        HoldStateChanged?.Invoke(true);
        HoldProgressChanged?.Invoke(0f);
    }

    /// <summary>
    /// 경과 시간을 누적해 진행도를 알리고, 가득 차면 상호작용을 실행함.
    /// </summary>
    private void UpdateHold(float deltaTime)
    {
        if (!IsHolding) return;

        // 홀드 도중 대상이 파괴되거나 비활성화된 경우
        if (!IsValid(_holdTarget))
        {
            CancelHold();
            return;
        }

        _holdElapsed += deltaTime;
        float progress = Mathf.Clamp01(_holdElapsed / _holdDuration);
        HoldProgressChanged?.Invoke(progress);

        if (progress >= 1f)
            CompleteHold();
    }

    private void CompleteHold()
    {
        IInteractable target = _holdTarget;

        // Interact 안에서 대상이 비활성화되면 SetCurrentTarget -> CancelHold가 다시 호출될 수 있음.
        // 그때 이미 끝난 홀드를 또 처리하지 않도록 상태를 먼저 정리함.
        EndHold();

        // 홀드하는 동안 상황이 바뀌었을 수 있으므로 실행 직전에 다시 확인함.
        if (!IsValid(target)) return;
        if (!ValidateInteraction(target)) return;

        target.Interact(this);
    }

    private void CancelHold()
    {
        if (!IsHolding) return;

        EndHold();
    }

    /// <summary>
    /// 완료 및 취소 공통으로 홀드 상태를 초기화하고 종료를 알림.
    /// </summary>
    private void EndHold()
    {
        _holdTarget = null;
        _holdElapsed = 0f;
        _holdDuration = 0f;

        HoldStateChanged?.Invoke(false);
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
