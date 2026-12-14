using System;
using UnityEngine;

/// <summary>
/// AI 없이 고정 대사만 하는 주민(밤송이)에 붙이는 컴포넌트.
/// 지정한 퀘스트를 완료하기 전에는 경계, 완료한 뒤에는 우호 태도의 대사를 보여줌.
/// </summary>
[RequireComponent(typeof(NPC))]
[DisallowMultipleComponent]
public class ScriptedNpc : MonoBehaviour
{
    [SerializeField] private QuestManager _questManager;

    [Tooltip("완료하면 태도가 우호로 바뀌는 퀘스트 (M3 다리 완성).")]
    [SerializeField] private QuestData _openUpQuest;

    [Tooltip("경계 태도의 대사. 말을 걸 때와 대답할 때 이 중 하나를 보여줌.")]
    [SerializeField, TextArea(1, 3)] private string[] _waryLines = Array.Empty<string>();

    [Tooltip("우호 태도의 대사.")]
    [SerializeField, TextArea(1, 3)] private string[] _friendlyLines = Array.Empty<string>();

    /// <summary> 마음을 열었는지(우호 태도) 여부. 퀘스트 진행에서 계산하므로 따로 저장하지 않음. </summary>
    public bool IsOpenedUp => _questManager.IsCompleted(_openUpQuest);

    private void Awake()
    {
        if (_questManager == null || _openUpQuest == null)
        {
            Debug.LogError($"[{nameof(ScriptedNpc)}] 필요한 참조가 할당되지 않았습니다.", this);
            enabled = false;
        }
    }

    /// <summary>
    /// 현재 태도의 대사 하나.
    /// 컴포넌트가 꺼져 있으면 null이라 호출하는 쪽의 기본 대사를 씀.
    /// </summary>
    public string GetLine()
    {
        if (!isActiveAndEnabled) return null;

        return PlayerDialogueController.GetRandomLine(
            IsOpenedUp ? _friendlyLines : _waryLines);
    }
}
