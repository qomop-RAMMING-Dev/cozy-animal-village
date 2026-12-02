using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// PlayerInputReader의 카메라 입력을 CinemachineOrbitalFollow의 회전 축 값으로 변환하는 컴포넌트.
/// 추적, 감속(Damping), 충돌 처리는 Cinemachine에 맡기고 입력 전달만 담당함.
/// </summary>
[RequireComponent(typeof(CinemachineOrbitalFollow))]
public class PlayerCameraInput : MonoBehaviour
{
    [Tooltip("카메라 입력을 읽어올 플레이어의 입력 컴포넌트")]
    [SerializeField] private PlayerInputReader _inputReader;

    [SerializeField] private CameraSettings _settings;

    private CinemachineOrbitalFollow _orbitalFollow;

    private void Awake()
    {
        _orbitalFollow = GetComponent<CinemachineOrbitalFollow>();

        if (_inputReader == null)
        {
            Debug.LogError($"[{nameof(PlayerCameraInput)}] PlayerInputReader가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        if (_settings == null)
        {
            Debug.LogError($"[{nameof(PlayerCameraInput)}] CameraSettings가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        // 커서가 잠겨 있지 않으면(UI 열림, 에디터 Esc, 창 포커스 이탈) 마우스 이동을 카메라 회전으로 사용하지 않음.
        if (Cursor.lockState != CursorLockMode.Locked) return;

        ApplyRotation(_inputReader.LookInput);
    }

    /// <summary>
    /// 마우스 이동량을 좌우(Yaw), 상하(Pitch) 축 값에 반영함.
    /// </summary>
    private void ApplyRotation(Vector2 lookInput)
    {
        // 마우스 delta는 이미 "이번 프레임 동안 움직인 양"이므로 Time.deltaTime을 곱하지 않음.
        // 곱하면 프레임레이트가 높을수록 회전이 느려지는 문제가 생김.
        float yawDelta = lookInput.x * _settings.HorizontalSensitivity;

        // VerticalAxis 값이 클수록 카메라가 위로 올라가 아래를 내려다봄.
        // 마우스를 위로 올리면(+y) 위를 바라보도록 하려면 카메라는 내려가야 하므로 부호를 뒤집음.
        float pitchDelta = -lookInput.y * _settings.VerticalSensitivity;
        if (_settings.InvertY)
            pitchDelta = -pitchDelta;

        // ClampValue: Wrap이 켜진 좌우 축은 -180~180 범위를 순환시키고,
        // Warp이 꺼진 상하 축은 Range 안으로 제한함.
        _orbitalFollow.HorizontalAxis.Value =
            _orbitalFollow.HorizontalAxis.ClampValue(
                _orbitalFollow.HorizontalAxis.Value + yawDelta);
        _orbitalFollow.VerticalAxis.Value =
            _orbitalFollow.VerticalAxis.ClampValue(
                _orbitalFollow.VerticalAxis.Value + pitchDelta);
    }
}
