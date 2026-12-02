using UnityEngine;

/// <summary>
/// 카메라 입력(회전, 줌)에 사용되는 설정 데이터.
/// 상하 각도 범위, 추적 거리 등 카메라 리그 값은 CinemachineOrbitalFollow에서 관리하며 여기에 두지 않음.
/// </summary>
[CreateAssetMenu(fileName = "CameraSettings", menuName = "CozyAnimalVillage/Camera/Camera Settings")]
public class CameraSettings : ScriptableObject
{
    [Header("Rotation")]
    [Tooltip("마우스 이동 1픽셀당 좌우 회전 각도 (deg)")]
    [SerializeField, Min(0f)] private float _horizontalSensitivity = 0.1f;

    [Tooltip("마우스 이동 1픽셀당 상하 회전 각도 (deg)")]
    [SerializeField, Min(0f)] private float _verticalSensitivity = 0.1f;

    [Tooltip("체크 시 마우스를 위로 올리면 카메라가 아래를 바라봄")]
    [SerializeField] private bool _invertY;

    [Header("Zoom")]
    [Tooltip("휠 한 칸당 카메라가 가까워지거나 멀어지는 거리 (m)")]
    [SerializeField, Min(0f)] private float _zoomStep = 1f;

    [Tooltip("목표 거리까지 도달하는 데 걸리는 대략적인 시간 (초). 0이면 거의 즉시 이동함.")]
    [SerializeField, Min(0f)] private float _zoomSmoothTime = 0.15f;

    public float HorizontalSensitivity => _horizontalSensitivity;
    public float VerticalSensitivity => _verticalSensitivity;
    public bool InvertY => _invertY;
    public float ZoomStep => _zoomStep;
    public float ZoomSmoothTime => _zoomSmoothTime;
}
