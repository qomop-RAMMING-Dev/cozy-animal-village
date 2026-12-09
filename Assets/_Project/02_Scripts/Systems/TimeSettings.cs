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
    [Tooltip("하루가 시작되는 시각 (시). 잠에서 깨는 기본 시각이기도 함.")]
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

    [Header("Sleep")]
    [Tooltip("수면 메뉴의 다음날 탭에서 고를 수 있는 가장 늦은 기상 시각 (시). 하루를 통째로 건너뛰지 않도록 제한함.")]
    [SerializeField, Range(0, 23)] private int _latestNextDayWakeHour = 12;

    [Tooltip("'푹 자기'로 잠드는 시간 (시간)")]
    [SerializeField, Min(1)] private int _fullSleepHours = 8;

    /// <summary> 하루가 시작되는 시각 (시). 다음날 기상 슬롯의 첫 시각이기도 함. </summary>
    public int DayStartHour => _dayStartHour;

    /// <summary> 하루가 끝나는 시각 (시). 오늘 기상 슬롯은 이 시각 1시간 전까지임. </summary>
    public int DayEndHour => _dayEndHour;

    /// <summary> 다음날 탭에서 고를 수 있는 가장 늦은 기상 시각 (시). </summary>
    public int LatestNextDayWakeHour => _latestNextDayWakeHour;

    /// <summary> '푹 자기'로 건너뛰는 시간 (게임 분). </summary>
    public int FullSleepMinutes => _fullSleepHours * MINUTES_PER_HOUR;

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

        // 다음날 최대 기상 시각이 하루 종료 이후(예: 03시)면 하루 범위를 벗어나 StartNextDay에서 잘림.
        if (ToElapsedMinutes(_latestNextDayWakeHour) >= DayLengthMinutes)
            Debug.LogWarning($"[{nameof(TimeSettings)}] 다음날 최대 기상 시각이 하루 범위(시작~종료) 밖에 있습니다.", this);
    }
}
