using UnityEngine;

/// <summary>
/// 설정 화면의 조작 탭. 시점 감도와 Y축 반전을 GameSettings와 연결함.
/// 카메라는 매 프레임 GameSettings.Current를 읽으므로 값만 바꾸면 바로 적용됨.
/// </summary>
public class ControlSettingsTab : MonoBehaviour
{
    [SerializeField] private SettingSliderRow _lookSensitivityRow;
    [SerializeField] private SettingToggleSwitch _invertYSwitch;

    private void Awake()
    {
        if (_lookSensitivityRow == null || _invertYSwitch == null)
        {
            Debug.LogError($"[{nameof(ControlSettingsTab)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        GameSettingsData settings = GameSettings.Current;
        _lookSensitivityRow.SetValueWithoutNotify(settings.LookSensitivity);
        _invertYSwitch.SetIsOnWithoutNotify(settings.InvertY);

        _lookSensitivityRow.ValueChanged += HandleLookSensitivityChanged;
        _invertYSwitch.ValueChanged += HandleInvertYChanged;
    }

    private void OnDisable()
    {
        _lookSensitivityRow.ValueChanged -= HandleLookSensitivityChanged;
        _invertYSwitch.ValueChanged -= HandleInvertYChanged;
    }

    private void HandleLookSensitivityChanged(float value)
    {
        // 화면에 소수 첫째 자리까지 보여주므로 저장 값도 같은 단위로 맞춤.
        GameSettings.Current.LookSensitivity = Mathf.Round(value * 10f) / 10f;
    }

    private void HandleInvertYChanged(bool isOn)
    {
        GameSettings.Current.InvertY = isOn;
    }
}
