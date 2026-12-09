using UnityEngine;

/// <summary>
/// 시계 시각에 따른 조명 값 (해 색/밝기/고도, 환경광, 하늘 노출).
/// 모든 값은 시계 시각을 0~1로 나타낸 t로 읽음 (0 = 00:00, 0.5 = 12:00, 1 = 24:00)
/// 시간대 경계(10시, 17시 등)는 TimeSettings와 같은 위치에 키를 두어 맞춤.
/// </summary>
[CreateAssetMenu(fileName = "TimeOfDayLightingSettings", menuName = "CozyAnimalVillage/Systems/Time Of Day Lighting Settings")]
public class TimeOfDayLightingSettings : ScriptableObject
{
    [Header("Sun")]
    [Tooltip("해(밤에는 달빛) 색. 0과 1의 색을 같게 해야 자정에 끊기지 않음.")]
    [SerializeField] private Gradient _sunColor = new Gradient();

    [Tooltip("해 밝기 (Light.intensity)")]
    [SerializeField] private AnimationCurve _sunIntensity = AnimationCurve.Constant(0f, 1f, 1f);

    [Tooltip("해 고도 (도). 0 = 지평선, 90 = 머리 위. 밤에도 양수로 두면 달빛처럼 비춤.")]
    [SerializeField] private AnimationCurve _sunElevation = AnimationCurve.Constant(0f, 1f, 45f);

    [Tooltip("00시일 때 해의 방위각 (도). 하루 동안 여기서 360도 회전함.")]
    [SerializeField] private float _sunAzimuthOffset = -90f;

    [Header("Environment")]
    [Tooltip("환경광 색 (씬 Ambient 모드가 Color일 때 사용)")]
    [SerializeField] private Gradient _ambientColor = new Gradient();

    [Tooltip("스카이박스 노출 (Procedural 스카이박스의 _Exposure, 기본 1.3)")]
    [SerializeField] private AnimationCurve _skyboxExposure = AnimationCurve.Constant(0f, 1f, 1.3f);

    public Color GetSunColor(float t) => _sunColor.Evaluate(t);
    public float GetSunIntensity(float t) => _sunIntensity.Evaluate(t);
    public Color GetAmbientColor(float t) => _ambientColor.Evaluate(t);
    public float GetSkyboxExposure(float t) => _skyboxExposure.Evaluate(t);

    /// <summary> t 시각의 해 회전. 고도는 커브 값, 방위각은 하루 동안 일정한 속도로 360도 돎. </summary>
    public Quaternion GetSunRotation(float t)
    {
        float azimuth = _sunAzimuthOffset + t * 360f;
        return Quaternion.Euler(_sunElevation.Evaluate(t), azimuth, 0f);
    }
}
