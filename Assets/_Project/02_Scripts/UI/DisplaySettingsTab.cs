using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 설정 화면의 화면 탭. 화면 모드, 해상도, 프레임 속도, 그래픽 품질을 GameSettings와 연결함.
/// 값을 바꾸면 GameSettings.ApplyToApplication으로 바로 적용함 (에디터에서는 화면 모드·해상도가 반영되지 않음).
/// </summary>
public class DisplaySettingsTab : MonoBehaviour
{
    private static readonly FullScreenMode[] SCREEN_MODES =
        { FullScreenMode.Windowed, FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen };

    private static readonly string[] SCREEN_MODE_LABELS = { "창 모드", "전체 화면", "전용 전체 화면" };

    private static readonly int[] FRAME_RATES = { 30, 60, 120, GameSettingsData.UNLIMITED_FRAME_RATE };

    [SerializeField] private TMP_Dropdown _screenModeDropdown;
    [SerializeField] private TMP_Dropdown _resolutionDropdown;
    [SerializeField] private TMP_Dropdown _frameRateDropdown;
    [SerializeField] private TMP_Dropdown _qualityDropdown;

    [Tooltip("표시 이름을 바꿀 Quality Level 이름 (Project Settings > Quality). Quality Labels와 순서가 같아야 함.")]
    [SerializeField] private string[] _qualityLevelNames = { "Mobile", "PC" };

    [Tooltip("Quality Level Names에 대응하는 표시 이름. 목록에 없는 레벨은 레벨 이름을 그대로 씀.")]
    [SerializeField] private string[] _qualityLabels = { "낮음", "높음" };

    // 해상도 드롭다운의 항목 순서와 같은 해상도 목록.
    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

    private void Awake()
    {
        if (_screenModeDropdown == null || _resolutionDropdown == null
            || _frameRateDropdown == null || _qualityDropdown == null)
        {
            Debug.LogError($"[{nameof(DisplaySettingsTab)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 해상도 외의 항목은 실행 중에 바뀌지 않으므로 한 번만 채움.
        SetOptions(_screenModeDropdown, SCREEN_MODE_LABELS);
        SetOptions(_frameRateDropdown, BuildFrameRateLabels());
        SetOptions(_qualityDropdown, BuildQualityLabels());
    }

    private void OnEnable()
    {
        // 모니터가 바뀌었을 수 있으므로 해상도 목록은 열 때마다 새로 만듦.
        BuildResolutionOptions();

        GameSettingsData settings = GameSettings.Current;
        _screenModeDropdown.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(SCREEN_MODES, settings.ScreenMode)));
        _resolutionDropdown.SetValueWithoutNotify(Mathf.Max(0, _resolutions.IndexOf(GetCurrentResolution())));
        _frameRateDropdown.SetValueWithoutNotify(Mathf.Max(0, System.Array.IndexOf(FRAME_RATES, settings.TargetFrameRate)));
        _qualityDropdown.SetValueWithoutNotify(
            settings.QualityLevel >= 0 ? settings.QualityLevel : QualitySettings.GetQualityLevel());

        _screenModeDropdown.onValueChanged.AddListener(HandleScreenModeChanged);
        _resolutionDropdown.onValueChanged.AddListener(HandleResolutionChanged);
        _frameRateDropdown.onValueChanged.AddListener(HandleFrameRateChanged);
        _qualityDropdown.onValueChanged.AddListener(HandleQualityChanged);
    }

    private void OnDisable()
    {
        _screenModeDropdown.onValueChanged.RemoveListener(HandleScreenModeChanged);
        _resolutionDropdown.onValueChanged.RemoveListener(HandleResolutionChanged);
        _frameRateDropdown.onValueChanged.RemoveListener(HandleFrameRateChanged);
        _qualityDropdown.onValueChanged.RemoveListener(HandleQualityChanged);
    }

    private void HandleScreenModeChanged(int index)
    {
        GameSettings.Current.ScreenMode = SCREEN_MODES[index];
        GameSettings.ApplyToApplication();
    }

    private void HandleResolutionChanged(int index)
    {
        GameSettings.Current.ResolutionWidth = _resolutions[index].x;
        GameSettings.Current.ResolutionHeight = _resolutions[index].y;
        GameSettings.ApplyToApplication();
    }

    private void HandleFrameRateChanged(int index)
    {
        GameSettings.Current.TargetFrameRate = FRAME_RATES[index];
        GameSettings.ApplyToApplication();
    }

    private void HandleQualityChanged(int index)
    {
        GameSettings.Current.QualityLevel = index;
        GameSettings.ApplyToApplication();
    }

    /// <summary>
    /// 모니터가 지원하는 해상도를 큰 순서로 채움. 주사율만 다른 항목은 하나로 합침.
    /// 지금 해상도가 목록에 없으면(창 크기를 직접 바꾼 경우 등) 맨 앞에 넣어 선택 상태를 유지함.
    /// </summary>
    private void BuildResolutionOptions()
    {
        _resolutions.Clear();
        foreach (Resolution resolution in Screen.resolutions)
        {
            var size = new Vector2Int(resolution.width, resolution.height);
            if (!_resolutions.Contains(size))
                _resolutions.Add(size);
        }

        // 너비가 같으면 높이로 비교해 큰 해상도가 위로 오게 함.
        _resolutions.Sort((a, b) => a.x != b.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));

        Vector2Int current = GetCurrentResolution();
        if (!_resolutions.Contains(current))
            _resolutions.Insert(0, current);

        var labels = new string[_resolutions.Count];
        for (int i = 0; i < _resolutions.Count; i++)
            labels[i] = $"{_resolutions[i].x} x {_resolutions[i].y}";

        SetOptions(_resolutionDropdown, labels);
    }

    // 저장된 해상도가 없으면(0) 지금 화면 크기를 현재 해상도로 봄.
    private static Vector2Int GetCurrentResolution()
    {
        GameSettingsData settings = GameSettings.Current;
        return settings.ResolutionWidth > 0
            ? new Vector2Int(settings.ResolutionWidth, settings.ResolutionHeight)
            : new Vector2Int(Screen.width, Screen.height);
    }

    private static string[] BuildFrameRateLabels()
    {
        var labels = new string[FRAME_RATES.Length];
        for (int i = 0; i < FRAME_RATES.Length; i++)
            labels[i] = FRAME_RATES[i] == GameSettingsData.UNLIMITED_FRAME_RATE ? "제한 없음" : FRAME_RATES[i].ToString();
        return labels;
    }

    // 실행 중에는 현재 플랫폼에서 제외된 Quality Level이 목록에서 빠지므로 인덱스가 아닌 이름으로 표시 이름을 찾음.
    private string[] BuildQualityLabels()
    {
        string[] names = QualitySettings.names;
        var labels = new string[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            int labelIndex = _qualityLevelNames != null ? System.Array.IndexOf(_qualityLevelNames, names[i]) : -1;
            labels[i] = labelIndex >= 0 && _qualityLabels != null && labelIndex < _qualityLabels.Length
                ? _qualityLabels[labelIndex]
                : names[i];
        }
        return labels;
    }

    private static void SetOptions(TMP_Dropdown dropdown, IList<string> labels)
    {
        dropdown.ClearOptions();
        var options = new List<TMP_Dropdown.OptionData>(labels.Count);
        foreach (string label in labels)
            options.Add(new TMP_Dropdown.OptionData(label));
        dropdown.AddOptions(options);
    }
}
