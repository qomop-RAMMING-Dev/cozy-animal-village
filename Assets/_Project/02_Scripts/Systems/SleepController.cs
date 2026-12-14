using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 잠자기 규칙과 수면 메뉴의 열림 상태를 관리하는 컴포넌트.
/// 기상 시각 목록을 만들고, 선택한 기상 시각에 맞춰 TimeManager에 시간 건너뛰기 또는 다음 날 시작을 요청함.
/// 어떤 잠이든 깨어나면 플레이어를 침대 옆으로 옮기고 WokeUp을 알림 (SaveManager가 저장함).
/// 화면 표시는 SleepMenuView가 이벤트를 받아 담당함.
/// </summary>
[DisallowMultipleComponent]
public class SleepController : MonoBehaviour
{
    private const int MINUTES_PER_HOUR = 60;

    // 오늘 하루 시작 시각부터 다음 날 하루 시작 시각까지의 시간(24시간).
    private const int MINUTES_PER_CLOCK_DAY = 24 * MINUTES_PER_HOUR;

    [SerializeField] private TimeManager _timeManager;
    [SerializeField] private CursorLockController _cursorLockController;

    [Tooltip("플레이어의 PlayerInputReader. 같은 오브젝트의 PlayerInteractor, CharacterController도 함께 사용함.")]
    [SerializeField] private PlayerInputReader _playerInputReader;

    [Tooltip("02:00에 자동으로 잠들었을 때 플레이어가 깨어날 위치 (침대 옆)")]
    [SerializeField] private Transform _wakePoint;

    private PlayerInteractor _playerInteractor;
    private CharacterController _playerCharacterController;

    // 메뉴를 열 때마다 새로 계산하며, 리스트는 재사용해 할당을 줄임.
    private readonly List<int> _todayWakeHours = new List<int>();
    private readonly List<int> _nextDayWakeHours = new List<int>();

    /// <summary> 수면 메뉴가 열렸을 때 호출됨. 이 시점에 기상 시각 목록이 갱신되어 있음. </summary>
    public event Action MenuOpened;

    /// <summary> 수면 메뉴가 닫혔을 때 호출됨. 잠든 경우 시간 변경이 이 이벤트보다 먼저 처리됨. </summary>
    public event Action MenuClosed;

    /// <summary>
    /// 잠에서 깬 뒤 호출됨 (낮잠, 다음 날, 02:00 자동 잠듦 오두).
    /// 시간 변경, 침대 옆 이동, 메뉴 닫기가 모두 끝난 뒤 호출되므로 이 시점의 상태를 저장하면 됨.
    /// </summary>
    public event Action WokeUp;

    public bool IsMenuOpen { get; private set; }

    /// <summary> 오늘 고를 수 있는 기상 시각 (시계 기준 시). 비어 있으면 오늘 탭을 쓸 수 없음. </summary>
    public IReadOnlyList<int> TodayWakeHours => _todayWakeHours;

    /// <summary> 다음날 고를 수 있는 기상 시각 (시계 기준 시). </summary>
    public IReadOnlyList<int> NextDayWakeHours => _nextDayWakeHours;

    public TimeManager TimeManager => _timeManager;

    private void Awake()
    {
        if (_timeManager == null || _cursorLockController == null
            || _playerInputReader == null || _wakePoint == null)
        {
            Debug.LogError($"[{nameof(SleepController)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        if (!_playerInputReader.TryGetComponent(out _playerInteractor)
            || !_playerInputReader.TryGetComponent(out _playerCharacterController))
        {
            Debug.LogError($"[{nameof(SleepController)}] 플레이어에 PlayerInteractor 또는 CharacterController가 없습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _timeManager.DayEndReached += OnDayEndReached;
    }

    private void OnDisable()
    {
        if (_timeManager != null)
            _timeManager.DayEndReached -= OnDayEndReached;

        // 메뉴가 열린 채로 꺼지면 플레이어가 조작 불가 상태로, 시계가 멈춘 채로 남지 않도록 닫음.
        CloseMenu();
    }

    /// <summary>
    /// 수면 메뉴를 열고 기상 시각 목록을 갱신함.
    /// 이미 열려 있으면 false를 반환함.
    /// </summary>
    public bool OpenMenu()
    {
        if (!enabled || IsMenuOpen) return false;

        RefreshWakeHours();

        IsMenuOpen = true;
        SetMenuInputMode(true);
        _timeManager.AddPause(this);

        MenuOpened?.Invoke();
        return true;
    }

    /// <summary>
    /// 잠들지 않고 수면 메뉴를 닫음.
    /// 열려 있지 않으면 아무것도 하지 않음.
    /// </summary>
    public void CloseMenu()
    {
        if (!IsMenuOpen) return;

        IsMenuOpen = false;

        // 컴포넌트 파괴 순서에 따라 참조 대상이 먼저 사라졌을 수 있음.
        if (_timeManager != null)
            _timeManager.RemovePause(this);

        SetMenuInputMode(false);

        MenuClosed?.Invoke();
    }

    /// <summary>
    /// 고른 기상 시각까지 잠듦.
    /// 목록에 없는 시각이면 무시하고 false를 반환함.
    /// </summary>
    /// <param name="clockHour"> 시계 기준 기상 시각 (시). </param>
    /// <param name="isNextDay"> true면 다음날 탭의 시각. </param>
    public bool SleepUntil(int clockHour, bool isNextDay)
    {
        if (!enabled) return false;

        List<int> wakeHours = isNextDay ? _nextDayWakeHours : _todayWakeHours;
        if (!wakeHours.Contains(clockHour)) return false;

        int wakeElapsed =
            _timeManager.Settings.ToElapsedMinutes(clockHour);

        if (isNextDay)
            _timeManager.StartNextDay(wakeElapsed);
        else
            _timeManager.SkipForward(wakeElapsed - _timeManager.ElapsedMinutes);

        FinishSleep();
        return true;
    }

    /// <summary>
    /// 정해진 시간(기본 8시간)만큼 잠듦.
    /// 하루 종료 시각을 넘기면 다음 날로 넘어가며, 기상 시각이 새벽(02~06시)이면 06:00에 깨움
    /// </summary>
    public void SleepFullHours()
    {
        if (!enabled) return;

        int targetElapsed = _timeManager.ElapsedMinutes + _timeManager.Settings.FullSleepMinutes;

        if (targetElapsed < _timeManager.Settings.DayLengthMinutes)
        {
            // 하루 안에서 깸 (낮잠). 날짜와 자원은 그대로임.
            _timeManager.SkipForward(targetElapsed - _timeManager.ElapsedMinutes);
        }
        else
        {
            // 다음 날 하루 시작은 오늘 하루 시작에서 24시간 뒤이므로, 24시간을 빼면 다음 날 기준 지난 분이 됨.
            // 결과가 음수면 기상 시각이 하루 시작 전(02~06시)이므로 하루 시작 시각으로 당김.
            // 예: 20:00(840분) + 480분 = 1320분 -> 1320 - 1440 = -120 -> 0 (06:00)
            int nextDayElapsed = Mathf.Max(0, targetElapsed - MINUTES_PER_CLOCK_DAY);
            _timeManager.StartNextDay(nextDayElapsed);
        }

        FinishSleep();
    }

    /// <summary>
    /// 오늘/다음날 기상 시각 목록을 현재 시각 기준으로 다시 만듦.
    /// </summary>
    private void RefreshWakeHours()
    {
        TimeSettings settings = _timeManager.Settings;

        // 오늘: 지금 이후의 정시부터 하루 종료 1시간 전까지.
        // 정각이면 다음 정시부터 시작함 (예: 14:00 -> 15:00).
        _todayWakeHours.Clear();
        int firstToday = (_timeManager.ElapsedMinutes / MINUTES_PER_HOUR + 1) * MINUTES_PER_HOUR;
        int lastToday = settings.DayLengthMinutes - MINUTES_PER_HOUR;

        for (int elapsed = firstToday; elapsed <= lastToday; elapsed += MINUTES_PER_HOUR)
            _todayWakeHours.Add(settings.ToClockMinutes(elapsed) / MINUTES_PER_HOUR);

        // 다음날: 하루 시작 시각부터 다음날 최대 기상 시각까지.
        _nextDayWakeHours.Clear();
        int lastNextDay =
            settings.ToElapsedMinutes(settings.LatestNextDayWakeHour);

        for (int elapsed = 0; elapsed <= lastNextDay; elapsed += MINUTES_PER_HOUR)
            _nextDayWakeHours.Add(settings.ToClockMinutes(elapsed) / MINUTES_PER_HOUR);
    }

    /// <summary>
    /// 다음 날 하루 시작 시각까지 잠듦.
    /// 02:00 자동 잠듦과 같은 경로라 저장과 침대 옆 이동이 함께 처리됨.
    /// </summary>
    public void SleepUntilNextMorning()
    {
        if (!enabled) return;
        
        _timeManager.StartNextDay(0);
        FinishSleep();
    }

    /// <summary>
    /// 하루 종료 시각에 도달하면 선택지 없이 잠들어, 다음 날 하루 시작 시각에 침대 옆에서 깸.
    /// </summary>
    private void OnDayEndReached()
    {
        // 메뉴와 대화 중에는 시계가 멈춰 있어 이 경우가 생기지 않음.
        // 나중에 대화 중에도 시간이 흐르게 바꾸면(DialogueTimePause 제거) 여기서 대화를 먼저 끝내야 함.
        SleepUntilNextMorning();
    }

    /// <summary>
    /// 모든 잠의 마무리. 침대 옆에서 일어나고, 메뉴를 닫은 뒤 기상을 알림.
    /// </summary>
    private void FinishSleep()
    {
        MovePlayerToWakePoint();
        CloseMenu();
        WokeUp?.Invoke();
    }

    /// <summary>
    /// 플레이어를 침대 옆 기상 위치로 옮김.
    /// 잠에서 깰 때와, 세이브를 불러왔을 때 SaveManager가 호출함.
    /// </summary>
    public void MovePlayerToWakePoint()
    {
        // Awake에서 참조 누락으로 꺼진 경우 _playerCharacterController가 없음.
        if (!enabled) return;

        // CharacterController가 켜져 있으면 다음 이동 계산에서 이전 위치로 덮어쓰므로, 잠깐 끄고 옮김.
        _playerCharacterController.enabled = false;

        _playerCharacterController.transform.SetPositionAndRotation(
            _wakePoint.position, _wakePoint.rotation);
        _playerCharacterController.enabled = true;
    }

    /// <summary>
    /// 메뉴 조작 모드와 게임플레이 모드를 전환함.
    /// </summary>
    private void SetMenuInputMode(bool isMenu)
    {
        // 메뉴는 침대 상호작용으로만 열리고, 그동안 PlayerInputReader가 꺼지므로 대화나 도구 휠과 동시에 열리지 않음.
        if (_playerInputReader != null)
            _playerInputReader.enabled = !isMenu;

        // PlayerInteractor가 꺼지면 OnDisable에서 대상이 비워져 상호작용 안내 UI도 함께 숨겨짐.
        if (_playerInteractor != null)
            _playerInteractor.enabled = !isMenu;

        if (_cursorLockController == null) return;

        if (isMenu)
            _cursorLockController.UnlockCursor();
        else
            _cursorLockController.LockCursor();
    }

    // 테스트용: 플레이 중 Inspector에서 컴포넌트 메뉴(:)로 실행함.
    // 메뉴 UI 전까지 사용.
    [ContextMenu("Debug/메뉴 열기 (슬롯 로그)")]
    private void DebugOpenMenu()
    {
        if (!OpenMenu()) return;

        Debug.Log($"[{nameof(SleepController)}] 오늘: [{string.Join(", ", _todayWakeHours)}] / 다음날: [{string.Join(", ", _nextDayWakeHours)}]", this);
    }

    [ContextMenu("Debug/메뉴 닫기")]
    private void DebugCloseMenu() => CloseMenu();

    [ContextMenu("Debug/오늘 첫 슬롯까지 자기")]
    private void DebugSleepTodayFirst()
    {
        if (_todayWakeHours.Count > 0)
            SleepUntil(_todayWakeHours[0], false);
    }

    [ContextMenu("Debug/다음날 첫 슬롯까지 자기")]
    private void DebugSleepNextDayFirst()
    {
        if (_nextDayWakeHours.Count > 0)
            SleepUntil(_nextDayWakeHours[0], true);
    }

    [ContextMenu("Debug/푹 자기")]
    private void DebugSleepFullHours() => SleepFullHours();
}
