using System;
using UnityEngine;

/// <summary>
/// 호감도 단계가 되어야 NPC가 털어놓을 수 있는 숨은 이야기.
/// </summary>
[Serializable]
public struct NpcStory
{
    [Tooltip("이 단계 이상일 때만 AI 프롬프트에 들어감.")]
    [SerializeField] private RelationshipStage _requiredStage;

    [Tooltip("AI 프롬프트에 그대로 들어가는 한 문장. 서버 제한 100자.")]
    [SerializeField, TextArea(1, 3)] private string _text;

    [Tooltip("이 단계에 처음 도달한 뒤 말을 걸면 한 번 보여주는 고정 대사. 비어 있으면 이벤트 없음.")]
    [SerializeField, TextArea(1, 3)] private string _unlockLine;

    public RelationshipStage RequiredStage => _requiredStage;
    public string Text => _text;
    public string UnlockLine => _unlockLine;

    /// <summary> 현재 단계에서 꺼낼 수 있는 이야기인지 확인함. </summary>
    public bool IsUnlocked(RelationshipStage currentStage) => currentStage >= _requiredStage;
}
