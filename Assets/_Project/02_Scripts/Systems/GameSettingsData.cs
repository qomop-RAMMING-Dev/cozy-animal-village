using System;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// 설정 화면에서 바꾸는 값 묶음. settings.json에 그대로 저장됨.
/// 세이브(SaveData)와 달리 게임 진행과 무관하며, "처음부터"를 해도 지워지지 않음.
/// 옛 파일에 없는 필드는 기본값으로 읽히므로, 필드를 추가해도 기존 설정을 읽을 수 있음.
/// </summary>
public sealed class GameSettingsData
{
    public const float MIN_LOOK_SENSITIVITY = 1f;
    public const float MAX_LOOK_SENSITIVITY = 10f;
    public const float DEFAULT_LOOK_SENSITIVITY = 5f;
    public const int MAX_VOLUME = 10;

    /// <summary> 프레임 제한 없음. Application.targetFrameRate의 규칙과 같음. </summary>
    public const int UNLIMITED_FRAME_RATE = -1;

    // ---- 조작 ----

    /// <summary> 시점 감도 (1~10). 기본값 5일 때 CameraSettings의 감도를 그대로 씀. </summary>
    [JsonProperty("lookSensitivity")] public float LookSensitivity { get; set; } = DEFAULT_LOOK_SENSITIVITY;

    [JsonProperty("invertY")] public bool InvertY { get; set; }

    /// <summary> Input System의 SaveBindingOverridesAsJson 결과. 비어 있으면 기본 키를 씀. </summary>
    [JsonProperty("bindingOverrides")] public string BindingOverridesJson { get; set; }

    // ---- 화면 ----

    [JsonProperty("screenMode")] public FullScreenMode ScreenMode { get; set; } = FullScreenMode.FullScreenWindow;

    /// <summary> 해상도 너비. 0이면 해상도를 바꾸지 않고 현재 해상도를 유지함. </summary>
    [JsonProperty("resolutionWidth")] public int ResolutionWidth { get; set; }

    [JsonProperty("resolutionHeight")] public int ResolutionHeight { get; set; }

    [JsonProperty("targetFrameRate")] public int TargetFrameRate { get; set; } = 60;

    /// <summary> QualitySettings.names의 인덱스. -1이면 프로젝트 기본 품질을 그대로 씀. </summary>
    [JsonProperty("qualityLevel")] public int QualityLevel { get; set; } = -1;

    // ---- 사운드 ----

    [JsonProperty("masterVolume")] public int MasterVolume { get; set; } = MAX_VOLUME;

    [JsonProperty("bgmVolume")] public int BgmVolume { get; set; } = MAX_VOLUME;

    [JsonProperty("sfxVolume")] public int SfxVolume { get; set; } = MAX_VOLUME;

    /// <summary> 창이 비활성일 때도 게임(소리 포함)을 계속 실행할지 여부. </summary>
    [JsonProperty("runInBackground")] public bool RunInBackground { get; set; }

    /// <summary> CameraSettings의 기본 감도에 곱하는 배율. 기본값 5일 때 1배. </summary>
    [JsonIgnore] public float LookSensitivityScale => LookSensitivity / DEFAULT_LOOK_SENSITIVITY;

    /// <summary>
    /// 범위를 벗어난 값을 고침.
    /// settings.json은 사용자가 직접 고칠 수 있으므로 불러올 때마다 호출함.
    /// </summary>
    public void Sanitize()
    {
        LookSensitivity = Mathf.Clamp(LookSensitivity, MIN_LOOK_SENSITIVITY, MAX_LOOK_SENSITIVITY);

        if (!Enum.IsDefined(typeof(FullScreenMode), ScreenMode))
            ScreenMode = FullScreenMode.FullScreenWindow;

        if (ResolutionWidth <= 0 || ResolutionHeight <= 0)
        {
            ResolutionWidth = 0;
            ResolutionHeight = 0;
        }

        // 0은 플랫폼 기본값으로 동작해 "제한 없음"과 다르므로 제한 없음으로 통일함.
        if (TargetFrameRate <= 0)
            TargetFrameRate = UNLIMITED_FRAME_RATE;

        if (QualityLevel < -1 || QualityLevel >= QualitySettings.names.Length)
            QualityLevel = -1;

        MasterVolume = Mathf.Clamp(MasterVolume, 0, MAX_VOLUME);
        BgmVolume = Mathf.Clamp(BgmVolume, 0, MAX_VOLUME);
        SfxVolume = Mathf.Clamp(SfxVolume, 0, MAX_VOLUME);
    }
}
