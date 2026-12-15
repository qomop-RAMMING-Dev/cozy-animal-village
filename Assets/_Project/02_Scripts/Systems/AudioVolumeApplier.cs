using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// GameSettings의 음량 값(0~10)을 AudioMixer의 노출 파라미터(dB)에 적용하는 컴포넌트.
/// 정적 클래스인 GameSettings는 Mixer를 참조할 수 없어 씬마다 하나씩 둠.
/// </summary>
[DisallowMultipleComponent]
public class AudioVolumeApplier : MonoBehaviour
{
    // AudioMixer에서 Expose한 파라미터 이름. Mixer의 Exposed Parameters 이름과 같아야 함.
    private const string MASTER_VOLUME_PARAM = "MasterVolume";
    private const string BGM_VOLUME_PARAM = "BgmVolume";
    private const string SFX_VOLUME_PARAM = "SfxVolume";

    // Mixer 볼륨의 최솟값. 이 값이면 사실상 소리가 나지 않음.
    private const float MIN_DECIBEL = -80f;

    [SerializeField] private AudioMixer _mixer;

    private void Awake()
    {
        if (_mixer == null)
        {
            Debug.LogError($"[{nameof(AudioVolumeApplier)}] AudioMixer가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        GameSettings.Changed += Apply;
    }

    private void OnDisable()
    {
        GameSettings.Changed -= Apply;
    }

    private void Start()
    {
        // AudioMixer.SetFloat은 Awake에서 호출하면 반영되지 않는 경우가 있어 Start에서 적용함.
        Apply();
    }

    private void Apply()
    {
        GameSettingsData settings = GameSettings.Current;
        SetVolume(MASTER_VOLUME_PARAM, settings.MasterVolume);
        SetVolume(BGM_VOLUME_PARAM, settings.BgmVolume);
        SetVolume(SFX_VOLUME_PARAM, settings.SfxVolume);
    }

    private void SetVolume(string parameter, int volume)
    {
        if (!_mixer.SetFloat(parameter, ToDecibel(volume)))
            Debug.LogWarning($"[{nameof(AudioVolumeApplier)}] '{parameter}' 파라미터가 Mixer에 노출되어 있지 않습니다.", this);
    }

    /// <summary>
    /// 0~10 음량을 dB로 바꿈. 사람의 귀는 소리 크기를 로그로 느끼므로 20 * log10(비율)을 씀.
    /// 예: 10 → 0dB(원래 크기), 5 → 약 -6dB, 1 → -20dB, 0 → -80dB(무음).
    /// </summary>
    private static float ToDecibel(int volume)
    {
        if (volume <= 0) return MIN_DECIBEL;

        return Mathf.Log10((float)volume / GameSettingsData.MAX_VOLUME) * 20f;
    }
}
