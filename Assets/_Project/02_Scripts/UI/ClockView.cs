using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// 현재 날짜, 시각, 시간대를 "1일차 07:30 아침" 형식으로 표시하는 UI 컴포넌트.
/// 게임 분이 바뀔 때만 갱신함.
/// </summary>
public class ClockView : MonoBehaviour
{
    [SerializeField] private TimeManager _timeManager;
    [SerializeField] private TMP_Text _clockText;

    // 매 갱신마다 새 문자열을 만들지 않도록 재사용하는 버퍼.
    private readonly StringBuilder _builder = new StringBuilder(32);

    // 날짜 문구("1일차")는 하루에 1번만 바뀌므로 날짜가 바뀔 때만 다시 만듦.
    private string _dayLabel;
    private int _dayLabelDay = -1;

    private void Awake()
    {
        if (_timeManager == null || _clockText == null)
        {
            Debug.LogError($"[{nameof(ClockView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _timeManager.MinuteChanged += Refresh;

        // 꺼져 있는 동안 지난 시간을 반영함.
        Refresh();
    }

    private void OnDisable()
    {
        if (_timeManager != null)
            _timeManager.MinuteChanged -= Refresh;
    }

    private void Refresh()
    {
        int day = _timeManager.Day;
        if (day != _dayLabelDay)
        {
            _dayLabelDay = day;
            _dayLabel = $"{day}일차 ";
        }

        _builder.Clear();
        _builder.Append(_dayLabel);
        AppendTwoDigits(_builder, _timeManager.Hour);
        _builder.Append(':');
        AppendTwoDigits(_builder, _timeManager.Minute);
        _builder.Append(' ');

        _builder.Append(GetTimeOfDayLabel(_timeManager.CurrentTimeOfDay));

        _clockText.SetText(_builder);
    }

    /// <summary>
    /// 0~99 숫자를 두 자리로 붙임 (7 -> "07").
    /// int.ToString()을 거치지 않아 문자열 할당이 없음.
    /// </summary>
    private static void AppendTwoDigits(StringBuilder builder, int value)
    {
        builder.Append((char)('0' + value / 10));
        builder.Append((char)('0' + value % 10));
    }

    private static string GetTimeOfDayLabel(TimeOfDay timeOfDay)
    {
        switch (timeOfDay)
        {
            case TimeOfDay.Morning: return "아침";
            case TimeOfDay.Day: return "낮";
            case TimeOfDay.Evening: return "저녁";
            case TimeOfDay.Night: return "밤";
            default: return string.Empty;
        }
    }
}
