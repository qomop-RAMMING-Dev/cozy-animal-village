using UnityEngine;

/// <summary>
/// 플레이어 이동에 사용되는 설정 데이터.
/// 런타임 상태(현재 속도 등)는 저장하지 않고, 읽기 전용 프로퍼티로만 값을 제공함.
/// </summary>
[CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "CozyAnimalVillage/Player/Movement Settings")]
public class PlayerMovementSettings : ScriptableObject
{
    [Header("Speed")]
    [Tooltip("걷기 속도 (m/s)")]
    [SerializeField, Min(0f)] private float _walkSpeed = 3f;

    [Tooltip("달리기 속도 (m/s). 걷기 속도보다 작을 수 없음.")]
    [SerializeField, Min(0f)] private float _sprintSpeed = 5.5f;

    [Header("Acceleration")]
    [Tooltip("목표 속도까지 가속하는 정도 (m/s²)")]
    [SerializeField, Min(0.01f)] private float _acceleration = 12f;

    [Tooltip("입력이 없을 때 감속하는 정도 (m/s²)")]
    [SerializeField, Min(0.01f)] private float _deceleration = 16f;

    [Header("Rotation")]
    [Tooltip("이동 방향으로 회전하는 속도 (deg/s)")]
    [SerializeField, Min(0f)] private float _rotationSpeed = 720f;

    [Header("Gravity")]
    [Tooltip("중력 가속도의 크기 (m/s²). 방향(아래쪽)은 이동 컴포넌트에서 적용함.")]
    [SerializeField, Min(0f)] private float _gravity = 20f;

    [Tooltip("접지 상태에서 바닥에 붙어 있도록 유지하는 하향 속도 (m/s)")]
    [SerializeField, Min(0f)] private float _groundedStickSpeed = 2f;

    public float WalkSpeed => _walkSpeed;
    public float SprintSpeed => _sprintSpeed;
    public float Acceleration => _acceleration;
    public float Deceleration => _deceleration;
    public float RotationSpeed => _rotationSpeed;
    public float Gravity => _gravity;
    public float GroundedStickSpeed => _groundedStickSpeed;

    private void OnValidate()
    {
        // 달리기가 걷기보다 느려지는 잘못된 설정 방지
        if (_sprintSpeed < _walkSpeed)
            _sprintSpeed = _walkSpeed;
    }
}
