using System;
using UnityEngine;

/// <summary>
/// 도구 휠의 열림 상태와 칸 선택을 관리하는 컴포넌트.
/// Tab을 누르면 열리고, 마우스 방향으로 칸을 고른 뒤 Tab을 떼면 그 도구로 바꿈.
/// 화면 표시는 ToolWheelView가 이벤트를 받아 담당함.
/// </summary>
[RequireComponent(typeof(PlayerInputReader))]
[RequireComponent(typeof(PlayerInteractor))]
[RequireComponent(typeof(ToolController))]
[DisallowMultipleComponent]
public class ToolWheelController : MonoBehaviour
{
    /// <summary> 선택된 칸이 없을 때의 값. </summary>
    public const int NO_SLOT = -1;

    // 데드존 크기의 기준이 되는 화면 높이.
    // HUDCanvas의 기준 해상도(1920x1080)와 맞춤.
    private const float REFERENCE_SCREEN_HEIGHT = 1080f;

    // 휠을 열려면 필요한 최소 도구 수.
    // 도구가 하나뿐이면 고를 것이 없음.
    private const int MIN_TOOLS_TO_OPEN = 2;

    [SerializeField] private CursorLockController _cursorLockController;

    [Tooltip("화면 중앙에서 이 거리(1080p 기준 픽셀) 안에서는 칸을 바꾸지 않음.")]
    [SerializeField, Min(0f)] private float _deadZoneRadius = 60f;

    private PlayerInputReader _inputReader;
    private PlayerInteractor _interactor;
    private ToolController _toolController;

    // 휠을 연 시점의 포인터 위치. 마우스가 실제로 움직이기 전까지는 칸을 계산하지 않기 위해 보관함.
    private Vector2 _pointerOnOpen;
    private bool _isTrackingPointer;

    /// <summary> 휠이 열렸을 때 호출됨. 이 시점의 HoveredIndex는 현재 든 도구의 칸임. </summary>
    public event Action WheelOpened;

    /// <summary> 휠이 닫혔을 때 호출됨. 도구 변경은 이 이벤트보다 먼저 처리됨. </summary>
    public event Action WheelClosed;

    /// <summary> 휠이 열린 동안 선택된 칸이 바뀌었을 때 호출됨. </summary>
    public event Action<int> HoveredIndexChanged;

    /// <summary> 휠이 열려 있는지 여부. </summary>
    public bool IsOpen { get; private set; }

    /// <summary> 선택된 칸의 번호(ToolController.AvailableTools 순서). 없으면 NO_SLOT. </summary>
    public int HoveredIndex { get; private set; } = NO_SLOT;

    private void Awake()
    {
        _inputReader = GetComponent<PlayerInputReader>();
        _interactor = GetComponent<PlayerInteractor>();
        _toolController = GetComponent<ToolController>();

        if (_cursorLockController == null)
        {
            Debug.LogError($"[{nameof(ToolWheelController)}] CursorLockController가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        _inputReader.ToolWheelPressed += OnToolWheelPressed;
        _inputReader.ToolWheelReleased += OnToolWheelReleased;
    }

    private void OnDisable()
    {
        _inputReader.ToolWheelPressed -= OnToolWheelPressed;
        _inputReader.ToolWheelReleased -= OnToolWheelReleased;

        // 열린 채로 비활성화되면 도구는 바꾸지 않고, 커서와 상호작용만 원래대로 돌려 놓음.
        Close(applySelection: false);
    }

    private void Update()
    {
        if (!IsOpen) return;

        UpdateHoveredIndex();
    }

    private void OnToolWheelPressed()
    {
        if (IsOpen) return;
        if (_toolController.AvailableTools.Count < MIN_TOOLS_TO_OPEN) return;

        Open();
    }

    private void OnToolWheelReleased()
    {
        Close(applySelection: true);
    }

    private void Open()
    {
        IsOpen = true;
        HoveredIndex = FindCurrentToolIndex();

        _pointerOnOpen = _inputReader.PointerPosition;
        _isTrackingPointer = false;

        // 휠이 열린 동안 F로 상호작용하지 않도록 끔. 꺼질 때 진행 중인 홀드 취소와 안내 UI 숨김도 함께 처리됨.
        // PlayerDialogueController도 대화 중에 같은 컴포넌트를 끄지만,
        // 대화 중에는 PlayerInputReader가 꺼져 휠이 열리지 않으므로 두 곳이 동시에 조작하지는 않음.
        _interactor.enabled = false;

        // 커서 잠금이 풀리면 PlayerCameraInput이 입력을 무시하므로 카메라 회전도 멈춤.
        _cursorLockController.UnlockCursor();

        WheelOpened?.Invoke();
    }

    /// <param name="applySelection"> true이면 선택된 칸의 도구로 바꾼 뒤 닫음. </param>
    private void Close(bool applySelection)
    {
        if (!IsOpen) return;

        IsOpen = false;

        if (applySelection && HoveredIndex != NO_SLOT)
            _toolController.TrySelectTool(_toolController.AvailableTools[HoveredIndex]);

        HoveredIndex = NO_SLOT;

        // 컴포넌트 파괴 순서에 따라 참조 대상이 먼저 사라졌을 수 있음.
        if (_cursorLockController != null)
            _cursorLockController.LockCursor();

        if (_interactor != null)
            _interactor.enabled = true;

        WheelClosed?.Invoke();
    }

    /// <summary>
    /// 화면 중앙에서 포인터로 향하는 방향을 각도로 바꿔 칸 번호를 계산함.
    /// </summary>
    private void UpdateHoveredIndex()
    {
        Vector2 pointer = _inputReader.PointerPosition;

        // Point 액션은 값이 바뀔 때만 갱신되므로, 열린 직후에는 이전(대화 중 등) 위치가 남아 있을 수 있음.
        // 마우스가 실제로 움직인 뒤부터 계산해, 열자마자 엉뚱한 칸이 선택되지 않게 함.
        if (!_isTrackingPointer)
        {
            if (pointer == _pointerOnOpen) return;
            _isTrackingPointer = true;
        }

        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 offset = pointer - center;

        // 해상도가 달라도 화면에서 보이는 데드존 크기가 같도록 화면 높이에 비례해 조절함.
        float deadZone = _deadZoneRadius * (Screen.height / REFERENCE_SCREEN_HEIGHT);
        if (offset.sqrMagnitude < deadZone * deadZone) return;

        // Atan2(x, y)는 12시 방향을 0도로 하고 시계 방향으로 증가하는 각도를 줌 (-180 ~ 180).
        float angle = Mathf.Atan2(offset.x, offset.y) * Mathf.Rad2Deg;
        if (angle < 0f) angle += 360f;

        // 0번 칸이 12시 방향의 가운데에 오도록 칸 각도의 절반만큼 밀어서 나눔.
        // 예: 칸이 2개면 0번은 위쪽 반원(270도~90도), 1번은 아래쪽 반원.
        int count = _toolController.AvailableTools.Count;
        float slotAngle = 360f / count;
        int index = Mathf.FloorToInt((angle + slotAngle * 0.5f) / slotAngle) % count;

        SetHoveredIndex(index);
    }

    private void SetHoveredIndex(int index)
    {
        if (HoveredIndex == index) return;

        HoveredIndex = index;
        HoveredIndexChanged?.Invoke(HoveredIndex);
    }

    private int FindCurrentToolIndex()
    {
        // IReadOnlyList에는 IndexOf가 없으므로 직접 찾음.
        var tools = _toolController.AvailableTools;
        for (int i = 0; i < tools.Count; i++)
        {
            if (tools[i] == _toolController.CurrentTool) return i;
        }

        return NO_SLOT;
    }
}
