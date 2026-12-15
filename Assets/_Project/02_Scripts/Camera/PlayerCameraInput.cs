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

    // Radius가 0일 때 0으로 나누는 것을 방지하기 위한 최솟값.
    private const float MIN_RADIUS = 0.01f;

    // 휠 입력으로 정해진 목표 거리 배율. 실제 RadialAxis.Value는 이 값을 부드럽게 따라감.
    private float _targetRadialScale;

    // SmoothDamp가 프레임 간 속도를 기억하는 데 사용함.
    private float _radialScaleVelocity;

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

        // 시작 시점의 거리 배율을 목표값으로 사용해 첫 프레임에 카메라가 튀지 않게 함.
        _targetRadialScale = _orbitalFollow.RadialAxis.Value;
    }

    private void Update()
    {
        // 커서가 잠겨 있을 때만 입력을 반영함 (UI 열림, 에디터 Esc, 창 포커스 이탈 시 무시).
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            ApplyRotation(_inputReader.LookInput);
            UpdateZoomTarget(_inputReader.ZoomInput);
        }

        // 입력이 막혀도 이미 진행 중이던 줌 보간은 끝까지 진행함.
        SmoothZoom(Time.deltaTime);
    }

    /// <summary>
    /// 마우스 이동량을 좌우(Yaw), 상하(Pitch) 축 값에 반영함.
    /// </summary>
    private void ApplyRotation(Vector2 lookInput)
    {
        // 설정 화면의 시점 감도(기본 5 = 1배)를 CameraSettings의 기본 감도에 곱함.
        GameSettingsData userSettings = GameSettings.Current;
        float sensitivityScale = userSettings.LookSensitivityScale;

        // 마우스 delta는 이미 "이번 프레임 동안 움직인 양"이므로 Time.deltaTime을 곱하지 않음.
        // 곱하면 프레임레이트가 높을수록 회전이 느려지는 문제가 생김.
        float yawDelta = lookInput.x * _settings.HorizontalSensitivity * sensitivityScale;

        // VerticalAxis 값이 클수록 카메라가 위로 올라가 아래를 내려다봄.
        // 마우스를 위로 올리면(+y) 위를 바라보도록 하려면 카메라는 내려가야 하므로 부호를 뒤집음.
        float pitchDelta = -lookInput.y * _settings.VerticalSensitivity * sensitivityScale;
        if (userSettings.InvertY)
            pitchDelta = -pitchDelta;

        // ClampValue: Wrap이 켜진 좌우 축은 -180~180 범위를 순환시키고,
        // Wrap이 꺼진 상하 축은 Range 안으로 제한함.
        _orbitalFollow.HorizontalAxis.Value =
            _orbitalFollow.HorizontalAxis.ClampValue(
                _orbitalFollow.HorizontalAxis.Value + yawDelta);
        _orbitalFollow.VerticalAxis.Value =
            _orbitalFollow.VerticalAxis.ClampValue(
                _orbitalFollow.VerticalAxis.Value + pitchDelta);
    }

    /// <summary>
    /// 휠 입력 방향에 따라 목표 거리 배율을 갱신함.
    /// </summary>
    private void UpdateZoomTarget(float zoomInput)
    {
        if (Mathf.Approximately(zoomInput, 0f)) return;

        // 휠 값의 크기는 플랫폼/설정에 따라 다를 수 있어 방향(부호)만 사용함.
        // 휠을 위로 굴리면(+) 가까워져야 하므로 거리 배율을 줄임.
        float direction = Mathf.Sign(zoomInput);

        // Sphere 모드에서 실제 거리 = Radius x RadialAxis.Value 이므로,
        // 미터 단위 설정값을 Radius로 나누어 배율 단위로 변환함.
        float scaleStep = _settings.ZoomStep / Mathf.Max(_orbitalFollow.Radius, MIN_RADIUS);

        // ClampValue: Wrap이 꺼진 RadialAxis는 Range 안으로 제한됨 (최소/최대 줌 거리)
        _targetRadialScale =
            _orbitalFollow.RadialAxis.ClampValue(_targetRadialScale - direction * scaleStep);
    }

    /// <summary>
    /// 현재 거리 배율을 목표 배율로 부드럽게 이동시킴.
    /// </summary>
    private void SmoothZoom(float deltaTime)
    {
        _orbitalFollow.RadialAxis.Value = Mathf.SmoothDamp(
            _orbitalFollow.RadialAxis.Value,
            _targetRadialScale,
            ref _radialScaleVelocity,
            _settings.ZoomSmoothTime,
            Mathf.Infinity,
            deltaTime);
    }
}
