using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// SleepController의 수면 메뉴를 화면에 표시하고, 버튼 입력을 컨트롤러에 전달하는 UI 컴포넌트.
/// 현재 시각, 오늘/다음날 탭, 기상 시각 칸 목록, 확인/푹 자기/취소 버튼으로 구성됨.
/// 잠자기 규칙은 포함하지 않으며, 컨트롤러가 만든 기상 시각 목록을 그대로 보여 줌.
/// </summary>
public class SleepMenuView : MonoBehaviour
{
    private const int NO_SELECTION = -1;

    [SerializeField] private SleepController _controller;

    [Tooltip("메뉴가 열린 동안에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _menuPanel;

    [SerializeField] private TMP_Text _currentTimeText;

    [Header("Tabs")]
    [SerializeField] private Button _todayTabButton;
    [SerializeField] private Button _nextDayTabButton;

    [Tooltip("선택된 탭에만 표시되는 표시 (밑줄 등)")]
    [SerializeField] private GameObject _todayTabSelectedMark;
    [SerializeField] private GameObject _nextDayTabSelectedMark;

    [Header("Slots")]
    [Tooltip("칸 목록을 가로로 넘기는 ScrollRect. Content에 HorizontalLayoutGroup이 있어야 함.")]
    [SerializeField] private ScrollRect _slotScrollRect;
    [SerializeField] private SleepTimeSlotView _slotPrefab;

    [Header("Buttons")]
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _fullSleepButton;
    [SerializeField] private Button _cancelButton;

    // 메뉴를 열 때마다 만들지 않고, 필요한 만큼만 늘려 재사용함.
    private readonly List<SleepTimeSlotView> _slots = new List<SleepTimeSlotView>();

    private bool _isNextDayTab;
    private int _selectedIndex = NO_SELECTION;

    private IReadOnlyList<int> CurrentWakeHours =>
        _isNextDayTab ? _controller.NextDayWakeHours : _controller.TodayWakeHours;

    private void Awake()
    {
        if (_controller == null || _menuPanel == null || _currentTimeText == null
            || _todayTabButton == null || _nextDayTabButton == null
            || _todayTabSelectedMark == null || _nextDayTabSelectedMark == null
            || _slotScrollRect == null || _slotPrefab == null || _confirmButton == null
            || _fullSleepButton == null || _cancelButton == null)
        {
            Debug.LogError($"[{nameof(SleepMenuView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_menuPanel == gameObject)
        {
            Debug.LogError($"[{nameof(SleepMenuView)}] MenuPanel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        _menuPanel.SetActive(false);
    }

    private void OnEnable()
    {
        _controller.MenuOpened += HandleMenuOpened;
        _controller.MenuClosed += HandleMenuClosed;

        _todayTabButton.onClick.AddListener(HandleTodayTabClicked);
        _nextDayTabButton.onClick.AddListener(HandleNextDayTabClicked);
        _confirmButton.onClick.AddListener(HandleConfirmClicked);
        _fullSleepButton.onClick.AddListener(HandleFullSleepClicked);
        _cancelButton.onClick.AddListener(HandleCancelClicked);

        // 구독하기 전에 이미 열려 있었을 수 있으므로 현재 상태로 맞춰 줌.
        if (_controller.IsMenuOpen)
            HandleMenuOpened();
    }

    private void OnDisable()
    {
        if (_controller != null)
        {
            _controller.MenuOpened -= HandleMenuOpened;
            _controller.MenuClosed -= HandleMenuClosed;
        }

        // 파괴 순서에 따라 버튼이 먼저 사라졌을 수 있음.
        if (_todayTabButton != null)
            _todayTabButton.onClick.RemoveListener(HandleTodayTabClicked);
        if (_nextDayTabButton != null)
            _nextDayTabButton.onClick.RemoveListener(HandleNextDayTabClicked);
        if (_confirmButton != null)
            _confirmButton.onClick.RemoveListener(HandleConfirmClicked);
        if (_fullSleepButton != null)
            _fullSleepButton.onClick.RemoveListener(HandleFullSleepClicked);
        if (_cancelButton != null)
            _cancelButton.onClick.RemoveListener(HandleCancelClicked);

        if (_menuPanel != null)
            _menuPanel.SetActive(false);
    }

    private void HandleMenuOpened()
    {
        // 메뉴가 열린 동안에는 시계가 멈추므로 현재 시각은 열 때 1번만 표시함.
        TimeManager timeManager = _controller.TimeManager;
        _currentTimeText.SetText($"현재 {timeManager.Hour:00}:{timeManager.Minute:00}");

        // 01:00 이후에는 오늘 고를 시각이 없으므로 오늘 탭을 막고 다음날 탭으로 엶.
        bool hasToday = _controller.TodayWakeHours.Count > 0;
        _todayTabButton.interactable = hasToday;

        _menuPanel.SetActive(true);
        ShowTab(isNextDay: !hasToday);
    }

    private void HandleMenuClosed()
    {
        // 숨겨진 버튼이 선택된 채로 남지 않게 함.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        _menuPanel.SetActive(false);
    }

    /// <summary>
    /// 탭을 바꾸고 해당 날의 기상 시각으로 칸 목록을 다시 채움.
    /// 첫 칸을 선택함.
    /// </summary>
    private void ShowTab(bool isNextDay)
    {
        _isNextDayTab = isNextDay;
        _todayTabSelectedMark.SetActive(!isNextDay);
        _nextDayTabSelectedMark.SetActive(isNextDay);

        IReadOnlyList<int> wakeHours = CurrentWakeHours;
        EnsureSlotCount(wakeHours.Count);

        for (int i = 0; i < _slots.Count; i++)
        {
            bool isUsed = i < wakeHours.Count;
            _slots[i].gameObject.SetActive(isUsed);

            if (isUsed)
                _slots[i].SetHour(wakeHours[i]);
        }

        // 이전 탭의 선택이 남아 있지 않도록 초기화한 뒤 첫 칸을 선택함.
        SetSelectedIndex(NO_SELECTION);
        SetSelectedIndex(wakeHours.Count > 0 ? 0 : NO_SELECTION);

        _slotScrollRect.horizontalNormalizedPosition = 0f;
    }

    /// <summary> 칸이 부족하면 필요한 만큼 새로 만듦. 이미 만든 칸은 지우지 않고 재사용함. </summary>
    private void EnsureSlotCount(int count)
    {
        while (_slots.Count < count)
        {
            SleepTimeSlotView slot = Instantiate(_slotPrefab, _slotScrollRect.content);

            if (!slot.Initialize(_slots.Count, SetSelectedIndex))
            {
                Destroy(slot.gameObject);
                return;
            }

            _slots.Add(slot);
        }
    }

    private void SetSelectedIndex(int index)
    {
        if (index == _selectedIndex) return;

        // 탭을 바꾼 직후에는 이전 번호가 새 목록 범위를 벗어날 수 있으므로, 만들어진 칸 수로만 확인함.
        if (_selectedIndex >= 0 && _selectedIndex < _slots.Count)
            _slots[_selectedIndex].SetSelected(false);

        _selectedIndex = index;

        if (IsValidSlot(_selectedIndex))
            _slots[_selectedIndex].SetSelected(true);

        _confirmButton.interactable = IsValidSlot(_selectedIndex);
    }

    private bool IsValidSlot(int index)
    {
        return index >= 0 && index < CurrentWakeHours.Count && index < _slots.Count;
    }

    private void HandleTodayTabClicked()
    {
        if (_isNextDayTab) ShowTab(isNextDay: false);
    }

    private void HandleNextDayTabClicked()
    {
        if (!_isNextDayTab) ShowTab(isNextDay: true);
    }

    private void HandleConfirmClicked()
    {
        if (!IsValidSlot(_selectedIndex)) return;

        _controller.SleepUntil(CurrentWakeHours[_selectedIndex], _isNextDayTab);
    }

    private void HandleFullSleepClicked()
    {
        _controller.SleepFullHours();
    }

    private void HandleCancelClicked()
    {
        _controller.CloseMenu();
    }
}
