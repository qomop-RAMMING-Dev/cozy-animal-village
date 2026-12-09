using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 수면 메뉴의 기상 시각 칸 하나를 표시하는 UI 컴포넌트.
/// 시각("15:00")을 보여 주고, 선택 여부에 따라 배경색과 크기를 바꿈.
/// </summary>
public class SleepTimeSlotView : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _timeText;

    [Header("Highlight")]
    [SerializeField] private Color _normalColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField] private Color _selectedColor = new Color(1f, 0.85f, 0.4f, 1f);
    [SerializeField, Min(1f)] private float _selectedScale = 1.15f;

    /// <summary>
    /// 칸을 생성한 직후 1번 호출함.
    /// 클릭되면 이 칸의 순서를 전달함.
    /// 참조가 빠져 있으면 false를 반환함.
    /// </summary>
    public bool Initialize(int index, Action<int> onClicked)
    {
        // 칸은 비활성 패널 아래에 생성되어 Awake가 바로 호출되지 않으므로, 검사를 여기서 함.
        if (_button == null || _background == null || _timeText == null)
        {
            Debug.LogError($"[{nameof(SleepTimeSlotView)}] 필요한 참조가 할당되지 않았습니다.", this);
            return false;
        }

        // 칸의 순서는 풀 안에서 바뀌지 않으므로, 생성할 때 1번만 연결함.
        _button.onClick.AddListener(() => onClicked(index));
        SetSelected(false);
        return true;
    }

    /// <summary> 표시할 기상 시각(시계 기준 시)을 설정함. </summary>
    public void SetHour(int clockHour)
    {
        _timeText.SetText($"{clockHour:00}:00");
    }

    /// <summary> 선택된 칸이면 강조 색과 크기로, 아니면 기본 상태로 표시함. </summary>
    public void SetSelected(bool selected)
    {
        _background.color = selected ? _selectedColor : _normalColor;
        transform.localScale = Vector3.one * (selected ? _selectedScale : 1f);
    }
}
