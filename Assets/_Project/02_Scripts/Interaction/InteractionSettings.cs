using UnityEngine;

/// <summary>
/// 플레이어 상호작용 대상 감지 및 선택에 사용되는 설정 데이터.
/// 런타임 상태(현재 대사 등)는 저장하지 않고, 읽기 전용 프로퍼티로만 값을 제공함.
/// </summary>
[CreateAssetMenu(fileName = "InteractionSettings", menuName = "CozyAnimalVillage/Interaction/Interaction Settings")]
public class InteractionSettings : ScriptableObject
{
    [Header("Detection")]
    [Tooltip("상호작용 대상을 감지하는 반경 (m).")]
    [SerializeField, Min(0.1f)] private float _detectionRadius = 2f;

    [Tooltip("플레이어 정면 기준 좌우 허용 각도 (deg).")]
    [SerializeField, Range(1f, 180f)] private float _maxAngle = 60f;

    [Tooltip("대상 감지 주기 (초). 0이면 매 프레임 감지함.")]
    [SerializeField, Min(0f)] private float _detectionInterval = 0.1f;

    [Tooltip("상호작용 대상으로 감지할 레이어")]
    [SerializeField] private LayerMask _interactableLayer;

    [Header("Target Selection")]
    [Tooltip("대상 선택 시 각도의 비중. 클수록 거리보다 정면에 있는 대상을 우선함.")]
    [SerializeField, Min(0f)] private float _angleWeight = 1f;

    public float DetectionRadius => _detectionRadius;
    public float MaxAngle => _maxAngle;
    public float DetectionInterval => _detectionInterval;
    public LayerMask InteractableLayer => _interactableLayer;
    public float AngleWeight => _angleWeight;
}
