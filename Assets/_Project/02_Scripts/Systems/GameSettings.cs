using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 현재 설정 값을 들고 있고, 화면·프레임·품질처럼 Unity 전역에 걸리는 설정을 적용하는 클래스.
/// 어느 씬에서 시작해도 설정이 적용되도록 첫 씬을 불러오기 전에 자동으로 settings.json을 읽음.
/// 음량은 AudioMixer 참조가 필요해 AudioVolumeApplier가 Changed 이벤트를 받아 적용함.
/// </summary>
public static class GameSettings
{
    /// <summary> 현재 설정 값. 설정 화면은 이 값을 직접 고친 뒤 NotifyChanged 또는 ApplyToApplication을 호출함. </summary>
    public static GameSettingsData Current { get; private set; } = new GameSettingsData();

    /// <summary> 설정 값이 바뀌었을 때 호출됨. 음량처럼 씬 오브젝트가 적용해야 하는 값에 사용함. </summary>
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Load()
    {
        // 도메인 리로드를 끈 상태(Enter Play Mode Options)에서는 이전 플레이의 구독이 남아 있으므로 비움.
        Changed = null;

        Current = SettingsFile.TryLoad(out GameSettingsData data) ? data : new GameSettingsData();
        Current.Sanitize();
        ApplyToApplication();
    }

    /// <summary> 설정 값을 settings.json에 저장함. 설정 화면을 닫을 때 호출함. </summary>
    public static bool Save() => SettingsFile.TrySave(Current);

    /// <summary> Current를 고친 뒤 호출해 Changed 구독자(음량 등)에게 알림. </summary>
    public static void NotifyChanged() => Changed?.Invoke();

    /// <summary>
    /// 저장된 키 바인딩 오버라이드를 입력 에셋에 적용함. new GameInput() 직후 호출함.
    /// </summary>
    public static void ApplyBindingOverrides(InputActionAsset asset)
    {
        try
        {
            asset.LoadBindingOverridesFromJson(Current.BindingOverridesJson);
        }
        catch (Exception e)
        {
            // settings.json은 사용자가 직접 고칠 수 있어, 형식이 깨졌으면 기본 키로 되돌림.
            Debug.LogWarning($"[{nameof(GameSettings)}] 키 설정을 읽지 못해 기본 키를 사용합니다: {e.Message}");
            asset.RemoveAllBindingOverrides();
            Current.BindingOverridesJson = null;
        }
    }

    /// <summary>
    /// 화면 모드, 해상도, 프레임 속도, 그래픽 품질, 백그라운드 실행을 적용함.
    /// 해상도를 다시 설정하면 화면이 깜빡일 수 있으므로 이 값들이 바뀔 때만 호출함.
    /// </summary>
    public static void ApplyToApplication()
    {
        // 품질 레벨을 바꾸면 그 레벨의 vSync 값이 적용되므로 프레임 설정보다 먼저 바꿈.
        if (Current.QualityLevel >= 0)
            QualitySettings.SetQualityLevel(Current.QualityLevel, true);

        // vSync가 켜져 있으면 targetFrameRate가 무시되므로 끔.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = Current.TargetFrameRate;

#if !UNITY_EDITOR
        // 에디터에서는 이 값이 프로젝트의 Player Settings 값이라, 바꾸면 ProjectSettings에 섞여 들어갈 수 있어 빌드에서만 적용함.
        Application.runInBackground = Current.RunInBackground;
#endif

        if (IsSupportedResolution(Current.ResolutionWidth, Current.ResolutionHeight))
            Screen.SetResolution(Current.ResolutionWidth, Current.ResolutionHeight, Current.ScreenMode);
        else
            Screen.fullScreenMode = Current.ScreenMode;
    }

    // 다른 모니터에서 저장한 해상도일 수 있으므로 지금 모니터가 지원하는 해상도만 적용함.
    private static bool IsSupportedResolution(int width, int height)
    {
        if (width <= 0 || height <= 0) return false;

        foreach (Resolution resolution in Screen.resolutions)
        {
            if (resolution.width == width && resolution.height == height)
                return true;
        }

        return false;
    }
}
