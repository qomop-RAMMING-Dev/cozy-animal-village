using UnityEngine;

/// <summary>
/// 카메라 입력(회전)에 사용되는 설정 데이터.
/// 상하 각도 범위, 추적 거리 등 카메라 리그 값은 CinemachineOrbitalFollow에서 관리하며 여기에 두지 않음.
/// </summary>
[CreateAssetMenu(fileName = "CameraSettings", menuName = "CozyAnimalVillage/Camera/Camera Settings")]
public class CameraSettings : ScriptableObject
{
    [Header("Rotation")]
    [Tooltip("마웅스 이동 1픽셀당 좌우 회전 각도 (deg)")]
    [SerializeField, Min(0f)] private float _horizontalSensitivity = 0.1f;

    [Tooltip("마우스 이동 1픽셀당 상하 회전 각도 (deg)")]
    [SerializeField, Min(0f)] private float _verticalSensitivity = 0.1f;

    [Tooltip("체크 시 마우스를 위로 올리면 카메라가 아래를 바라봄")]
    [SerializeField] private bool _invertY;

    public float HorizontalSensitivity => _horizontalSensitivity;
    public float VerticalSensitivity => _verticalSensitivity;
    public bool InvertY => _invertY;
}
