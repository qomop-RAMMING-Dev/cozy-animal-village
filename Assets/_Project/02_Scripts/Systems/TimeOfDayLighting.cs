using UnityEngine;

/// <summary>
/// 게임 시각에 맞춰 해 Light, 환경광, 스카이박스 노출을 바꾸는 컴포넌트.
/// 게임 분이 바뀔 때만 갱신하며, 잠자기 등으로 시간을 건너뛰면 그 시각의 조명으로 바로 바뀜.
/// </summary>
[DisallowMultipleComponent]
public class TimeOfDayLighting : MonoBehaviour
{
    private const float MINUTES_PER_CLOCK_DAY = 24f * 60f;

    // 문자열로 매번 찾지 않도록 셰이더 프로퍼티 ID를 한 번만 구해 둠.
    private static readonly int SKYBOX_EXPOSURE_ID = Shader.PropertyToID("_Exposure");

    [SerializeField] private TimeManager _timeManager;
    [SerializeField] private TimeOfDayLightingSettings _settings;
    [SerializeField] private Light _sun;

    // 에셋 원본이 바뀌지 않도록 만든 스카이박스 복사본.
    // 노출 값이 없는 스카이박스면 null.
    private Material _skyboxInstance;

    private void Awake()
    {
        if (_timeManager == null || _settings == null || _sun == null)
        {
            Debug.LogError($"[{nameof(TimeOfDayLighting)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        Material skybox = RenderSettings.skybox;
        if (skybox != null && skybox.HasProperty(SKYBOX_EXPOSURE_ID))
        {
            _skyboxInstance = new Material(skybox);
            RenderSettings.skybox = _skyboxInstance;
        }
    }

    private void OnEnable()
    {
        _timeManager.MinuteChanged += Apply;

        // 시작 시각(또는 꺼져 있던 동안 지난 시각)의 조명을 바로 반영함.
        Apply();
    }

    private void OnDisable()
    {
        _timeManager.MinuteChanged -= Apply;
    }

    private void OnDestroy()
    {
        // 복사본은 Awake에서 한 번만 만들므로, 파괴도 오브젝트가 사라질 때 한 번만 함.
        if (_skyboxInstance != null)
            Destroy(_skyboxInstance);
    }

    private void Apply()
    {
        // 시계 시각(0~1439분)을 0~1로 바꿈.
        // 예: 12:00 -> 0.5
        float t = _timeManager.Settings.ToClockMinutes(_timeManager.ElapsedMinutes) / MINUTES_PER_CLOCK_DAY;

        _sun.transform.rotation = _settings.GetSunRotation(t);
        _sun.color = _settings.GetSunColor(t);
        _sun.intensity = _settings.GetSunIntensity(t);

        // 씬 Ambient 모드가 Color(Flat)일 때만 화면에 반영됨.
        RenderSettings.ambientLight = _settings.GetAmbientColor(t);

        if (_skyboxInstance != null)
            _skyboxInstance.SetFloat(SKYBOX_EXPOSURE_ID, _settings.GetSkyboxExposure(t));
    }
}
