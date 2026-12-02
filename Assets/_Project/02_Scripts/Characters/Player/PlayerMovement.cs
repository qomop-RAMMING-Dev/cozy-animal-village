using UnityEngine;

/// <summary>
/// PlayerInputReader의 입력을 받아 CharacterController로 플레이어를 이동 및 회전시키는 컴포넌트.
/// 입력 읽기와 설정 데이터 보관은 담당하지 않음.
/// </summary>
[RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
public class PlayerMovement : MonoBehaviour
{
    // 이 값보다 작은 입력/방향 벡터는 "입력 없음"으로 간주함 (부동 소수점 오차 방지).
    private const float MIN_SQR_MAGNITUDE = 0.001f;

    [SerializeField] private PlayerMovementSettings _settings;

    [Tooltip("이동 방향의 기준이 되는 카메라. 비어 있으면 Camera.main을 사용함.")]
    [SerializeField] private Transform _cameraTransform;

    private CharacterController _characterController;
    private PlayerInputReader _inputReader;

    private Vector3 _horizontalVelocity;
    private float _verticalVelocity;

    /// <summary> 현재 수평 이동 속도(m/s). 애니메이션 연동 등에 사용. </summary>
    public float CurrentSpeed => _horizontalVelocity.magnitude;

    /// <summary> 마지막 Move 호출 기준 접지 여부. </summary>
    public bool IsGrounded => _characterController.isGrounded;

    /// <summary> 이동 입력이 있는 상태에서 달리기 키를 누르고 있는지 여부. </summary>
    public bool IsSprinting { get; private set; }

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _inputReader = GetComponent<PlayerInputReader>();

        if (_settings == null)
        {
            Debug.LogError($"[{nameof(PlayerMovement)}] PlayerMovementSettings가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        if (_cameraTransform == null && Camera.main != null)
            _cameraTransform = Camera.main.transform;

        if (_cameraTransform == null)
            Debug.LogWarning($"[{nameof(PlayerMovement)}] 카메라를 찾지 못해 월드 축 기준으로 이동합니다.", this);
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;

        // 대각선 입력(1,1)의 크기는 약 1.41이므로 1로 제한하여 대각선 이동이 더 빨라지지 않게 함.
        // ClampMagnitude는 1 미만의 아날로그 입력 크기는 그대로 유지함.
        Vector2 input =
            Vector2.ClampMagnitude(_inputReader.MoveInput, 1f);
        bool hasInput = input.sqrMagnitude > MIN_SQR_MAGNITUDE;

        IsSprinting = hasInput && _inputReader.IsSprintHeld;

        Vector3 moveDirection = GetCameraRelativeDirection(input);

        UpdateHorizontalVelocity(moveDirection, hasInput, deltaTime);
        ApplyGravity(deltaTime);
        RotateTowardsMoveDirection(moveDirection, hasInput, deltaTime);

        // 수평 및 수직 속도를 합쳐 프레임당 한 번만 Move를 호출함 (isGrounded 판정 일관성 유지).
        Vector3 velocity = _horizontalVelocity + Vector3.up * _verticalVelocity;
        _characterController.Move(velocity * deltaTime);
    }

    /// <summary>
    /// 2D 입력을 카메라가 바라보는 방향 기준의 수평(xz) 월드 방향으로 변환함.
    /// </summary>
    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (_cameraTransform == null)
            return new Vector3(input.x, 0f, input.y);

        // 카메라의 forward를 수평면(xz)에 투영함.
        // 카메라가 아래를 내려다보고 있어도 이동 방향이 땅속/하늘로 기울지 않도록 Y 성분을 제거하는 과정.
        Vector3 forward =
            Vector3.ProjectOnPlane(_cameraTransform.forward, Vector3.up);

        // 카메라가 정확히 수직으로 내려다보면 forward 투영 결과가 0이 되므로,
        // 이때는 카메라의 up(화면 위쪽)을 대신 전방으로 사용함.
        if (forward.sqrMagnitude < MIN_SQR_MAGNITUDE)
            forward = Vector3.ProjectOnPlane(_cameraTransform.up, Vector3.up);

        forward.Normalize();

        // 월드 up과 forward의 외적으로 forward에 수직인 오른쪽 방향을 구함 (up x forward = right)
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        // forward와 right는 서로 수직인 단위 벡터이므로, 결과 벡터의 크기는 입력 크기(최대 1)와 같음.
        return forward * input.y + Vector3.right * input.x;
    }

    /// <summary>
    /// 목표 속도를 향해 현재 수평 속도를 가속/감속시킴.
    /// </summary>
    private void UpdateHorizontalVelocity(Vector3 moveDirection, bool hasInput, float deltaTime)
    {
        float targetSpeed = IsSprinting ? _settings.SprintSpeed : _settings.WalkSpeed;
        Vector3 targetVelocity = moveDirection * targetSpeed;

        // 입력이 있으면 가속도, 없으면 감속도를 사용함.
        // MoveTowards는 한 프레임에 최대 (가속도 x deltaTime)만큼만 변화하므로 프레임레이트와 무관하게 일정한 가속이 됨.
        float rate = hasInput ? _settings.Acceleration : _settings.Deceleration;
        _horizontalVelocity =
            Vector3.MoveTowards(_horizontalVelocity, targetVelocity, rate * deltaTime);
    }

    /// <summary>
    /// 접지 상태에 따라 수직 속도를 갱신함.
    /// </summary>
    private void ApplyGravity (float deltaTime)
    {
        if (_characterController.isGrounded && _verticalVelocity < 0f)
        {
            // 접지 중에는 중력을 누적하지 않고 작은 하향 속도만 유지함.
            // 0으로 두면 내리막길에서 isGrounded가 깜빡이며 통통 튀는 현상이 생길 수 있음.
            _verticalVelocity = -_settings.GroundedStickSpeed;
            return;
        }

        _verticalVelocity -= _settings.Gravity * deltaTime;
    }

    /// <summary>
    /// 입력이 있을 때 이동 방향을 향해 일정한 각속도로 회전함.
    /// </summary>
    private void RotateTowardsMoveDirection(Vector3 moveDirection, bool hasInput, float deltaTime)
    {
        // 입력이 없으면 마지막으로 바라보던 방향을 유지함
        if (!hasInput) return;

        Quaternion targetRotation =
            Quaternion.LookRotation(moveDirection, Vector3.up);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            _settings.RotationSpeed * deltaTime);
    }
}
