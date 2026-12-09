using UnityEngine;

/// <summary>
/// 게임 시계의 설정 데이터 (하루 길이, 시간 흐름 속도, 시간대 경계).
/// 시각은 "하루 시작 시각부터 지난 분(elapsed minutes)"으로 다루며, 이 클래스가 실제 시계 시각과의 변환을 담당함.
/// </summary>
[CreateAssetMenu(fileName = "TimeSettings", menuName = "CozyAnimalVillage/Systems/Time Settings")]
public class TimeSettings : ScriptableObject
{
    private const int HOURS_PER_DAY = 24;
    private const int MINUTES_PER_HOUR = 60;
    private const int MINUTES_PER_CLOCK_DAY = HOURS_PER_DAY * MINUTES_PER_HOUR;

    [Header("Day")]
    [Tooltip("하루가 시작되는 시각 (시). 잠에서 걔는 기본 시각이기도 함.")]
    [SerializeField, Range(0, 23)] private int _dayStartHour = 6;

    [Tooltip("하루가 끝나는 시각 (시). 시작 시각보다 작으면 다음 날 새벽으로 봄. 이 시각이 되면 자동으로 잠듦.")]
    [SerializeField, Range(0, 23)] private int _dayEndHour = 2;

    [Tooltip("게임 1시간이 흐르는 데 걸리는 현실 시간 (초)")]
    [SerializeField, Min(1f)] private float _realSecondsPerGameHour = 45f;

    [Header("Time of Day (시작 시각, 시)")]
    [Tooltip("아침은 하루 시작 시각부터 시작됨.")]
    [SerializeField, Range(0, 23)] private int _dayTimeStartHour = 10;
    [SerializeField, Range(0, 23)] private int _eveningStartHour = 17;
    [SerializeField, Range(0, 23)] private int _nightStartHour = 20;

    /// <summary> 하루의 길이 (게임 분). 기본값 06:00~02:00이면 1200분. </summary>
    public int DayLengthMinutes
    {
        get
        {
            int hours = (_dayEndHour - _dayStartHour + HOURS_PER_DAY) % HOURS_PER_DAY;

            // 시작과 끝이 같으면 0시간이 아니라 24시간으로 봄.
            if (hours == 0) hours = HOURS_PER_DAY;

            return hours * MINUTES_PER_HOUR;
        }
    }

    /// <summary> 게임 1분이 흐르는 데 걸리는 현실 시간 (초). </summary>
    public float RealSecondsPerGameMinute => _realSecondsPerGameHour / MINUTES_PER_HOUR;

    /// <summary>
    /// 시계 시각(시)를 하루 시작부터 지난 분으로 변환함.
    /// 예: 시작 06시 기준 01 -> 19시간 -> 1140분.
    /// </summary>
    public int ToElapsedMinutes(int clockHour)
    {
        // 시작 시각보다 이른 시각(새벽)은 다음 날로 보도록 24를 더한 뒤 나머지를 구함.
        return (clockHour - _dayStartHour + HOURS_PER_DAY) % HOURS_PER_DAY * MINUTES_PER_HOUR;
    }

    /// <summary>
    /// 하루 시작부터 지난 분을 시계 기준 분(0~1439)으로 변환함.
    /// 시 = 결과 / 60, 분 = 결과 % 60.
    /// </summary>
    public int ToClockMinutes(int elapsedMinutes)
    {
        return (_dayStartHour * MINUTES_PER_HOUR + elapsedMinutes) % MINUTES_PER_CLOCK_DAY;
    }

    /// <summary> 하루 시작부터 지난 분에 해당하는 시간대. </summary>
    public TimeOfDay GetTimeOfDay(int elapsedMinutes)
    {
        if (elapsedMinutes >= ToElapsedMinutes(_nightStartHour))
            return TimeOfDay.Night;
        if (elapsedMinutes >= ToElapsedMinutes(_eveningStartHour))
            return TimeOfDay.Evening;
        if (elapsedMinutes >= ToElapsedMinutes(_dayTimeStartHour))
            return TimeOfDay.Day;

        return TimeOfDay.Morning;
    }

    private void OnValidate()
    {
        // 시간대 경계가 아침 -> 낮 -> 저녁 -> 밤 순서로, 하루 안에 있어야 GetTimeOfDay가 올바르게 동작함.
        int day = ToElapsedMinutes(_dayTimeStartHour);
        int evening = ToElapsedMinutes(_eveningStartHour);
        int night = ToElapsedMinutes(_nightStartHour);

        if (!(0 < day && day < evening && evening < night && night < DayLengthMinutes))
        {
            Debug.LogWarning($"[{nameof(TimeSettings)}] 시간대 시작 시각이 하루 안에서 아침 < 낮 < 저녁 < 밤 순서가 아닙니다.", this);
        }
    }
}
