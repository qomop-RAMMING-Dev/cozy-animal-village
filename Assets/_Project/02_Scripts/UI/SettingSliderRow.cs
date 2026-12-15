using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 화면의 "이름 + 숫자 + 슬라이더" 한 줄.
/// 값을 어디에 저장할지는 모르고, 바뀐 값을 ValueChanged로 알리기만 함.
/// </summary>
public class SettingSliderRow : MonoBehaviour
{
    [SerializeField] private Slider _slider;
    [SerializeField] private TMP_Text _valueText;

    [Tooltip("숫자 표시 형식. 0.0 → 5.0, 0 → 10")]
    [SerializeField] private string _valueFormat = "0";

    /// <summary> 사용자가 슬라이더를 움직였을 때 호출됨. </summary>
    public event Action<float> ValueChanged;

    private void Awake()
    {
        if (_slider == null || _valueText == null)
        {
            Debug.LogError($"[{nameof(SettingSliderRow)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _slider.onValueChanged.AddListener(HandleSliderChanged);
    }

    private void OnDisable()
    {
        if (_slider != null)
            _slider.onValueChanged.RemoveListener(HandleSliderChanged);
    }

    /// <summary> 저장된 값을 보여줄 때 사용함. ValueChanged는 호출되지 않음. </summary>
    public void SetValueWithoutNotify(float value)
    {
        _slider.SetValueWithoutNotify(value);
        UpdateValueText();
    }

    private void HandleSliderChanged(float value)
    {
        UpdateValueText();
        ValueChanged?.Invoke(value);
    }

    private void UpdateValueText()
    {
        _valueText.SetText(_slider.value.ToString(_valueFormat));
    }
}
