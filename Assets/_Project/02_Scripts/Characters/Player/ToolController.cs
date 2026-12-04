using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어의 보유 도구와 현재 든 도구를 관리하는 컴포넌트.
/// 도구 선택 UI(도구 휠)와 도구가 필요한 대상(ResourceNode)은 이 컴포넌트를 통해 도구 정보를 얻음.
/// </summary>
[DisallowMultipleComponent]
public class ToolController : MonoBehaviour
{
    [Tooltip("보유 도구 목록. 이 순서대로 도구 휠의 칸이 배치되며, 첫 번째 도구를 들고 시작함.")]
    [SerializeField] private List<ToolData> _availableTools = new List<ToolData>();

    private ToolData _currentTool;

    /// <summary> 현재 든 도구가 바뀌었을 때 호출됨. </summary>
    public event Action<ToolData> CurrentToolChanged;

    /// <summary> 현재 든 도구. 보유 도구가 없으면 null. </summary>
    public ToolData CurrentTool => _currentTool;

    /// <summary> 보유 도구 목록. 도구 휠의 칸 순서와 같음. </summary>
    public IReadOnlyList<ToolData> AvailableTools => _availableTools;

    private void Awake()
    {
        RemoveInvalidTools();

        if (_availableTools.Count == 0)
        {
            Debug.LogError($"[{nameof(ToolController)}] 보유 도구가 없습니다. Available Tools를 설정해주세요.", this);
            return;
        }

        // 시작 시점에는 이벤트를 보내지 않음.
        // 구독하는 쪽은 OnEnable에서 CurrentTool을 직접 읽어 초기 상태를 맞춤.
        _currentTool = _availableTools[0];
    }

    /// <summary>
    /// 보유 목록에 있는 도구로 바꿈.
    /// 보유하지 않은 도구이면 false, 이미 들고 있는 도구이면 이벤트 없이 true를 반환함.
    /// </summary>
    public bool TrySelectTool(ToolData tool)
    {
        if (tool == null || !_availableTools.Contains(tool)) return false;
        if (tool == _currentTool) return true;

        _currentTool = tool;
        CurrentToolChanged?.Invoke(_currentTool);
        return true;
    }

    /// <summary>
    /// 목록의 빈 칸(null)과 중복 도구를 제거함.
    /// 플레이 중 런타임 목록만 바뀌며, 씬에 저장된 Inspector 값은 바뀌지 않음.
    /// </summary>
    private void RemoveInvalidTools()
    {
        // 앞쪽 항목을 우선 남기기 위해 뒤에서부터 검사함.
        // 중복이면 뒤쪽 항목이 제거되어 Inspector에서 지정한 순서가 최대한 유지됨.
        for (int i = _availableTools.Count - 1; i >= 0; i--)
        {
            ToolData tool = _availableTools[i];

            if (tool == null)
            {
                Debug.LogWarning($"[{nameof(ToolController)}] Available Tools의 {i}번 칸이 비어 있어 제외합니다.", this);
                _availableTools.RemoveAt(i);
                continue;
            }

            if (_availableTools.IndexOf(tool) != i)
            {
                Debug.LogWarning($"[{nameof(ToolController)}] '{tool.name}'이(가) 중복되어 {i}번 칸을 제외합니다.", this);
                _availableTools.RemoveAt(i);
            }
        }
    }
}
