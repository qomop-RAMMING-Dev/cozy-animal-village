using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Toggle을 좌우로 움직이는 스위치 모양으로 보여주는 컴포넌트.
/// Toggle의 기본 체크 표시는 쓰지 않고, 손잡이 위치와 배경색으로 켜짐/꺼짐을 표시함.
/// </summary>
[RequireComponent(typeof(Toggle))]
public class SettingToggleSwitch : MonoBehaviour
{
    [SerializeField] private RectTransform _knob;
    [SerializeField] private Image _background;
    [SerializeField] private Color _onColor = Color.yellow;
    [SerializeField] private Color _offColor = Color.gray;

    [Tooltip("손잡이가 가운데에서 좌우로 움직이는 거리 (px)")]
    [SerializeField, Min(0f)] private float _knobOffset = 26f;

    private Toggle _toggle;

    /// <summary> 사용자가 스위치를 눌렀을 때 호출됨. </summary>
    public event Action<bool> ValueChanged;

    private void Awake()
    {
        _toggle = GetComponent<Toggle>();

        if (_knob == null || _background == null)
        {
            Debug.LogError($"[{nameof(SettingToggleSwitch)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _toggle.onValueChanged.AddListener(HandleToggleChanged);
        UpdateVisual();
    }

    private void OnDisable()
    {
        _toggle.onValueChanged.RemoveListener(HandleToggleChanged);
    }

    /// <summary> 저장된 값을 보여줄 때 사용함. ValueChanged는 호출되지 않음. </summary>
    public void SetIsOnWithoutNotify(bool isOn)
    {
        // 탭 페이지가 켜지는 순간에는 이 컴포넌트의 Awake보다 먼저 호출될 수 있어 직접 가져옴.
        if (_toggle == null)
            _toggle = GetComponent<Toggle>();

        _toggle.SetIsOnWithoutNotify(isOn);
        UpdateVisual();
    }

    private void HandleToggleChanged(bool isOn)
    {
        UpdateVisual();
        ValueChanged?.Invoke(isOn);
    }

    private void UpdateVisual()
    {
        if (_knob == null || _background == null) return;

        bool isOn = _toggle.isOn;
        _knob.anchoredPosition = new Vector2(isOn ? _knobOffset : -_knobOffset, _knob.anchoredPosition.y);
        _background.color = isOn ? _onColor : _offColor;
    }
}
