using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ToolWheelController의 상태를 화면에 표시하는 UI 컴포넌트.
/// 보유 도구 수만큼 칸을 원형으로 배치하고, 휠이 열린 동안 선택된 칸을 강조함.
/// </summary>
public class ToolWheelView : MonoBehaviour
{
    [SerializeField] private ToolWheelController _controller;

    [Tooltip("휠이 열린 동안에만 표시되는 패널. 이 컴포넌트가 붙은 오브젝트의 자식이어야 함.")]
    [SerializeField] private GameObject _wheelPanel;

    [Tooltip("칸이 생성될 부모. 휠의 중심이 되며, 보통 WheelPanel 또는 그 자식임.")]
    [SerializeField] private RectTransform _slotContainer;
    [SerializeField] private ToolWheelSlotView _slotPrefab;

    [Tooltip("휠 중심에서 칸 중심까지의 거리 (UI 단위).")]
    [SerializeField, Min(0f)] private float _slotRadius = 160f;

    private ToolController _toolController;
    private readonly List<ToolWheelSlotView> _slots = new List<ToolWheelSlotView>();
    private int _highlightedIndex = ToolWheelController.NO_SLOT;

    private void Awake()
    {
        if (_controller == null || _wheelPanel == null ||
            _slotContainer == null || _slotPrefab == null)
        {
            Debug.LogError($"[{nameof(ToolWheelView)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
            return;
        }

        // 패널이 자기 자신이면, 숨기는 순간 OnDisable이 호출되어 이벤트 구독이 끊어짐.
        if (_wheelPanel == gameObject)
        {
            Debug.LogError($"[{nameof(ToolWheelView)}] WheelPanel은 자식 오브젝트여야 합니다.", this);
            enabled = false;
            return;
        }

        // ToolWheelController가 RequireComponent로 보장하므로 같은 오브젝트에 항상 있음.
        _toolController = _controller.GetComponent<ToolController>();

        _wheelPanel.SetActive(false);
    }

    private void OnEnable()
    {
        _controller.WheelOpened += OnWheelOpened;
        _controller.WheelClosed += OnWheelClosed;
        _controller.HoveredIndexChanged += OnHoveredIndexChanged;

        // 구독하기 전에 이미 열려 있었을 수 있으므로 현재 상태로 맞춰 줌.
        if (_controller.IsOpen)
            OnWheelOpened();
    }

    private void OnDisable()
    {
        // 플레이어가 먼저 파괴된 경우에는 구독을 해제할 대상이 없음.
        if (_controller != null)
        {
            _controller.WheelOpened -= OnWheelOpened;
            _controller.WheelClosed -= OnWheelClosed;
            _controller.HoveredIndexChanged -= OnHoveredIndexChanged;
        }

        if (_wheelPanel != null)
            _wheelPanel.SetActive(false);
    }

    private void Start()
    {
        // ToolController.Awake에서 잘못된 도구가 정리된 뒤의 목록을 써야 하므로.
        // 보유 도구 목록은 실행 중에 바뀌지 않으므로 한 번만 생성함.
        CreateSlots();
    }

    /// <summary>
    /// 보유 도구 순서대로 칸을 원 둘레에 배치함.
    /// </summary>
    private void CreateSlots()
    {
        IReadOnlyList<ToolData> tools = _toolController.AvailableTools;
        if (tools.Count == 0) return;

        // ToolWheelController의 칸 계산과 같은 기준을 사용함:
        // 0번 칸이 12시 방향에 있고, 시계 방향으로 칸 각도만큼씩 이어짐.
        float slotAngle = 360f / tools.Count;

        for (int i = 0; i < tools.Count; i++)
        {
            ToolWheelSlotView slot = Instantiate(_slotPrefab, _slotContainer);

            if (!slot.Setup(tools[i]))
            {
                Destroy(slot.gameObject);
                continue;
            }

            // 12시 기준 시계 방향 각도이므로 x는 sin, y는 cos로 계산함.
            float radian = i * slotAngle * Mathf.Deg2Rad;
            var rectTransform = (RectTransform)slot.transform;
            rectTransform.anchoredPosition =
                new Vector2(Mathf.Sin(radian), Mathf.Cos(radian)) * _slotRadius;

            _slots.Add(slot);
        }

        // 휠이 열린 상태에서 칸이 만들어진 경우 강조 상태를 맞춤.
        if (_controller.IsOpen)
            Highlight(_controller.HoveredIndex);
    }

    private void OnWheelOpened()
    {
        _wheelPanel.SetActive(true);
        Highlight(_controller.HoveredIndex);
    }

    private void OnWheelClosed()
    {
        // 다음에 열 때 이전 강조가 남아 있지 않도록 해제함.
        Highlight(ToolWheelController.NO_SLOT);
        _wheelPanel.SetActive(false);
    }

    private void OnHoveredIndexChanged(int index)
    {
        Highlight(index);
    }

    /// <summary>
    /// 이전 칸의 강조를 해제하고 새 칸을 강조함. NO_SLOT이면 강조를 모두 해제함.
    /// </summary>
    private void Highlight(int index)
    {
        if (index == _highlightedIndex) return;

        if (IsValidSlot(_highlightedIndex))
            _slots[_highlightedIndex].SetHighlighted(false);

        _highlightedIndex = index;

        if (IsValidSlot(_highlightedIndex))
            _slots[_highlightedIndex].SetHighlighted(true);
    }

    private bool IsValidSlot(int index)
    {
        return index >= 0 && index < _slots.Count;
    }
}
