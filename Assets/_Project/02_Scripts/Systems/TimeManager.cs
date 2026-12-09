using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임 날짜와 시각을 진행시키는 컴포넌트.
/// 시간 흐름, 일시정지 요청 관리, 시간대 및 하루 관련 이벤트 발행을 담당함.
/// 잠자기 등으로 시간을 건너뛰는 규칙은 다른 컴포넌트(SleepController)가 판단하고, 여기서는 요청만 반영함.
/// </summary>
[DisallowMultipleComponent]
public class TimeManager : MonoBehaviour
{
    private const int START_DAY = 1;
    private const int MINUTES_PER_HOUR = 60;

    [SerializeField] private TimeSettings _settings;

    private int _day = START_DAY;

    // 하루 시작 시각부터 지난 게임 분 (0~DayLengthMinutes).
    private int _elapsedMinutes;

    // 아직 1분이 되지 않아 남아 있는 현실 시간 (초).
    private float _secondsAccumulator;

    // 시간대 변경 이벤트를 보낼지 판단하기 위해 마지막으로 알린 시간대를 보관함.
    private TimeOfDay _lastTimeOfDay;

    // 하루 종료 시각에 도달해 다음 날이 시작되기를 기다리는 상태.
    private bool _isDayEndReached;

    // 시계를 멈추도록 요청한 대상들. 하나라도 남아 있으면 시간이 흐르지 않음.
    private readonly HashSet<object> _pauseSources = new HashSet<object>();

    /// <summary> 게임 분이 바뀌었을 때 호출됨. 날짜가 바뀐 경우에도 호출됨. </summary>
    public event Action MinuteChanged;

    /// <summary> 시간대가 바뀌었을 때 호출됨. </summary>
    public event Action<TimeOfDay> TimeOfDayChanged;

    /// <summary> 새로운 날이 시작되었을 때 호출됨. 바뀐 날짜를 전달함. </summary>
    public event Action<int> DayStarted;

    /// <summary> 
    /// 하루 종료 시각(기본 02:00)에 도달했을 때 1번 호출됨.
    /// 이후 다음 날이 시작될 때까지 시간이 멈춤.
    /// </summary>
    public event Action DayEndReached;

    public int Day => _day;
    public int ElapsedMinutes => _elapsedMinutes;

    /// <summary> 시계 기준 시 (0~23). </summary>
    public int Hour => _settings.ToClockMinutes(_elapsedMinutes) / MINUTES_PER_HOUR;

    /// <summary> 시계 기준 분 (0~59) </summary>
    public int Minute => _settings.ToClockMinutes(_elapsedMinutes) % MINUTES_PER_HOUR;

    public TimeOfDay CurrentTimeOfDay => _settings.GetTimeOfDay(_elapsedMinutes);
    public bool IsPaused => _pauseSources.Count > 0;
    public bool IsDayEndReached => _isDayEndReached;
    public TimeSettings Settings => _settings;

    private void Awake()
    {
        if (_settings == null)
        {
            Debug.LogError($"[{nameof(TimeManager)}] TimeSettings가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        _lastTimeOfDay = CurrentTimeOfDay;
    }

    private void Update()
    {
        if (IsPaused || _isDayEndReached) return;

        _secondsAccumulator += Time.deltaTime;

        float secondsPerMinute = _settings.RealSecondsPerGameMinute;
        if (_secondsAccumulator < secondsPerMinute) return;

        // 프레임이 길게 끊겨 여러 분이 한 번에 지났을 수 있으므로 지난 분을 한꺼번에 계산함.
        int passedMinutes = (int)(_secondsAccumulator / secondsPerMinute);
        _secondsAccumulator -= passedMinutes * secondsPerMinute;

        AdvanceMinutes(passedMinutes);
    }

    /// <summary>
    /// 시계 정지를 요청함.
    /// 같은 대상이 여러 번 요청해도 1번으로 취급함.
    /// </summary>
    public void AddPause(object source)
    {
        if (source == null) return;
        _pauseSources.Add(source);
    }

    /// <summary>
    /// 시계 정지 요청을 해제함.
    /// 다른 대상의 요청이 남아 있으면 계속 멈춰 있음.
    /// </summary>
    public void RemovePause(object source)
    {
        if (source == null) return;
        _pauseSources.Remove(source);
    }

    /// <summary>
    /// 같은 날 안에서 시간을 앞으로 건너뜀 (낮잠 등).
    /// 하루 종료 시각을 넘지 않으며, 도달하면 DayEndReached를 호출함.
    /// </summary>
    public void SkipForward(int minutes)
    {
        if (!enabled || minutes <= 0 || _isDayEndReached) return;

        AdvanceMinutes(minutes);
    }

    /// <summary>
    /// 날짜를 1 늘리고 지정한 시각에서 새로운 날을 시작함.
    /// </summary>
    /// <param name="wakeElapsedMinutes"> 하루 시작부터 지난 분으로 나타낸 기상 시각. 0이면 하루 시작 시각. </param>
    public void StartNextDay(int wakeElapsedMinutes)
    {
        if (!enabled) return;

        _day++;
        _elapsedMinutes = 
            Mathf.Clamp(wakeElapsedMinutes, 0, _settings.DayLengthMinutes - 1);
        _secondsAccumulator = 0f;
        _isDayEndReached = false;

        // 상태를 모두 바꾼 뒤 이벤트를 보내야, 구독한 쪽에서 새 날짜와 시각을 읽을 수 있음.
        DayStarted?.Invoke(_day);
        NotifyTimeChanged();
    }

    /// <summary>
    /// 저장된 날짜와 시각으로 시계를 맞춤. 불러오기 전용.
    /// 새로운 날이 시작된 것이 아니므로 DayStarted는 보내지 않음.
    /// (자원 재생성과 저장이 다시 일어나지 않게 함.)
    /// </summary>
    /// <param name="elapsedMinutes"> 하루 시작부터 지난 분. </param>
    public void Restore(int day, int elapsedMinutes)
    {
        if (!enabled) return;

        _day = Mathf.Max(START_DAY, day);
        _elapsedMinutes = Mathf.Clamp(elapsedMinutes, 0, _settings.DayLengthMinutes - 1);
        _secondsAccumulator = 0f;
        _isDayEndReached = false;

        // 시계 UI와 조명이 불러온 시각으로 바로 갱신되도록 알림.
        NotifyTimeChanged();
    }

    /// <summary>
    /// 시간을 앞으로 진행시키고, 하루 종료 시각에 도달하면 시간을 멈춤.
    /// </summary>
    private void AdvanceMinutes(int minutes)
    {
        int dayLength = _settings.DayLengthMinutes;
        _elapsedMinutes = Mathf.Min(_elapsedMinutes + minutes, dayLength);

        NotifyTimeChanged();

        if (_elapsedMinutes >= dayLength)
        {
            _isDayEndReached = true;
            _secondsAccumulator = 0f;
            DayEndReached?.Invoke();
        }
    }

    private void NotifyTimeChanged()
    {
        MinuteChanged?.Invoke();

        TimeOfDay current = CurrentTimeOfDay;
        if (current == _lastTimeOfDay) return;

        _lastTimeOfDay = current;
        TimeOfDayChanged?.Invoke(current);
    }

    // 테스트용: 플레이 중 Inspector에서 컴포넌트 메뉴(:)로 실행함.
    [ContextMenu("Debug/1시간 앞으로")]
    private void DebugSkipOneHour()
    {
        SkipForward(MINUTES_PER_HOUR);
    }

    [ContextMenu("Debug/다음 날 시작")]
    private void DebugStartNextDay()
    {
        StartNextDay(0);
    }
}
