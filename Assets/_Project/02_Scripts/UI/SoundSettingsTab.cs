using UnityEngine;

/// <summary>
/// 설정 화면의 사운드 탭. 음량 3종과 백그라운드 실행을 GameSettings와 연결함.
/// 음량은 NotifyChanged로 AudioVolumeApplier에 알려 바로 적용함.
/// </summary>
public class SoundSettingsTab : MonoBehaviour
{
    [SerializeField] private SettingSliderRow _masterVolumeRow;
    [SerializeField] private SettingSliderRow _bgmVolumeRow;
    [SerializeField] private SettingSliderRow _sfxVolumeRow;
    [SerializeField] private SettingToggleSwitch _runInBackgroundSwitch;

    private void Awake()
    {
        if (_masterVolumeRow == null || _bgmVolumeRow == null || _sfxVolumeRow == null
            || _runInBackgroundSwitch == null)
        {
            Debug.LogError($"[{nameof(SoundSettingsTab)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        GameSettingsData settings = GameSettings.Current;
        _masterVolumeRow.SetValueWithoutNotify(settings.MasterVolume);
        _bgmVolumeRow.SetValueWithoutNotify(settings.BgmVolume);
        _sfxVolumeRow.SetValueWithoutNotify(settings.SfxVolume);
        _runInBackgroundSwitch.SetIsOnWithoutNotify(settings.RunInBackground);

        _masterVolumeRow.ValueChanged += HandleMasterVolumeChanged;
        _bgmVolumeRow.ValueChanged += HandleBgmVolumeChanged;
        _sfxVolumeRow.ValueChanged += HandleSfxVolumeChanged;
        _runInBackgroundSwitch.ValueChanged += HandleRunInBackgroundChanged;
    }

    private void OnDisable()
    {
        _masterVolumeRow.ValueChanged -= HandleMasterVolumeChanged;
        _bgmVolumeRow.ValueChanged -= HandleBgmVolumeChanged;
        _sfxVolumeRow.ValueChanged -= HandleSfxVolumeChanged;
        _runInBackgroundSwitch.ValueChanged -= HandleRunInBackgroundChanged;
    }

    private void HandleMasterVolumeChanged(float value)
    {
        GameSettings.Current.MasterVolume = Mathf.RoundToInt(value);
        GameSettings.NotifyChanged();
    }

    private void HandleBgmVolumeChanged(float value)
    {
        GameSettings.Current.BgmVolume = Mathf.RoundToInt(value);
        GameSettings.NotifyChanged();
    }

    private void HandleSfxVolumeChanged(float value)
    {
        GameSettings.Current.SfxVolume = Mathf.RoundToInt(value);
        GameSettings.NotifyChanged();
    }

    private void HandleRunInBackgroundChanged(bool isOn)
    {
        GameSettings.Current.RunInBackground = isOn;
        GameSettings.ApplyToApplication();
    }
}
